using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Клик по NPC левой кнопкой мыши запускает его диалог.
// Важно: OnMouseEnter/OnMouseExit не работают при Active Input Handling = Input System Package (New),
// поэтому попадание курсора проверяем вручную через Collider2D.OverlapPoint.
[RequireComponent(typeof(Collider2D))]
public class NPCInteractable : MonoBehaviour
{
    private NPCController npc;
    private Collider2D myCollider;
    private Camera cam;

    // NPC, с которым сейчас идёт взаимодействие.
    // Нужен DialogueTradeBridge, чтобы открыть торговлю именно с тем, кого кликнули.
    public static NPCController ActiveNPC { get; private set; }

    private void Awake()
    {
        npc = GetComponent<NPCController>();
        myCollider = GetComponent<Collider2D>();
        cam = Camera.main;
    }

    private void OnDestroy()
    {
        if (ActiveNPC == npc) ClearActive();
    }

    private void Update()
    {
        if (Mouse.current == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        if (myCollider == null)
        {
            myCollider = GetComponent<Collider2D>();
            if (myCollider == null) return;
        }

        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        Vector3 mouseScreen = Mouse.current.position.value;
        mouseScreen.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = transform.position.z;

        if (!myCollider.OverlapPoint(mouseWorld)) return;

        // Клик по UI (например, по панели торговли) не должен открывать диалог.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        // Коллайдеры крупных спрайтов перекрываются — реагирует только ближайший к курсору NPC.
        if (IsAnotherNpcCloser(mouseWorld)) return;

        StartInteraction();
    }

    private bool IsAnotherNpcCloser(Vector3 point)
    {
        float myDistance = (transform.position - point).sqrMagnitude;

        foreach (var other in FindObjectsByType<NPCInteractable>(FindObjectsInactive.Exclude))
        {
            if (other == null || other == this) continue;

            var otherCollider = other.GetComponent<Collider2D>();
            if (otherCollider == null || !otherCollider.OverlapPoint(point)) continue;

            if ((other.transform.position - point).sqrMagnitude < myDistance) return true;
        }

        return false;
    }

    private void StartInteraction()
    {
        if (npc == null) npc = GetComponent<NPCController>();
        if (npc == null) return;

        if (npc.DialogueFile == null)
        {
            Debug.LogWarning($"NPCInteractable: у '{npc.DisplayName}' не назначен файл диалога.");
            return;
        }

        DialogueRunner runner = FindAnyObjectByType<DialogueRunner>();
        if (runner == null || runner.IsRunning) return;

        // Пока открыта торговля, повторный клик по NPC не должен запускать диалог поверх неё.
        TradeUI tradeUi = FindAnyObjectByType<TradeUI>();
        if (tradeUi != null && tradeUi.IsOpen) return;

        ActiveNPC = npc;
        runner.StartDialogue(npc.DialogueFile);
    }

    public static void ClearActive() => ActiveNPC = null;
}
