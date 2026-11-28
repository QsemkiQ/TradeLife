using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class ItemTooltipUI : MonoBehaviour
{
    public static ItemTooltipUI Instance { get; private set; }

    [Header("Ссылки на UI")]
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private TMP_Text InfoText;

    [Header("Отступ от курсора")]
    [SerializeField] private Vector2 cursorOffset = new Vector2(18f, -18f);

    private Canvas parentCanvas;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (panelRect == null)
            panelRect = GetComponent<RectTransform>();

        parentCanvas = GetComponentInParent<Canvas>();
        Hide();
    }

    void Update()
    {
        if (!panelRect.gameObject.activeSelf || Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.value + cursorOffset;

        if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentCanvas.transform as RectTransform,
                mousePos,
                parentCanvas.worldCamera,
                out Vector2 localPoint
            );
            panelRect.localPosition = localPoint;
        }
        else
        {
            panelRect.position = mousePos;
        }
    }

    public void Show(string itemName, string rarity, int marketPrice)
    {
        if (titleText != null) titleText.text = itemName;
        if (rarityText != null) rarityText.text = $"Редкость: {rarity}";
        if (priceText != null) priceText.text = $"Рыночная цена: {marketPrice}";
        if (InfoText != null) InfoText.text = "";

        panelRect.gameObject.SetActive(true);
    }

    public void SayMyName(string Info)
    {
        if (titleText != null) titleText.text = "";
        if (rarityText != null) rarityText.text = "";
        if (priceText != null) priceText.text = "";
        if (InfoText != null) InfoText.text = Info;
        panelRect.gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (panelRect != null)
            panelRect.gameObject.SetActive(false);
    }
}
