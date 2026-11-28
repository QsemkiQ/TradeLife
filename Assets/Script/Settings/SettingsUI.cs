using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Логика экрана настроек: два слайдера.
// Возврат в меню выполняет scene_transition.cs на самой кнопке.
public class SettingsUI : MonoBehaviour
{
    [Header("Слайдеры")]
    public Slider brightnessSlider;
    public Slider volumeSlider;

    [Header("Подписи значений (опционально)")]
    public TMP_Text brightnessValueText;
    public TMP_Text volumeValueText;

    private SettingsManager settings;

    private void Start()
    {
        settings = SettingsManager.EnsureInstance();

        if (brightnessSlider != null)
        {
            brightnessSlider.minValue = 0f;
            brightnessSlider.maxValue = 1f;
            brightnessSlider.SetValueWithoutNotify(settings.Brightness);
            brightnessSlider.onValueChanged.AddListener(OnBrightnessChanged);
            UpdateBrightnessText(settings.Brightness);
        }
        else
        {
            Debug.LogError("SettingsUI: не назначен BrightnessSlider.");
        }

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.SetValueWithoutNotify(settings.Volume);
            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            UpdateVolumeText(settings.Volume);
        }
        else
        {
            Debug.LogError("SettingsUI: не назначен VolumeSlider.");
        }
    }

    private void OnDestroy()
    {
        if (brightnessSlider != null) brightnessSlider.onValueChanged.RemoveListener(OnBrightnessChanged);
        if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);

        // Сохраняем настройки при выходе из сцены настроек, а не на каждый кадр перетаскивания.
        if (settings != null) settings.Save();
    }

    private void OnBrightnessChanged(float value)
    {
        settings.SetBrightness(value);
        UpdateBrightnessText(value);
    }

    private void OnVolumeChanged(float value)
    {
        settings.SetVolume(value);
        UpdateVolumeText(value);
    }

    private void UpdateBrightnessText(float value)
    {
        if (brightnessValueText != null)
            brightnessValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void UpdateVolumeText(float value)
    {
        if (volumeValueText != null)
            volumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }
}
