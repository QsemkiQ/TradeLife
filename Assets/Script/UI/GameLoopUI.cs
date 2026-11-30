using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Интерфейс суточного цикла. Вся статичная часть лежит в сцене/префабе, код только обновляет данные.
public class GameLoopUI : MonoBehaviour
{
    private GameLoopManager loop;

    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject modalRoot;
    [SerializeField] private GameObject modalPanel;
    [SerializeField] private RectTransform offerContainer;
    [SerializeField] private TMP_Text modalTitle;
    [SerializeField] private TMP_Text modalBody;
    [SerializeField] private TMP_Text toastLabel;
    [SerializeField] private TMP_Text primaryLabel;
    [SerializeField] private Button primaryButton;
    [SerializeField] private CanvasGroup toastGroup;
    [SerializeField] private GameObject offerRowTemplate;
    [SerializeField] private GameObject modalButtonTemplate;

    [Header("Modal button colors")]
    [SerializeField] private Color confirmButtonColor = new Color(0.47058824f, 0.30588236f, 0.16862746f);
    [SerializeField] private Color sleepButtonColor = new Color(0.47058824f, 0.30588236f, 0.16862746f);
    [SerializeField] private Color nightButtonColor = new Color(0.47058824f, 0.30588236f, 0.16862746f);

    [Header("Buy button colors")]
    [SerializeField] private Color buyAvailableColor = new Color(0.47058824f, 0.30588236f, 0.16862746f);
    [SerializeField] private Color buySoldColor = new Color(0.47058824f, 0.30588236f, 0.16862746f);
    [SerializeField] private Color buyPoorColor = new Color(0.47058824f, 0.30588236f, 0.16862746f);

    private readonly List<GameObject> offerRows = new();
    private readonly List<GameObject> modalButtons = new();

    private float toastTimer;
    private float nextHudRefresh;

    private IEnumerator Start()
    {
        yield return null;

        // Если игра открыта не сразу, а через кнопку из меню, бутстрап мог не сработать.
        GameLoopBootstrap.Ensure(SceneManager.GetActiveScene().name);

        loop = GameLoopManager.Instance;
        if (loop == null)
        {
            Debug.LogError("GameLoopUI: GameLoopManager not found in scene.");
            enabled = false;
            yield break;
        }

        if (!ValidateReferences())
        {
            enabled = false;
            yield break;
        }

        SetupFont();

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

    private bool ValidateReferences()
    {
        bool ok = true;

        ok &= canvas != null;
        ok &= modalRoot != null;
        ok &= modalPanel != null;
        ok &= offerContainer != null;
        ok &= modalTitle != null;
        ok &= modalBody != null;
        ok &= toastLabel != null;
        ok &= primaryLabel != null;
        ok &= primaryButton != null;
        ok &= toastGroup != null;
        ok &= offerRowTemplate != null;
        ok &= modalButtonTemplate != null;

        if (!ok) Debug.LogError("GameLoopUI: scene references are missing. Rebuild the UI prefab.");
        return ok;
    }

    private void SetupFont()
    {
        if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts/TTF-Konkovo-Plain SDF");

        var fallback = TMP_Settings.defaultFontAsset;
        if (font != null && fallback != null && fallback != font)
        {
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!font.fallbackFontAssetTable.Contains(fallback))
                font.fallbackFontAssetTable.Add(fallback);
        }

        if (font == null) font = fallback;
        if (font == null) return;

        foreach (var text in GetComponentsInChildren<TMP_Text>(true))
            text.font = font;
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
                AddModalButton("Начать подготовку", confirmButtonColor, loop.StartDay, 0, 1);
                break;

            case GameLoopPhase.Preparation:
                SetModal("Подготовка", $"Закупить Товар Оптом Деньги {loop.Money:F0} РУБ Энергия {loop.DayStartEnergyCost:F0}", 0);
                BuildOfferRows();
                AddModalButton("Открыть магазин", confirmButtonColor, loop.OpenShop, 0, 1);
                break;

            case GameLoopPhase.NightChoice:
                SetModal("Ночь Точка Выбора",
                    $"Дневная Выручка {loop.DayRevenue:F0} РУБ Продаж {loop.DaySales} Безопасно Спать Рост Энергия Рискованно Ночная Торговля Стоимость {loop.NightStartEnergyCost:F0} Энергия",
                    0);
                AddModalButton("Лечь спать", sleepButtonColor, loop.ChooseSleep, 0, 2);
                AddModalButton("Работать ночью", nightButtonColor, loop.ChooseStayAwake, 1, 2);
                break;

            case GameLoopPhase.Sleep:
                SetModal(string.IsNullOrEmpty(loop.LastEventTitle) ? "Сон" : loop.LastEventTitle,
                    loop.LastEventBody, 1);
                AddModalButton("Пережить Налёт", confirmButtonColor, loop.ContinueAfterEvent, 0, 1);
                break;

            case GameLoopPhase.Robbery:
                SetModal(string.IsNullOrEmpty(loop.LastEventTitle) ? "Нападение грабителей" : loop.LastEventTitle,
                    loop.LastEventBody, 1);
                AddModalButton("Вернуться К Утру", confirmButtonColor, loop.ContinueAfterEvent, 0, 1);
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

            var row = CloneTemplate(offerRowTemplate, offerContainer, $"Offer_{i}");
            SetRect(row.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -i * 96f), new Vector2(0f, 86f));

