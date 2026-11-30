using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Строит статичный UI суточного цикла и кладёт его в Game.unity как экземпляр префаба.
public static class GameLoopUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/GameLoopUI.prefab";
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string FontPath = "Assets/Resources/Fonts/TTF-Konkovo-Plain SDF.asset";

    private static TMP_FontAsset font;

    [MenuItem("Tools/NTO/Построить UI суточного цикла")]
    public static void Build()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            Debug.LogError("GameLoopUIBuilder: font asset not found at " + FontPath);
            return;
        }

        var root = new GameObject("GameLoopUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var ui = root.AddComponent<GameLoopUI>();

        var primaryButton = CreateButton(root.transform, "PrimaryButton", "Закрыть магазин", new Color(0.47058824f, 0.30588236f, 0.16862746f, 1f));
        SetRect(primaryButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-24f, -20f), new Vector2(300f, 62f));
        var primaryLabel = primaryButton.GetComponentInChildren<TMP_Text>();

        var overlay = CreateImage(root.transform, "ModalOverlay", new Color(0f, 0f, 0f, 0.72f));
        Stretch(overlay.rectTransform);

        var panel = CreateImage(overlay.transform, "ModalPanel", new Color(0.07f, 0.09f, 0.13f, 0.98f));
        SetRect(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1000f, 700f));

        var title = CreateText(panel.transform, "Title", "", 34f, new Color(1f, 0.84f, 0.45f), TextAlignmentOptions.Left);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(40f, -30f), new Vector2(-80f, 52f));

        var body = CreateText(panel.transform, "Body", "", 19f, new Color(0.86f, 0.89f, 0.95f), TextAlignmentOptions.TopLeft);
        SetRect(body.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(40f, -94f), new Vector2(-80f, 100f));

        var offers = CreateImage(panel.transform, "Offers", new Color(1f, 1f, 1f, 0f), false);
        SetRect(offers.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(40f, -210f), new Vector2(-80f, 310f));

        var toast = CreateImage(root.transform, "Toast", new Color(0.03f, 0.04f, 0.06f, 0.92f));
        SetRect(toast.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 30f), new Vector2(760f, 58f));

        var toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;

        var toastText = CreateText(toast.transform, "Text", "", 19f, Color.white, TextAlignmentOptions.Center);
        StretchWithMargins(toastText.rectTransform, new Vector2(14f, 4f), new Vector2(-14f, -4f));

        var templates = new GameObject("Templates");
        templates.transform.SetParent(root.transform, false);
        templates.SetActive(false);

        var offerTemplate = CreateImage(templates.transform, "OfferRowTemplate", new Color(0f, 0f, 0f, 0f), false);
        SetRect(offerTemplate.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            Vector2.zero, new Vector2(0f, 86f));

        var offerName = CreateText(offerTemplate.transform, "Name", "", 21f, Color.black, TextAlignmentOptions.Left);
        SetRect(offerName.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(6f, -12f), new Vector2(-480f, 30f));

        var offerPrices = CreateText(offerTemplate.transform, "Prices", "", 15f, Color.black, TextAlignmentOptions.Left);
        SetRect(offerPrices.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(6f, -46f), new Vector2(-520f, 26f));

        var buyButton = CreateButton(offerTemplate.transform, "BuyButton", "Купить", new Color(0.47058824f, 0.30588236f, 0.16862746f, 1f));
        SetRect(buyButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-16f, 0f), new Vector2(200f, 50f));

        var modalButtonTemplate = CreateButton(templates.transform, "ModalButtonTemplate", "Кнопка", new Color(0.47058824f, 0.30588236f, 0.16862746f, 1f));
        SetRect(modalButtonTemplate.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            Vector2.zero, new Vector2(320f, 62f));

        var so = new SerializedObject(ui);
        so.FindProperty("font").objectReferenceValue = font;
        so.FindProperty("canvas").objectReferenceValue = canvas;
        so.FindProperty("modalRoot").objectReferenceValue = overlay.gameObject;
        so.FindProperty("modalPanel").objectReferenceValue = panel.gameObject;
        so.FindProperty("offerContainer").objectReferenceValue = offers.rectTransform;
        so.FindProperty("modalTitle").objectReferenceValue = title;
        so.FindProperty("modalBody").objectReferenceValue = body;
        so.FindProperty("toastLabel").objectReferenceValue = toastText;
        so.FindProperty("primaryLabel").objectReferenceValue = primaryLabel;
        so.FindProperty("primaryButton").objectReferenceValue = primaryButton;
        so.FindProperty("toastGroup").objectReferenceValue = toastGroup;
        so.FindProperty("offerRowTemplate").objectReferenceValue = offerTemplate.gameObject;
        so.FindProperty("modalButtonTemplate").objectReferenceValue = modalButtonTemplate.gameObject;

        var buttonColor = new Color(0.47058824f, 0.30588236f, 0.16862746f, 1f);
        so.FindProperty("confirmButtonColor").colorValue = buttonColor;
        so.FindProperty("sleepButtonColor").colorValue = buttonColor;
        so.FindProperty("nightButtonColor").colorValue = buttonColor;
        so.FindProperty("buyAvailableColor").colorValue = buttonColor;
        so.FindProperty("buySoldColor").colorValue = buttonColor;
        so.FindProperty("buyPoorColor").colorValue = buttonColor;

        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var existing = GameObject.Find("GameLoopUI");
        if (existing != null) Object.DestroyImmediate(existing);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = "GameLoopUI";
        SceneManager.SetActiveScene(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("GameLoopUIBuilder: prefab and scene instance are ready.");
    }

    private static Image CreateImage(Transform parent, string name, Color color, bool raycastTarget = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    private static TMP_Text CreateText(Transform parent, string name, string content, float size, Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Color color)
    {
        var image = CreateImage(parent, name, color);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        var text = CreateText(image.transform, "Label", label, 19f, Color.white, TextAlignmentOptions.Center);
        StretchWithMargins(text.rectTransform, new Vector2(8f, 2f), new Vector2(-8f, -2f));
        return button;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void StretchWithMargins(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = min;
        rt.offsetMax = max;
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
