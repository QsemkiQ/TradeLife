using UnityEngine;

// ✅ enum на верхнем уровне — виден во всех скриптах
public enum SpawnTime { Day, Night, Always }

[CreateAssetMenu(fileName = "CharacterData", menuName = "Game/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("Идентификация")]
    public string characterId;
    public string displayName;

    [Header("Внешность")]
    public GameObject prefab;
    public Sprite[] clothingPool;

    [Header("Диалог")]
    public TextAsset dialogueFile;

    [Header("Торговля")]
    [Range(0.5f, 3f)]
    public float tradeCoefficient = 1.2f;

    [Header("Мерчант (если продает игроку)")]
    public bool isMerchant = false;
    public GameObject[] merchantInventory; // Префабы предметов, которые он продает
    public float merchantMarkup = 1.5f;    // Наценка (в 1.5 раза дороже рыночной цены)

    [Header("Спавн")]
    public bool isMainCharacter = true;
    public int randomWeight = 1;
    public SpawnTime activeTime = SpawnTime.Always;   // ← поле использует enum
}