            FindText(row.transform, "Name").text = offer.itemName;
            FindText(row.transform, "Prices").text =
                $"Закуп {offer.wholesalePrice:F0} РУБ Рынок {offer.marketPrice:F0} РУБ";

            var buyButton = FindButton(row.transform, "BuyButton");
            SetRect(buyButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-16f, 0f), new Vector2(200f, 50f));

            buyButton.onClick.RemoveAllListeners();
            buyButton.onClick.AddListener(() => loop.BuyOffer(offer));

            var label = FindText(buyButton.transform, "Label");
            label.text = offer.sold ? "Куплено" : $"Купить {offer.wholesalePrice:F0}";

            var image = buyButton.GetComponent<Image>();
            if (offer.sold)
            {
                image.color = buySoldColor;
                buyButton.interactable = false;
            }
            else if (loop.Money < offer.wholesalePrice)
            {
                image.color = buyPoorColor;
                buyButton.interactable = false;
            }
            else
            {
                image.color = buyAvailableColor;
                buyButton.interactable = true;
            }

            offerRows.Add(row);
        }

        if (loop.Offers.Count == 0)
        {
            Debug.LogWarning("GameLoopUI: no wholesale offers to show.");
        }
    }

    private void AddModalButton(string label, Color color, Action onClick, int index, int total)
    {
        var buttonGo = CloneTemplate(modalButtonTemplate, modalPanel.transform, $"ModalButton_{index}");
        float spacing = 340f;
        float offset = (index - (total - 1) / 2f) * spacing;

        SetRect(buttonGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(offset, 34f), new Vector2(320f, 62f));

        var button = buttonGo.GetComponent<Button>();
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick());
        buttonGo.GetComponent<Image>().color = color;
        FindText(buttonGo.transform, "Label").text = label;

        modalButtons.Add(buttonGo);
    }

    private GameObject CloneTemplate(GameObject template, Transform parent, string name)
    {
        var go = Instantiate(template, parent, false);
        go.name = name;
        go.SetActive(true);
        return go;
    }

    private static TMP_Text FindText(Transform parent, string name)
    {
        var child = parent.Find(name);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private static Button FindButton(Transform parent, string name)
    {
        var child = parent.Find(name);
        return child != null ? child.GetComponent<Button>() : null;
    }

    private void HandlePhaseChanged(GameLoopPhase phase) => RefreshAll();

    private void RefreshStats()
    {
        if (loop == null) return;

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
