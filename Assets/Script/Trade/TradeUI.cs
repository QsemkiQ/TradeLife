using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TradeUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject tradePanel;
    public Transform basketContainer;
    public GameObject basketItemPrefab;
    public Button actionButton;
    public Button closeButton;
    public TMP_Text resultText;
    public TMP_Text walletText;

    private TradeSystem trade;
    private PlayerWallet wallet;
    private TMP_Text actionLabel;
    private bool isMerchantMode;
    private bool buttonWired;
    private bool opening;

    public bool IsOpen => tradePanel != null && tradePanel.activeSelf;
    public bool IsMerchantMode => isMerchantMode;

    // NPC, с которым сейчас идёт торговля (нужен, чтобы он мог уйти после закрытия).
    public NPCController CurrentNpc { get; private set; }

    private void Awake()
    {
        if (tradePanel == null) tradePanel = gameObject;

        // Если панель неактивна в сцене, Awake вызовется уже при открытии —
        // в этом случае прятать её нельзя.
        if (!opening) tradePanel.SetActive(false);

        Wire();
    }

    private void OnEnable() => Wire();

    private void OnDestroy()
    {
        if (actionButton != null)
            actionButton.onClick.RemoveListener(OnActionButtonClicked);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);

        if (trade != null)
        {
            trade.OnBasketChanged -= Refresh;
            trade.OnTradeResult -= HandleTradeResult;
            trade.OnSaleCompleted -= HandleSaleCompleted;
        }

        if (wallet != null)
            wallet.OnMoneyChanged -= UpdateWalletText;
    }

    private void Update()
    {
        // Escape закрывает окно торговли.
        if (!IsOpen) return;
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    // Порядок Awake в Unity не гарантирован, поэтому подписываемся лениво:
    // TradeSystem/PlayerWallet могли ещё не создать свои Instance.
    private void Wire()
    {
        if (!buttonWired && actionButton != null)
        {
            actionButton.onClick.RemoveListener(OnActionButtonClicked);
            actionButton.onClick.AddListener(OnActionButtonClicked);
            actionLabel = actionButton.GetComponentInChildren<TMP_Text>(true);
            buttonWired = true;
        }

        if (trade == null)
        {
            trade = TradeSystem.Instance;
            if (trade != null)
            {
                trade.OnBasketChanged += Refresh;
                trade.OnTradeResult += HandleTradeResult;
                trade.OnSaleCompleted += HandleSaleCompleted;
            }
        }

        if (wallet == null)
        {
            wallet = PlayerWallet.Instance;
            if (wallet != null)
            {
                wallet.OnMoneyChanged += UpdateWalletText;
                UpdateWalletText(wallet.Money);
            }
        }

        EnsureCloseButton();
    }

    // В сцене у панели может не быть кнопки закрытия — создаём её в рантайме.
    private void EnsureCloseButton()
    {
        if (tradePanel == null) return;

        if (closeButton == null)
        {
            Transform existing = tradePanel.transform.Find("CloseButton");
            if (existing != null) closeButton = existing.GetComponent<Button>();
        }

        if (closeButton == null)
        {
            var go = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(Button));
            go.transform.SetParent(tradePanel.transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-8f, -8f);
            rt.sizeDelta = new Vector2(40f, 40f);

            var image = go.GetComponent<Image>();
            image.color = new Color(0.82f, 0.25f, 0.25f, 1f);

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            closeButton = button;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer));
            textGo.transform.SetParent(go.transform, false);

            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            var label = textGo.AddComponent<TextMeshProUGUI>();
            label.text = "Х";
            label.fontSize = 30f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
            if (actionLabel != null && actionLabel.font != null) label.font = actionLabel.font;
        }

        closeButton.onClick.RemoveListener(Close);
        closeButton.onClick.AddListener(Close);
    }

    public void Open(NPCController npc)
    {
        Wire();

        if (npc == null)
        {
            Debug.LogError("TradeUI.Open: NPC не передан.");
            return;
        }

        if (trade == null)
        {
            Debug.LogError("TradeUI: на сцене не найден TradeSystem.");
            return;
        }

        // Ночной клиент всегда покупает у игрока, даже если днём он мерчант.
        isMerchantMode = npc.Data != null && npc.Data.isMerchant && !npc.IsNightCustomer;
        CurrentNpc = npc;

        trade.BeginTrade(npc);

        opening = true;
        tradePanel.SetActive(true);
        opening = false;

        SetActionLabel(isMerchantMode ? "КУПИТЬ" : "ПРОДАТЬ");
        SetResult("");

        if (isMerchantMode)
        {
            SetResult("Товар Куплен");
            LoadMerchantInventory(npc);
        }
        else
        {
            trade.ClearBasket();
            if (npc.IsNightCustomer)
                SetResult($"Ночной клиент. Риск обмана: {npc.ScamChance * 100f:F0}%. Можно просить больше рынка.");
        }

        Refresh();
    }

    public void Close()
    {
        NPCController npc = CurrentNpc;
        CurrentNpc = null;

        if (trade != null) trade.ClearBasket();
        if (tradePanel != null) tradePanel.SetActive(false);
        isMerchantMode = false;
        SetResult("");

        // Обычный клиент (dummy) или продавец после торговли уходит и освобождает место.
        if (npc != null) npc.LeaveNow(1.5f);
    }

    private void LoadMerchantInventory(NPCController npc)
    {
        trade.ClearBasket();

        float markup = npc.Data != null ? Mathf.Max(1f, npc.Data.merchantMarkup) : 1f;

        foreach (var prefab in npc.MerchantStock)
        {
            if (prefab == null) continue;

            var item = prefab.GetComponent<GridDrag2D>();
            if (item == null)
            {
                Debug.LogWarning($"TradeUI: у префаба '{prefab.name}' нет GridDrag2D.");
                continue;
            }

            float price = Mathf.Max(1f, item.MarketPrice) * markup;
            trade.AddItemToBasket(prefab, item.ItemName, price);
        }

        if (trade.Basket.Count == 0)
            SetResult("Ассортимент пуст");
    }

    private void OnActionButtonClicked()
    {
        if (trade == null) return;

        if (isMerchantMode)
        {
            int bought = trade.BuyAllAffordable();
            SetResult(bought > 0 ? $"Куплено {bought} Товар" : "Недостаточно Денег");
        }
        else
        {
            if (trade.Basket.Count == 0)
            {
                SetResult("Корзина Пуста");
                return;
            }

            trade.TrySellAll();
        }
    }

    private void HandleSaleCompleted(NPCController npc, float offered, float paid, bool scammed)
    {
        if (npc == null) return;

        if (scammed)
        {
            SetResult($"Обман! {paid:F0} РУБ Из {offered:F0} РУБ");
        }
        else if (npc.IsNightCustomer)
        {
            SetResult($"Ночная Сделка Закрыта Получено {paid:F0} РУБ");
        }
    }

    private void HandleTradeResult(NPCController npc, bool ok, float price)
    {
        if (npc == null) return;

        if (isMerchantMode)
        {
            SetResult(ok ? $"Товар Куплен За {price:F0} РУБ" : $"Недостаточно Денег Нужно {price:F0} РУБ");
            return;
        }

        SetResult(ok
            ? $"Товар {npc.DisplayName} Согласен"
            : $"Товар {npc.DisplayName} Максимум {price:F0} РУБ");
    }

    private void SetActionLabel(string text)
    {
        if (actionLabel != null) actionLabel.text = text;
    }

    private void SetResult(string text)
    {
        if (resultText != null) resultText.text = text;
    }

    private void UpdateWalletText(float money)
    {
        if (walletText != null) walletText.text = $"Баланс {money:F0} РУБ";
    }

    private void Refresh()
    {
        if (basketContainer == null || trade == null) return;

        // Удаляем строки с конца, чтобы не ломать перечисление Transform.
        for (int i = basketContainer.childCount - 1; i >= 0; i--)
            Destroy(basketContainer.GetChild(i).gameObject);

        if (basketItemPrefab == null)
        {
            Debug.LogWarning("TradeUI: не назначен basketItemPrefab.");
            return;
        }

        foreach (var item in trade.Basket)
        {
            var go = Instantiate(basketItemPrefab, basketContainer);
            var row = go.GetComponent<BasketItemRow>();
            if (row != null) row.Bind(item, trade, isMerchantMode);
        }
    }
}
