using System.Collections.Generic;
using UnityEngine;

public class NPCController : MonoBehaviour
{
    [SerializeField] private SpriteRenderer clothingRenderer;

    public CharacterData Data { get; private set; }
    public float TradeCoefficient { get; private set; }
    public string DisplayName { get; private set; }
    public TextAsset DialogueFile { get; private set; }

    // Ассортимент мерчанта на время игры (копия CharacterData.merchantInventory).
    public List<GameObject> MerchantStock { get; } = new();

    public bool IsDummy => Data == null;
    public bool IsLeaving { get; private set; }

    // Ночной клиент: повышенный коэффициент и шанс обмануть игрока.
    public bool IsNightCustomer { get; private set; }
    public float ScamChance { get; private set; }

    public void Initialize(CharacterData data)
    {
        Data = data;
        IsNightCustomer = false;
        ScamChance = 0f;
        DisplayName = data != null ? data.displayName : "Незнакомец";
        TradeCoefficient = data != null ? data.tradeCoefficient : 1f;
        DialogueFile = data != null ? data.dialogueFile : null;

        MerchantStock.Clear();
        if (data != null && data.isMerchant && data.merchantInventory != null)
            MerchantStock.AddRange(data.merchantInventory);

        if (data != null && data.clothingPool != null && data.clothingPool.Length > 0 && clothingRenderer != null)
            clothingRenderer.sprite = data.clothingPool[Random.Range(0, data.clothingPool.Length)];
    }

    public void InitializeDummy(string name, float coef, TextAsset dialogue, Sprite clothing)
    {
        Data = null;
        IsNightCustomer = false;
        ScamChance = 0f;
        DisplayName = name;
        TradeCoefficient = coef;
        DialogueFile = dialogue;
        MerchantStock.Clear();

        if (clothing != null && clothingRenderer != null)
            clothingRenderer.sprite = clothing;
    }

    // Переводит NPC в режим ночного клиента: платит больше, но может обмануть.
    public void ApplyNightMode(float coefficientMultiplier, float scamChance, TextAsset dialogue = null)
    {
        IsNightCustomer = true;
        TradeCoefficient = Mathf.Clamp(TradeCoefficient * Mathf.Max(0.1f, coefficientMultiplier), 0.5f, 4f);
        ScamChance = Mathf.Clamp01(scamChance);
        if (dialogue != null) DialogueFile = dialogue;
    }

    // Убирает купленный предмет из ассортимента, чтобы его нельзя было купить дважды.
    public void RemoveFromStock(object itemRef)
    {
        GameObject go = itemRef as GameObject;
        if (go == null && itemRef is Component component) go = component.gameObject;
        if (go != null) MerchantStock.Remove(go);
    }

    public void ReactToTrade(bool accepted, float offered, float maxAcceptable)
    {
        if (accepted)
        {
            Debug.Log($"{DisplayName}: По рукам! (запрошено {offered:F0}, лимит {maxAcceptable:F0})");
            // Запускаем уход через 1.5 секунды, чтобы игрок успел прочитать сообщение об успехе
            Invoke(nameof(Leave), 1.5f);
        }
        else
        {
            Debug.Log($"{DisplayName}: Слишком дорого! Максимум дам {maxAcceptable:F0}.");
        }
    }

    // Уйти со сцены: сразу или с задержкой.
    public void LeaveNow(float delay = 0f)
    {
        if (IsLeaving) return;

        if (delay > 0f) Invoke(nameof(Leave), delay);
        else Leave();
    }

    private void Leave()
    {
        if (IsLeaving) return;

        // Не уходим, пока с нами открыто окно торговли — даём игроку закончить.
        TradeUI ui = FindAnyObjectByType<TradeUI>();
        if (ui != null && ui.IsOpen && ui.CurrentNpc == this)
        {
            Invoke(nameof(Leave), 3f);
            return;
        }

        IsLeaving = true;

        var movement = GetComponent<NPCMovement>();
        if (movement != null)
        {
            movement.LeaveScene(15f);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
