using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Рантайм-интерфейс суточного цикла: HUD, модальные окна фаз, закупка и уведомления.
public class GameLoopUI : MonoBehaviour
{
    private GameLoopManager loop;
    private TMP_FontAsset font;

    private Canvas canvas;
    private GameObject hudPanel;
    private GameObject modalRoot;
    private GameObject modalPanel;
    private RectTransform offerContainer;

    private TMP_Text dayLabel;
    private TMP_Text timeLabel;
    private TMP_Text phaseLabel;
    private TMP_Text hintLabel;
    private TMP_Text moneyLabel;
    private TMP_Text energyLabel;
    private TMP_Text modalTitle;
    private TMP_Text modalBody;
    private TMP_Text toastLabel;
    private TMP_Text primaryLabel;
    private Image energyFill;
    private Button primaryButton;
    private CanvasGroup toastGroup;

    private readonly List<GameObject> offerRows = new();
    private readonly List<GameObject> modalButtons = new();

    private float toastTimer;
    private float nextHudRefresh;

    private IEnumerator Start()
    {
        yield return null;

        loop = GameLoopManager.Instance;
        if (loop == null) yield break;

        Build();
        loop.OnPhaseChanged += HandlePhaseChanged;
        loop.OnNotification += ShowToast;
        loop.OnOffersChanged += RefreshAll;

        RefreshAll();
    }

    private void OnDestroy()
    {
        if (loop == null) return;
        loop.OnPhaseChanged -= HandlePhaseChanged;
        loop.OnNotification -= ShowToast;
        loop.OnOffersChanged -= RefreshAll;
    }

