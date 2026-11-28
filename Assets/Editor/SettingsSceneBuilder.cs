using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Собирает готовый экран настроек в сцене Assets/Scenes/Setings.unity.
// Меню: Tools → NTO → Построить меню настроек
public static class SettingsSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Setings.unity";
    private const string MenuScenePath = "Assets/Scenes/Menu.unity";
    private const string FaderPrefabPath = "Assets/Prefabs/Fader.prefab";
    private const string FontPath = "Assets/TTF-Konkovo-Plain SDF.asset";
    private const string RootName = "SettingsMenu";

    private static readonly Vector2 Center = new(0.5f, 0.5f);

    [MenuItem("Tools/NTO/Построить меню настроек")]
    public static void BuildFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
        EditorUtility.DisplayDialog("Настройки", "Меню настроек собрано в сцене Setings.", "Ок");
    }

    // Аккуратно дорабатывает уже открытую сцену Setings, не пересобирая весь UI.
    // Нужно, если сцена открыта с несохранёнными изменениями.
    [MenuItem("Tools/NTO/Добавить плавный переход кнопке Меню")]
    public static void AddTransitionToOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Настройки",
                "Сначала открой сцену Assets/Scenes/Setings.unity.", "Ок");
            return;
        }

        var menuButton = scene.GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<Button>(true))
            .FirstOrDefault(button => button.name == "MenuButton");

        if (menuButton == null)
        {
            EditorUtility.DisplayDialog("Настройки",
                "В сцене не найдена кнопка MenuButton.", "Ок");
            return;
        }

        var transition = menuButton.GetComponent<scene_transition>();
        if (transition == null)
            transition = menuButton.gameObject.AddComponent<scene_transition>();

        transition.SceneName = "Menu";
        EnsureFaderInScene(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        EditorUtility.DisplayDialog("Настройки",
            "Кнопка «Меню» использует scene_transition. Fader добавлен в сцену.", "Ок");
    }

    // Точка входа для Unity в batchmode.
    public static void BuildFromCommandLine()
    {
        try
        {
            Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[SettingsSceneBuilder] Меню настроек успешно собрано.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[SettingsSceneBuilder] Ошибка: " + e);
            EditorApplication.Exit(1);
        }
    }

    private static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var oldRoot = scene.GetRootGameObjects().FirstOrDefault(go => go.name == RootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) font = TMP_Settings.defaultFontAsset;

        var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var backgroundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        var knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // === Canvas ===
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(root.transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // === Фон ===
        var bg = CreateUIObject("Background", canvasGo.transform);
        var bgImage = bg.AddComponent<Image>();
        bgImage.color = new Color(0.10f, 0.12f, 0.16f, 1f);
        Stretch(bg.GetComponent<RectTransform>());

        // === Панель ===
        var panel = CreateUIObject("Panel", canvasGo.transform);
        var panelImage = panel.AddComponent<Image>();
        panelImage.sprite = uiSprite;
        panelImage.type = Image.Type.Sliced;
        panelImage.color = new Color(0.16f, 0.18f, 0.24f, 0.98f);
        SetRect(panel, Center, Center, Center, new Vector2(0, -20), new Vector2(1000, 640));

        // === Заголовок ===
        var title = CreateText(panel.transform, "Title", "Настройки", font, 56,
            TextAlignmentOptions.Center, Color.white);
        SetRect(title.gameObject, Center, Center, Center, new Vector2(0, 230), new Vector2(800, 90));

        // === Слайдеры ===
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

        // === Кнопка меню ===
        var menuButtonGo = CreateButton(panel.transform, "MenuButton", "Меню", font, uiSprite);
        SetRect(menuButtonGo, Center, Center, Center, new Vector2(0, -225), new Vector2(300, 76));

        // Плавный переход в меню через существующий scene_transition.
        var transition = menuButtonGo.AddComponent<scene_transition>();
        transition.SceneName = "Menu";

        // === Логика ===
        var settingsUiGo = new GameObject("SettingsUI", typeof(SettingsUI));
        settingsUiGo.transform.SetParent(canvasGo.transform, false);

        var settingsUi = settingsUiGo.GetComponent<SettingsUI>();
        settingsUi.brightnessSlider = brightnessSlider;
        settingsUi.volumeSlider = volumeSlider;
        settingsUi.brightnessValueText = brightnessValueText;
        settingsUi.volumeValueText = volumeValueText;

        // === EventSystem (новая Input System) ===
        // Копируем из Menu, чтобы использовать те же настройки действий, что уже работают в проекте.
        if (!TryCopyEventSystemFromMenu(scene, root.transform))
        {
            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemGo.transform.SetParent(root.transform, false);
            eventSystemGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        // Цвет камеры в тон фону, чтобы не мелькал синий.
        var camera = Object.FindAnyObjectByType<Camera>();
        if (camera != null) camera.backgroundColor = new Color(0.10f, 0.12f, 0.16f, 1f);

        // Плавное затемнение: Fader.prefab (SceneFader) должен быть в сцене.
        EnsureFaderInScene(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureSceneInBuildSettings();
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

        StyleSlider(slider);

        valueText = CreateText(parent, label + "Value", "100%", font, 30,
            TextAlignmentOptions.Right, new Color(0.9f, 0.92f, 0.96f));
        SetRect(valueText.gameObject, Center, Center, Center, new Vector2(340, y), new Vector2(100, 50));

        return slider;
    }

    private static void StyleSlider(Slider slider)
    {
        var background = slider.transform.Find("Background")?.GetComponent<Image>();
        if (background != null) background.color = new Color(0.08f, 0.09f, 0.12f, 1f);

        var fill = slider.transform.Find("Fill Area/Fill")?.GetComponent<Image>();
        if (fill != null) fill.color = new Color(0.95f, 0.62f, 0.22f, 1f);

        var handle = slider.transform.Find("Handle Slide Area/Handle")?.GetComponent<Image>();
        if (handle != null) handle.color = Color.white;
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

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.82f, 1f);
        colors.pressedColor = new Color(0.85f, 0.8f, 0.7f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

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

    private static void EnsureFaderInScene(Scene scene)
    {
        var faderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FaderPrefabPath);
        if (faderPrefab == null)
        {
            Debug.LogWarning("[SettingsSceneBuilder] Не найден префаб Fader: " + FaderPrefabPath);
            return;
        }

        // Не добавляем второй экземпляр, если Fader уже лежит в сцене.
        if (scene.GetRootGameObjects().Any(go => go.GetComponent<SceneFader>() != null)) return;

        var fader = (GameObject)PrefabUtility.InstantiatePrefab(faderPrefab, scene);
        fader.name = "Fader";
    }

    private static void EnsureSceneInBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == ScenePath)) return;

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static bool TryCopyEventSystemFromMenu(Scene targetScene, Transform parent)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath) == null) return false;

        var menuScene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Additive);
        try
        {
            var menuEventSystem = menuScene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<EventSystem>(true))
                .FirstOrDefault();

            if (menuEventSystem == null) return false;

            var copy = Object.Instantiate(menuEventSystem.gameObject);
            copy.name = "EventSystem";
            SceneManager.MoveGameObjectToScene(copy, targetScene);
            copy.transform.SetParent(parent, false);
            return true;
        }
        finally
        {
            EditorSceneManager.CloseScene(menuScene, true);
        }
    }
}
