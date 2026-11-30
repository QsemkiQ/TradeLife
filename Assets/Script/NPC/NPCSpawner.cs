using System;
using System.Collections.Generic;
using UnityEngine;

public class NPCSpawner : MonoBehaviour
{
    public CharacterData[] mainCharacters;
    public DummySettings dummySettings;
    public Transform spawnPoint;
    [Range(0f, 1f)] public float dummyChance = 0.6f;

    [Header("Автоспавн")]
    public bool autoSpawn = true;

    [Tooltip("Пауза до первого NPC, сек")]
    public float firstSpawnDelay = 2f;

    [Tooltip("Как часто проверять, не пора ли позвать NPC, сек")]
    public float spawnCheckInterval = 5f;

    [Range(0f, 1f)]
    [Tooltip("Шанс, что проверка закончится появлением NPC")]
    public float spawnChancePerCheck = 0.7f;

    public int maxNPCs = 3;

    [Header("Dummy")]
    [Tooltip("Через сколько секунд dummy уходит сам (0 — не уходит)")]
    public float dummyLifetime = 60f;

    [Header("Расстановка")]
    [Tooltip("Расстояние между NPC, чтобы они не вставали друг на друга")]
    [SerializeField] private float slotSpacing = 2.2f;
    [SerializeField] private int maxSlotSearch = 10;

    private int currentNPCs;
    private float spawnTimer;
    private readonly List<NPCController> alive = new();

    public event Action<NPCController> OnNPCSpawned;
    public NPCController CurrentNPC { get; private set; }

    private void Start()
    {
        spawnTimer = Mathf.Max(0f, firstSpawnDelay);
    }

    private void Update()
    {
        if (!autoSpawn) return;
        if (currentNPCs >= maxNPCs) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;

        spawnTimer = Mathf.Max(0.5f, spawnCheckInterval);

        if (UnityEngine.Random.value <= spawnChancePerCheck) SpawnRandom();
    }

    // Мгновенно убирает всех NPC со сцены при смене фазы суток.
    public void DespawnAll()
    {
        foreach (var npc in alive.ToArray())
            if (npc != null) Destroy(npc.gameObject);

        alive.Clear();
        currentNPCs = 0;
        CurrentNPC = null;
    }

    // === Гарантированный вызов из другого скрипта ===
    public NPCController ForceSpawn(string characterId)
    {
        if (mainCharacters == null) return null;

        var data = Array.Find(mainCharacters, c => c != null && c.characterId == characterId);
        if (data == null) { Debug.LogError($"NPC '{characterId}' не найден"); return null; }
        return SpawnFromData(data);
    }

    // === Случайный (учитывает день/ночь) ===
    public NPCController SpawnRandom()
    {
        bool isDay = TimeOfDayManager.Instance != null && TimeOfDayManager.Instance.IsDay;

        CharacterData[] valid = mainCharacters == null
            ? Array.Empty<CharacterData>()
            : Array.FindAll(mainCharacters, c => c != null && (
                c.activeTime == SpawnTime.Always ||
                (isDay && c.activeTime == SpawnTime.Day) ||
                (!isDay && c.activeTime == SpawnTime.Night)));

        if (valid.Length > 0 && UnityEngine.Random.value > dummyChance)
            return SpawnFromData(PickWeighted(valid));

        return SpawnDummy();
    }

    private CharacterData PickWeighted(CharacterData[] pool)
    {
        int total = 0;
        foreach (var c in pool) total += Mathf.Max(1, c.randomWeight);
        int roll = UnityEngine.Random.Range(0, total);
        foreach (var c in pool) { roll -= Mathf.Max(1, c.randomWeight); if (roll < 0) return c; }
        return pool[0];
    }

    // Ищет свободное место рядом со spawnPoint, чтобы NPC не вставали в одну точку.
    private Vector3 GetSpawnPosition()
    {
        Vector3 basePos = spawnPoint ? spawnPoint.position : transform.position;
        alive.RemoveAll(n => n == null);

        for (int i = 0; i < Mathf.Max(1, maxSlotSearch); i++)
        {
            float offset = i == 0 ? 0f : ((i + 1) / 2) * slotSpacing * (i % 2 == 1 ? 1f : -1f);
            Vector3 candidate = basePos + Vector3.right * offset;
            if (IsSlotFree(candidate)) return candidate;
        }

        return basePos + Vector3.right * (alive.Count * slotSpacing);
    }

    private bool IsSlotFree(Vector3 candidate)
    {
        foreach (var npc in alive)
        {
            if (npc == null) continue;

            // Пока NPC идёт, занимаем его будущую точку, а не текущую.
            Vector3 occupied = npc.transform.position;
            var movement = npc.GetComponent<NPCMovement>();
            if (movement != null && movement.IsMoving) occupied = movement.TargetPosition;

            if (Mathf.Abs(occupied.x - candidate.x) < slotSpacing * 0.9f)
                return false;
        }

        return true;
    }

