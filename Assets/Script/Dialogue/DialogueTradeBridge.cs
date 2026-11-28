using UnityEngine;

public class DialogueTradeBridge : MonoBehaviour
{
    public DialogueRunner runner;
    public TradeUI tradeUI;
    public NPCSpawner spawner;

    private void Start()
    {
        if (runner != null)
            runner.OnDialogueEnded += OpenTrade;
        else
            Debug.LogError("❌ DialogueRunner не назначен в DialogueTradeBridge!");
    }

    private void OnDestroy()
    {
        if (runner != null)
            runner.OnDialogueEnded -= OpenTrade;
    }

    private void OpenTrade()
    {
        // Берём именно того NPC, по которому кликнули, а не последнего заспавненного.
        NPCController npc = NPCInteractable.ActiveNPC;
        if (npc == null && spawner != null) npc = spawner.CurrentNPC;

        if (npc == null || tradeUI == null)
        {
            Debug.LogWarning("⚠️ Не удалось открыть торговлю: проверь ссылки в DialogueTradeBridge или NPC пустой.");
            return;
        }

        // Диалог не должен висеть поверх окна торговли.
        var dialogueUi = FindAnyObjectByType<DialogueUI>();
        if (dialogueUi != null) dialogueUi.HideNow();

        tradeUI.Open(npc);
    }
}
