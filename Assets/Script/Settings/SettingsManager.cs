using UnityEngine;
using UnityEngine.UI;

// Глобальные настройки: яркость (затемняющий оверлей) и громкость (AudioListener).
// Создаётся автоматически до загрузки первой сцены и живёт между сценами.
public class SettingsManager : MonoBehaviour
{
    private const string BrightnessKey = "settings.brightness";
    private const string VolumeKey = "settings.volume";
    private const float MaxDarkness = 0.8f;

    public static SettingsManager Instance { get; private set; }

    public float Brightness { get; private set; } = 1f;
    public float Volume { get; private set; } = 0.8f;

    private Image overlayImage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap() => EnsureInstance();

    public static SettingsManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        var go = new GameObject("SettingsManager");
        DontDestroyOnLoad(go);
        return go.AddComponent<SettingsManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Brightness = PlayerPrefs.GetFloat(BrightnessKey, 1f);
        Volume = PlayerPrefs.GetFloat(VolumeKey, 0.8f);

        CreateOverlay();
        ApplyBrightness();
        ApplyVolume();
    }

    private void CreateOverlay()
    {
        var canvasGo = new GameObject("BrightnessOverlay", typeof(Canvas));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767; // поверх всей игры, но без перехвата кликов

        var imageGo = new GameObject("Black", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageGo.transform.SetParent(canvasGo.transform, false);

        overlayImage = imageGo.GetComponent<Image>();
        overlayImage.raycastTarget = false;
        overlayImage.color = Color.black;

        var rt = overlayImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public void SetBrightness(float value)
    {
        Brightness = Mathf.Clamp01(value);
        ApplyBrightness();
        PlayerPrefs.SetFloat(BrightnessKey, Brightness);
    }

    public void SetVolume(float value)
    {
        Volume = Mathf.Clamp01(value);
        ApplyVolume();
        PlayerPrefs.SetFloat(VolumeKey, Volume);
    }

    // Записываем настройки на диск не на каждый кадр перетаскивания, а при выходе.
    public void Save() => PlayerPrefs.Save();

    private void OnApplicationQuit() => PlayerPrefs.Save();

    private void ApplyBrightness()
    {
        if (overlayImage == null) return;

        float alpha = (1f - Brightness) * MaxDarkness;
        var color = overlayImage.color;
        color.a = alpha;
        overlayImage.color = color;
        overlayImage.enabled = alpha > 0.001f;
    }

    private void ApplyVolume()
    {
        AudioListener.volume = Volume;
    }
}