    private NPCController SpawnNPC(GameObject prefab, Vector3 spawnPos)
    {
        if (prefab == null) return null;

        // Сдвигаем стартовую позицию влево (за экран), чтобы NPC "пришёл" пешком.
        Vector3 startPos = spawnPos + Vector3.left * 12f;
        var go = Instantiate(prefab, startPos, Quaternion.identity);

        var npc = go.GetComponent<NPCController>();
        if (npc == null)
        {
            Debug.LogError($"NPCSpawner: у префаба '{prefab.name}' нет NPCController.");
            Destroy(go);
            return null;
        }

        var movement = go.GetComponent<NPCMovement>();
        if (movement == null) movement = go.AddComponent<NPCMovement>();
        movement.MoveTo(spawnPos);

        EnsureInteractable(go);

        Register(npc);
        return npc;
    }

    // Не все префабы NPC имеют коллайдер и NPCInteractable (например, px_ch_2),
    // поэтому гарантируем их наличие в рантайме — иначе по NPC нельзя кликнуть.
    private static void EnsureInteractable(GameObject go)
    {
        if (go.GetComponent<Collider2D>() == null)
        {
            var box = go.AddComponent<BoxCollider2D>();

            // Спрайт может быть не на корне, а на дочернем объекте (px_ch_2),
            // поэтому берём общие границы по всем SpriteRenderer внутри префаба.
            if (TryGetSpriteBounds(go, out Bounds worldBounds))
            {
                Vector3 lossy = go.transform.lossyScale;

                box.size = new Vector2(
                    Mathf.Abs(lossy.x) > 0.0001f ? worldBounds.size.x / Mathf.Abs(lossy.x) : worldBounds.size.x,
                    Mathf.Abs(lossy.y) > 0.0001f ? worldBounds.size.y / Mathf.Abs(lossy.y) : worldBounds.size.y);

                box.offset = go.transform.InverseTransformPoint(worldBounds.center);
            }
        }

        if (go.GetComponent<NPCInteractable>() == null)
            go.AddComponent<NPCInteractable>();
    }

    // Собирает границы всех спрайтов (включая дочерние) в мировых координатах.
    private static bool TryGetSpriteBounds(GameObject go, out Bounds bounds)
    {
        bounds = default;
        bool hasAny = false;

        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr == null || sr.sprite == null) continue;

            if (!hasAny)
            {
                bounds = sr.bounds;
                hasAny = true;
            }
            else
            {
                bounds.Encapsulate(sr.bounds);
            }
        }

        return hasAny;
    }

    public NPCController SpawnDummy()
    {
        var ds = dummySettings;
        if (ds == null || ds.dummyPrefabs == null || ds.dummyPrefabs.Length == 0) return null;

        var prefab = ds.dummyPrefabs[UnityEngine.Random.Range(0, ds.dummyPrefabs.Length)];
        var npc = SpawnNPC(prefab, GetSpawnPosition());
        if (npc == null) return null;

        string name = GenerateName(ds.nameParts);
        float coef = UnityEngine.Random.Range(ds.minCoefficient, ds.maxCoefficient);
        TextAsset dialogue = ds.dialogueFiles != null && ds.dialogueFiles.Length > 0
            ? ds.dialogueFiles[UnityEngine.Random.Range(0, ds.dialogueFiles.Length)]
            : null;
        Sprite clothing = ds.clothingPool != null && ds.clothingPool.Length > 0
            ? ds.clothingPool[UnityEngine.Random.Range(0, ds.clothingPool.Length)]
            : null;

        npc.InitializeDummy(name, coef, dialogue, clothing);

        // Dummy не должен стоять вечно и занимать слот: через время он уходит сам.
        if (dummyLifetime > 0f) npc.LeaveNow(dummyLifetime);

        NotifySpawned(npc);
        return npc;
    }

    private NPCController SpawnFromData(CharacterData data)
    {
        if (data == null || data.prefab == null) return null;

        var npc = SpawnNPC(data.prefab, GetSpawnPosition());
        if (npc == null) return null;

        npc.Initialize(data);
        NotifySpawned(npc);
        return npc;
    }

    private void Register(NPCController npc)
    {
        if (npc == null) return;

        CurrentNPC = npc;
        currentNPCs++;
        if (!alive.Contains(npc)) alive.Add(npc);

        npc.gameObject.AddComponent<NPCCleanup>().onDestroyed = () =>
        {
            currentNPCs = Mathf.Max(0, currentNPCs - 1);
            alive.Remove(npc);
        };
    }

    // Событие поднимаем только после Initialize/InitializeDummy,
    // иначе ночной режим применяется к NPC, который ещё не получил данные.
    private void NotifySpawned(NPCController npc)
    {
        if (npc != null) OnNPCSpawned?.Invoke(npc);
    }

    private string GenerateName(string[] parts) =>
        (parts == null || parts.Length < 2) ? "Незнакомец"
        : parts[UnityEngine.Random.Range(0, parts.Length)] + " " + parts[UnityEngine.Random.Range(0, parts.Length)];
}

// уменьшает счётчик при уходе NPC
public class NPCCleanup : MonoBehaviour
{
    public Action onDestroyed;
    private void OnDestroy() => onDestroyed?.Invoke();
}