    private void Update()
    {
        if (loop == null) return;

        if (Time.unscaledTime >= nextHudRefresh)
        {
            nextHudRefresh = Time.unscaledTime + 0.2f;
            RefreshStats();
        }

        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f && toastGroup != null) toastGroup.alpha = 0f;
        }
    }

    private void Build()
    {
        font = Resources.Load<TMP_FontAsset>("Fonts/TTF-Konkovo-Plain SDF");
        var fallback = TMP_Settings.defaultFontAsset;

        if (font != null && fallback != null && fallback != font)
        {
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!font.fallbackFontAssetTable.Contains(fallback))
                font.fallbackFontAssetTable.Add(fallback);
        }

        if (font == null) font = fallback;

        var canvasGo = new GameObject("GameLoopCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        BuildHud();
        BuildModal();
        BuildToast();
    }

    private void BuildHud()
    {
        hudPanel = CreatePanel(canvas.transform, "HUD", new Color(0.05f, 0.07f, 0.10f, 0.90f)).gameObject;
        SetRect(hudPanel.GetComponent<RectTransform>(),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -20f), new Vector2(560f, 210f));

        dayLabel = CreateText(hudPanel.transform, "Day", "День 1", 24f, Color.white, TextAlignmentOptions.Left);
        SetRect(dayLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -12f), new Vector2(300f, 32f));

        timeLabel = CreateText(hudPanel.transform, "Time", "0800", 24f, new Color(1f, 0.78f, 0.35f), TextAlignmentOptions.Right);
        SetRect(timeLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-18f, -12f), new Vector2(140f, 32f));

        phaseLabel = CreateText(hudPanel.transform, "Phase", "Утро", 28f, new Color(1f, 0.85f, 0.5f), TextAlignmentOptions.Left);
        SetRect(phaseLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -48f), new Vector2(-36f, 36f));

        hintLabel = CreateText(hudPanel.transform, "Hint", "", 15f, new Color(0.78f, 0.82f, 0.9f), TextAlignmentOptions.TopLeft);
        SetRect(hintLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -88f), new Vector2(-36f, 58f));

        energyLabel = CreateText(hudPanel.transform, "EnergyLabel", "Энергия 100/100", 16f, Color.white, TextAlignmentOptions.Left);
        SetRect(energyLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -152f), new Vector2(160f, 24f));

        var barBg = CreatePanel(hudPanel.transform, "EnergyBar", new Color(0.15f, 0.18f, 0.24f, 1f));
        SetRect(barBg.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            new Vector2(174f, -164f), new Vector2(250f, 22f));

        var fill = CreatePanel(barBg.transform, "Fill", new Color(0.35f, 0.82f, 0.45f, 1f));
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.pivot = new Vector2(0f, 0.5f);
        fillRt.anchoredPosition = Vector2.zero;
        fillRt.sizeDelta = new Vector2(250f, 0f);
        energyFill = fill.GetComponent<Image>();

        moneyLabel = CreateText(hudPanel.transform, "Money", "0 РУБ", 18f, new Color(0.55f, 0.95f, 0.65f), TextAlignmentOptions.Left);
        SetRect(moneyLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -180f), new Vector2(340f, 26f));

        primaryButton = CreateButton(canvas.transform, "Закрыть магазин", new Color(1f, 0.62f, 0.2f), OnPrimaryClicked);
        SetRect(primaryButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-24f, -20f), new Vector2(300f, 62f));
        primaryLabel = primaryButton.GetComponentInChildren<TMP_Text>();
    }

    private void BuildModal()
    {
        modalRoot = CreatePanel(canvas.transform, "ModalOverlay", new Color(0f, 0f, 0f, 0.72f)).gameObject;
        var overlayRt = modalRoot.GetComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;

        modalPanel = CreatePanel(modalRoot.transform, "ModalPanel", new Color(0.07f, 0.09f, 0.13f, 0.98f)).gameObject;
        SetRect(modalPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 700f));

        modalTitle = CreateText(modalPanel.transform, "Title", "", 34f, new Color(1f, 0.84f, 0.45f), TextAlignmentOptions.Left);
        SetRect(modalTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(40f, -30f), new Vector2(-80f, 52f));

        modalBody = CreateText(modalPanel.transform, "Body", "", 19f, new Color(0.86f, 0.89f, 0.95f), TextAlignmentOptions.TopLeft);
        SetRect(modalBody.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(40f, -94f), new Vector2(-80f, 100f));

        var offers = CreatePanel(modalPanel.transform, "Offers", new Color(1f, 1f, 1f, 0f));
        SetRect(offers.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(40f, -210f), new Vector2(-80f, 310f));
        offerContainer = offers.GetComponent<RectTransform>();
        offers.GetComponent<Image>().raycastTarget = false;
    }

    private void BuildToast()
    {
        var toast = CreatePanel(canvas.transform, "Toast", new Color(0.03f, 0.04f, 0.06f, 0.92f));
        SetRect(toast.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 30f), new Vector2(760f, 58f));

        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;

        toastLabel = CreateText(toast.transform, "Text", "", 19f, Color.white, TextAlignmentOptions.Center);
        var rt = toastLabel.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(14f, 4f);
        rt.offsetMax = new Vector2(-14f, -4f);
    }

    private void RefreshAll()
    {
        if (loop == null) return;

        RefreshStats();

        bool modal = loop.Phase != GameLoopPhase.Day && loop.Phase != GameLoopPhase.Night;
        modalRoot.SetActive(modal);
        primaryButton.gameObject.SetActive(!modal);

        ClearModalButtons();
        ClearOfferRows();

        if (!modal) return;

        switch (loop.Phase)
        {
            case GameLoopPhase.Morning:
                SetModal("Утро", $"День {loop.DayNumber} Начало Дня", 1);
                AddModalButton("Начать подготовку", new Color(0.25f, 0.68f, 0.38f), loop.StartDay, 0, 1);
                break;

            case GameLoopPhase.Preparation:
                SetModal("Подготовка", $"Закупить Товар Оптом Деньги {loop.Money:F0} РУБ Энергия {loop.DayStartEnergyCost:F0}", 0);
                BuildOfferRows();
                AddModalButton("Открыть магазин", new Color(0.25f, 0.68f, 0.38f), loop.OpenShop, 0, 1);
                break;

            case GameLoopPhase.NightChoice:
                SetModal("Ночь Точка Выбора",
                    $"Дневная Выручка {loop.DayRevenue:F0} РУБ Продаж {loop.DaySales} Безопасно Спать Рост Энергия Рискованно Ночная Торговля Стоимость {loop.NightStartEnergyCost:F0} Энергия",
                    0);
                AddModalButton("Лечь спать", new Color(0.25f, 0.55f, 0.78f), loop.ChooseSleep, 0, 2);
                AddModalButton("Работать ночью", new Color(0.78f, 0.32f, 0.25f), loop.ChooseStayAwake, 1, 2);
                break;

            case GameLoopPhase.Sleep:
                SetModal(string.IsNullOrEmpty(loop.LastEventTitle) ? "Сон" : loop.LastEventTitle,
                    loop.LastEventBody, 1);
                AddModalButton("Пережить Налёт", new Color(0.25f, 0.68f, 0.38f), loop.ContinueAfterEvent, 0, 1);
                break;

            case GameLoopPhase.Robbery:
                SetModal(string.IsNullOrEmpty(loop.LastEventTitle) ? "Нападение грабителей" : loop.LastEventTitle,
                    loop.LastEventBody, 1);
                AddModalButton("Вернуться К Утру", new Color(0.25f, 0.68f, 0.38f), loop.ContinueAfterEvent, 0, 1);
                break;
        }
    }

    private void SetModal(string title, string body, int buttonCount)
    {
        modalTitle.text = title;
        modalBody.text = body;
        offerContainer.gameObject.SetActive(buttonCount == 0);
    }

    private void BuildOfferRows()
    {
        ClearOfferRows();

        for (int i = 0; i < loop.Offers.Count; i++)
        {
            var offer = loop.Offers[i];

            var row = CreatePanel(offerContainer, $"Offer_{i}", new Color(0.12f, 0.15f, 0.20f, 1f));
            SetRect(row.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -i * 96f), new Vector2(0f, 86f));
            offerRows.Add(row.gameObject);

            var name = CreateText(row.transform, "Name", offer.itemName, 21f, Color.white, TextAlignmentOptions.Left);
            SetRect(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -12f), new Vector2(480f, 30f));

            var prices = CreateText(row.transform, "Prices",
                $"Закуп {offer.wholesalePrice:F0} РУБ Рынок {offer.marketPrice:F0} РУБ",
                15f, new Color(0.72f, 0.78f, 0.88f), TextAlignmentOptions.Left);
            SetRect(prices.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -46f), new Vector2(520f, 26f));

            string buttonText = offer.sold ? "Куплено" : $"Купить {offer.wholesalePrice:F0}";
            Color buttonColor = offer.sold
                ? new Color(0.28f, 0.31f, 0.36f)
                : new Color(0.25f, 0.60f, 0.36f);

            var buyButton = CreateButton(row.transform, buttonText, buttonColor, () => loop.BuyOffer(offer));
            SetRect(buyButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-16f, 0f), new Vector2(200f, 50f));

            if (offer.sold) buyButton.interactable = false;
            else if (loop.Money < offer.wholesalePrice)
            {
                buyButton.interactable = false;
                buttonColor = new Color(0.36f, 0.34f, 0.30f);
                buyButton.GetComponent<Image>().color = buttonColor;
            }
        }

        if (loop.Offers.Count == 0)
        {
            var empty = CreateText(offerContainer, "Empty", "Товар для закупки не найден.", 18f,
                new Color(0.8f, 0.6f, 0.55f), TextAlignmentOptions.Left);
            SetRect(empty.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(0f, 40f));
        }
    }

    private void AddModalButton(string label, Color color, Action onClick, int index, int total)
    {
        var button = CreateButton(modalPanel.transform, label, color, onClick);
        float spacing = 340f;
        float offset = (index - (total - 1) / 2f) * spacing;

        SetRect(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(offset, 34f), new Vector2(320f, 62f));

        modalButtons.Add(button.gameObject);
    }

    private void HandlePhaseChanged(GameLoopPhase phase) => RefreshAll();

    private void RefreshStats()
    {
        if (loop == null) return;

        dayLabel.text = $"День {loop.DayNumber}";
        timeLabel.text = loop.TimeText;
        phaseLabel.text = loop.PhaseTitle;
        hintLabel.text = loop.PhaseHint;
        moneyLabel.text = $"Деньги {loop.Money:F0} РУБ";
        energyLabel.text = $"Энергия {loop.CurrentEnergy:F0}/{loop.MaxEnergy:F0}";

        if (energyFill != null)
        {
            energyFill.rectTransform.sizeDelta = new Vector2(250f * loop.NormalizedEnergy, 0f);

            Color color;
            if (loop.NormalizedEnergy < 0.25f) color = new Color(0.85f, 0.30f, 0.25f);
            else if (loop.NormalizedEnergy < 0.5f) color = new Color(0.95f, 0.70f, 0.22f);
            else color = new Color(0.35f, 0.82f, 0.45f);
            energyFill.color = color;
        }

        if (primaryLabel != null)
            primaryLabel.text = loop.Phase == GameLoopPhase.Day ? "Закрыть магазин" : "Закончить ночь";
    }

    private void OnPrimaryClicked()
    {
        if (loop == null) return;

        if (loop.Phase == GameLoopPhase.Day) loop.EndDay();
        else if (loop.Phase == GameLoopPhase.Night) loop.EndNight();
    }

    private void ShowToast(string message)
    {
        if (toastLabel == null || string.IsNullOrEmpty(message)) return;
        toastLabel.text = message;
        toastGroup.alpha = 1f;
        toastTimer = 3.2f;
    }

    private void ClearOfferRows()
    {
        foreach (var row in offerRows)
            if (row != null) Destroy(row);
        offerRows.Clear();
    }

    private void ClearModalButtons()
    {
        foreach (var button in modalButtons)
            if (button != null) Destroy(button);
        modalButtons.Clear();
    }

    private RectTransform CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;

        return go.GetComponent<RectTransform>();
    }

    private TMP_Text CreateText(Transform parent, string name, string content, float size, Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Overflow;

        return text;
    }

    private Button CreateButton(Transform parent, string label, Color color, Action onClick)
    {
        var rect = CreatePanel(parent, $"Button_{label}", color);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();

        var text = CreateText(rect, "Label", label, 19f, Color.white, TextAlignmentOptions.Center);
        var textRt = text.rectTransform;
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(8f, 2f);
        textRt.offsetMax = new Vector2(-8f, -2f);

        if (onClick != null) button.onClick.AddListener(() => onClick());
        return button;
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;
    }
}
