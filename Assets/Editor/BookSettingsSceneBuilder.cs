using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Собирает меню настроек ПРЯМО В СЦЕНЕ Game и привязывает его ко всем книгам (Book_Setings).
// Меню не открывает отдельную сцену — оно просто включается панелью.
//
// Меню: Tools → NTO → Добавить меню настроек к книге
public static class BookSettingsSceneBuilder
{
    private const string GameScenePath = "Assets/Scenes/Game.unity";
    private const string SetingsScenePath = "Assets/Scenes/Setings.unity";
    private const string FontPath = "Assets/TTF-Konkovo-Plain SDF.asset";
    private const string RootName = "SettingsMenu";

    private static readonly Vector2 Center = new(0.5f, 0.5f);

    [MenuItem("Tools/NTO/Добавить меню настроек к книге")]
    public static void BuildFromMenu()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        if (!scene.IsValid() || scene.path != GameScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        }

        // Уже есть своё меню в этой сцене — просто привязываем его к книгам.
        var existing = scene.GetRootGameObjects().FirstOrDefault(go => go.name == RootName);

        // Нет в сцене Game, но есть в сцене Setings — переносим его сюда.
        if (existing == null) existing = TryCopySettingsMenuFromSetings(scene);

        // Ни там, ни тут — собираем своё меню в этой же сцене.
        GameObject menuRoot = existing != null ? existing : BuildMenu(scene);

