using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Пересобирает панель торговли в сцене Assets/Scenes/Game.unity.
// Меню: Tools → NTO → Построить панель торговли
public static class TradeSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string RowPrefabPath = "Assets/Prefabs/RowPrefab.prefab";
    private const string FontPath = "Assets/TTF-Konkovo-Plain SDF.asset";
    private const string PanelName = "TradePanel";

    [MenuItem("Tools/NTO/Построить панель торговли")]
    public static void BuildFromMenu()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        string error = Build(scene);
        if (error != null)
        {
            EditorUtility.DisplayDialog("Торговля", error, "Ок");
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("Торговля",
            "Панель торговли пересобрана в сцене Game.", "Ок");
    }

    private static string Build(Scene scene)
    {
        Canvas canvas = scene.GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<Canvas>(true))
            .FirstOrDefault(c => c.renderMode == RenderMode.ScreenSpaceOverlay);

        if (canvas == null)
            return "В сцене Game не найден Canvas (Screen Space Overlay).";

        Transform old = canvas.transform.Find(PanelName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) font = TMP_Settings.defaultFontAsset;

        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        GameObject rowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefabPath);
        if (rowPrefab == null)
            return "Не найден префаб строки: " + RowPrefabPath;

        // === Панель ===
        var panelGo = new GameObject(PanelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelGo.transform.SetParent(canvas.transform, false);

        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta = new Vector2(900f, 620f);

        var background = panelGo.GetComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.10f, 0.12f, 0.16f, 0.96f);

        // === Заголовок ===
        TextMeshProUGUI title = CreateText(panelGo.transform, "Title", "Торговля", font, 42,
            TextAlignmentOptions.Left, Color.white);
        SetRect(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(24, -24), new Vector2(400, 56));

        // === Баланс ===
        TextMeshProUGUI wallet = CreateText(panelGo.transform, "WalletText", "Баланс: 0₽", font, 32,
            TextAlignmentOptions.Right, new Color(0.95f, 0.75f, 0.3f));
        SetRect(wallet.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
            new Vector2(-24, -24), new Vector2(420, 56));

        // === Список с прокруткой ===
        var listGo = new GameObject("List", typeof(RectTransform), typeof(Image),
            typeof(ScrollRect), typeof(RectMask2D));
        listGo.transform.SetParent(panelGo.transform, false);

        var listRt = listGo.GetComponent<RectTransform>();
        listRt.anchorMin = Vector2.zero;
        listRt.anchorMax = Vector2.one;
        listRt.offsetMin = new Vector2(24, 170);
        listRt.offsetMax = new Vector2(-24, -96);

        var listBackground = listGo.GetComponent<Image>();
        listBackground.color = new Color(0f, 0f, 0f, 0.25f);

        var scroll = listGo.GetComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;

        var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
        viewportGo.transform.SetParent(listGo.transform, false);
        var viewportRt = viewportGo.GetComponent<RectTransform>();
        viewportRt.anchorMin = Vector2.zero;
        viewportRt.anchorMax = Vector2.one;
        viewportRt.offsetMin = new Vector2(8, 8);
        viewportRt.offsetMax = new Vector2(-8, -8);

        var contentGo = new GameObject("Content", typeof(RectTransform),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(viewportGo.transform, false);

        var contentRt = contentGo.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0, 1);
        contentRt.anchorMax = new Vector2(1, 1);
        contentRt.pivot = new Vector2(0.5f, 1);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0, 0);

        var layout = contentGo.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(4, 4, 4, 4);
        layout.spacing = 4;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = contentGo.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewportRt;
        scroll.content = contentRt;

        // === Результат ===
        TextMeshProUGUI result = CreateText(panelGo.transform, "ResultText", "", font, 28,
            TextAlignmentOptions.Center, Color.white);
        SetRect(result.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(0, 104), new Vector2(840, 50));

        // === Кнопка действия ===
        var buttonGo = new GameObject("ActionButton", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonGo.transform.SetParent(panelGo.transform, false);
        SetRect(buttonGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(320, 64));

        var buttonImage = buttonGo.GetComponent<Image>();
        buttonImage.sprite = uiSprite;
        buttonImage.type = Image.Type.Sliced;
        buttonImage.color = new Color(0.95f, 0.62f, 0.22f, 1f);

        var button = buttonGo.GetComponent<Button>();
        button.targetGraphic = buttonImage;

        TextMeshProUGUI buttonText = CreateText(buttonGo.transform, "Text", "КУПИТЬ", font, 30,
            TextAlignmentOptions.Center, new Color(0.12f, 0.1f, 0.08f));
        buttonText.rectTransform.anchorMin = Vector2.zero;
        buttonText.rectTransform.anchorMax = Vector2.one;
        buttonText.rectTransform.offsetMin = Vector2.zero;
        buttonText.rectTransform.offsetMax = Vector2.zero;

        // === Кнопка закрытия ===
        var closeGo = new GameObject("CloseButton", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(Button));
        closeGo.transform.SetParent(panelGo.transform, false);
        SetRect(closeGo.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1),
            new Vector2(1, 1), new Vector2(-16, -16), new Vector2(48, 48));

        var closeImage = closeGo.GetComponent<Image>();
        closeImage.sprite = uiSprite;
        closeImage.type = Image.Type.Sliced;
        closeImage.color = new Color(0.82f, 0.25f, 0.25f, 1f);

        var closeButton = closeGo.GetComponent<Button>();
        closeButton.targetGraphic = closeImage;

        TextMeshProUGUI closeText = CreateText(closeGo.transform, "Text", "✕", font, 30,
            TextAlignmentOptions.Center, Color.white);
        closeText.rectTransform.anchorMin = Vector2.zero;
        closeText.rectTransform.anchorMax = Vector2.one;
        closeText.rectTransform.offsetMin = Vector2.zero;
        closeText.rectTransform.offsetMax = Vector2.zero;

        // === Логика ===
        var tradeUi = panelGo.AddComponent<TradeUI>();
        tradeUi.tradePanel = panelGo;
        tradeUi.basketContainer = contentRt;
        tradeUi.basketItemPrefab = rowPrefab;
        tradeUi.actionButton = button;
        tradeUi.closeButton = closeButton;
        tradeUi.resultText = result;
        tradeUi.walletText = wallet;

        DialogueTradeBridge bridge = scene.GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<DialogueTradeBridge>(true))
            .FirstOrDefault();
        if (bridge != null) bridge.tradeUI = tradeUi;

        panelGo.SetActive(false);
        return null;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text,
        TMP_FontAsset font, float size, TextAlignmentOptions alignment, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
    }
}
