using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class BasketItemRow : MonoBehaviour, IPointerClickHandler
{
    [Header("UI")]
    public TMP_Text nameText;
    public Slider priceSlider;
    public TMP_Text priceValueText;
    public TMP_Text rangeHintText;

    [SerializeField] private RectTransform sliderRect;

    private TradeSystem.BasketItem item;
    private TradeSystem trade;
    private bool buyMode;
    private bool ignoreCallback;

    public void Bind(TradeSystem.BasketItem basketItem, TradeSystem tradeSystem, bool buyMode)
    {
        item = basketItem;
        trade = tradeSystem;
        this.buyMode = buyMode;

        if (nameText != null) nameText.text = item.displayName;

        float min = item.marketPrice * 0.5f;
        float max = item.marketPrice * 2f;

        if (priceSlider != null)
        {
            sliderRect = priceSlider.transform as RectTransform;
            priceSlider.minValue = min;
            priceSlider.maxValue = max;
            priceSlider.wholeNumbers = true;

            // В режиме покупки цену менять нельзя — платим цену мерчанта.
            priceSlider.interactable = !buyMode;

            float startValue = Mathf.Clamp(item.playerPrice, min, max);
            ignoreCallback = true;
            priceSlider.value = startValue;
            ignoreCallback = false;

            priceSlider.onValueChanged.RemoveAllListeners();
            priceSlider.onValueChanged.AddListener(OnSliderChanged);
        }

        if (buyMode && sliderRect != null)
            sliderRect.gameObject.SetActive(false);
        else if (sliderRect != null)
            sliderRect.gameObject.SetActive(true);

        UpdatePriceLabel(item.playerPrice);

        if (rangeHintText != null)
            rangeHintText.text = buyMode ? "Цена" : $"От {min:F0} До {max:F0}";
    }

    // Клик по строке в магазине покупает один предмет.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!buyMode || trade == null || item == null) return;
        trade.TryBuyItem(item);
    }

    private void OnSliderChanged(float value)
    {
        if (ignoreCallback) return;
        UpdatePriceLabel(value);
        if (trade != null) trade.SetPlayerPrice(item, value);
    }

    private void UpdatePriceLabel(float value)
    {
        if (priceValueText != null) priceValueText.text = $"{value:F0}";
    }
}