        int linked = LinkBooks(scene, menuRoot);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        EditorUtility.DisplayDialog("Настройки",
            "Меню настроек " + (existing != null ? "найдено" : "собрано") + " в сцене Game.\n" +
            "Привязано книг: " + linked + "\n" +
            "Меню скрыто. Клик по книге откроет/закроет его.", "Ок");
    }

    // Переносит готовое меню (root "SettingsMenu") из отдельной сцены в сцену Game.
    private static GameObject TryCopySettingsMenuFromSetings(UnityEngine.SceneManagement.Scene scene)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SetingsScenePath) == null) return null;

        var additive = EditorSceneManager.OpenScene(SetingsScenePath, OpenSceneMode.Additive);
        try
        {
            var source = additive.GetRootGameObjects().FirstOrDefault(go => go.name == RootName);
            if (source == null) return null;

            var copy = Object.Instantiate(source);
            copy.name = RootName;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, scene);

            // Меню внутри игры не должно уводить в другую сцену.
            foreach (var transition in copy.GetComponentsInChildren<scene_transition>(true))
                Object.DestroyImmediate(transition);

            copy.SetActive(false);
            return copy;
        }
        finally
        {
            EditorSceneManager.CloseScene(additive, true);
        }
    }

    private static GameObject BuildMenu(UnityEngine.SceneManagement.Scene scene)
    {
        var old = scene.GetRootGameObjects().FirstOrDefault(go => go.name == RootName);
        if (old != null) Object.DestroyImmediate(old);

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) font = TMP_Settings.defaultFontAsset;

        var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var backgroundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        var knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        var root = new GameObject(RootName);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);

        // Свой Canvas внутри той же сцены.
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(root.transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500; // поверх всего остального UI

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Полупрозрачный фон + блокировка кликов по игре.
        var bg = CreateUIObject("Background", canvasGo.transform);
        var bgImage = bg.AddComponent<Image>();
        bgImage.color = new Color(0f, 0f, 0f, 0.55f);
        Stretch(bg.GetComponent<RectTransform>());

        // Панель.
        var panel = CreateUIObject("Panel", canvasGo.transform);
        var panelImage = panel.AddComponent<Image>();
        panelImage.sprite = uiSprite;
        panelImage.type = Image.Type.Sliced;
        panelImage.color = new Color(0.16f, 0.18f, 0.24f, 0.98f);
        SetRect(panel, Center, Center, Center, new Vector2(0, -20), new Vector2(1000, 640));

        // Заголовок.
        var title = CreateText(panel.transform, "Title", "Настройки", font, 56,
            TextAlignmentOptions.Center, Color.white);
        SetRect(title.gameObject, Center, Center, Center, new Vector2(0, 230), new Vector2(800, 90));

        // Слайдеры.
        var resources = new DefaultControls.Resources
        {
            standard = uiSprite,
            background = backgroundSprite,
            knob = knobSprite
        };

        var brightnessSlider = CreateSliderRow(panel.transform, "Яркость", 70f, font, resources,
            out var brightnessValueText);
        var volumeSlider = CreateSliderRow(panel.transform, "Громкость", -40f, font, resources,
            out var volumeValueText);

        // Кнопка закрытия.
        var closeGo = CreateButton(panel.transform, "CloseButton", "Закрыть", font, uiSprite);
        SetRect(closeGo, Center, Center, Center, new Vector2(0, -225), new Vector2(300, 76));
        closeGo.GetComponent<Button>().onClick.AddListener(() => root.SetActive(false));

        // Логика настроек.
        var settingsUiGo = new GameObject("SettingsUI", typeof(SettingsUI));
        settingsUiGo.transform.SetParent(canvasGo.transform, false);

        var settingsUi = settingsUiGo.GetComponent<SettingsUI>();
        settingsUi.brightnessSlider = brightnessSlider;
        settingsUi.volumeSlider = volumeSlider;
        settingsUi.brightnessValueText = brightnessValueText;
        settingsUi.volumeValueText = volumeValueText;

        // EventSystem в Game уже есть — второй не добавляем.
        root.SetActive(false);
        return root;
    }

    // Привязывает menuPanel всем Book_Setings в сцене.
    private static int LinkBooks(UnityEngine.SceneManagement.Scene scene, GameObject menuRoot)
    {
        int count = 0;

        foreach (var book in scene.GetRootGameObjects()
                     .SelectMany(go => go.GetComponentsInChildren<Book_Setings>(true)))
        {
            var so = new SerializedObject(book);
            var prop = so.FindProperty("menuPanel");
            if (prop != null)
            {
                prop.objectReferenceValue = menuRoot;
                so.ApplyModifiedPropertiesWithoutUndo();
                count++;
            }
        }

        return count;
    }

    private static Slider CreateSliderRow(Transform parent, string label, float y, TMP_FontAsset font,
        DefaultControls.Resources resources, out TextMeshProUGUI valueText)
    {
        var labelText = CreateText(parent, label + "Label", label, font, 32,
            TextAlignmentOptions.Left, new Color(0.9f, 0.92f, 0.96f));
        SetRect(labelText.gameObject, Center, Center, Center, new Vector2(-340, y), new Vector2(260, 50));

        var sliderGo = DefaultControls.CreateSlider(resources);
        sliderGo.name = label + "Slider";
        sliderGo.transform.SetParent(parent, false);
        SetRect(sliderGo, Center, Center, Center, new Vector2(20, y), new Vector2(440, 30));

        var slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        var background = slider.transform.Find("Background")?.GetComponent<Image>();
        if (background != null) background.color = new Color(0.08f, 0.09f, 0.12f, 1f);

        var fill = slider.transform.Find("Fill Area/Fill")?.GetComponent<Image>();
        if (fill != null) fill.color = new Color(0.95f, 0.62f, 0.22f, 1f);

        var handle = slider.transform.Find("Handle Slide Area/Handle")?.GetComponent<Image>();
        if (handle != null) handle.color = Color.white;

        valueText = CreateText(parent, label + "Value", "100%", font, 30,
            TextAlignmentOptions.Right, new Color(0.9f, 0.92f, 0.96f));
        SetRect(valueText.gameObject, Center, Center, Center, new Vector2(340, y), new Vector2(100, 50));

        return slider;
    }

    private static GameObject CreateButton(Transform parent, string name, string label,
        TMP_FontAsset font, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = new Color(0.95f, 0.62f, 0.22f, 1f);

        var button = go.GetComponent<Button>();
        button.targetGraphic = image;

        var text = CreateText(go.transform, "Text", label, font, 36,
            TextAlignmentOptions.Center, new Color(0.12f, 0.1f, 0.08f));
        Stretch(text.rectTransform);

        return go;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text,
        TMP_FontAsset font, float size, TextAlignmentOptions alignment, Color color)
    {
        var go = CreateUIObject(name, parent);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void SetRect(GameObject go, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
