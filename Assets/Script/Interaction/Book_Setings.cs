using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Книга настроек. Клик левой кнопкой открывает/закрывает меню в этой же сцене.
// Наведение подсвечивает книгу (_OutlineEnabled).
public class Book_Setings : MonoBehaviour
{
    [Header("Меню")]
    [Tooltip("Объект меню в этой же сцене. Если пусто — ищем SettingsUI в сцене автоматически.")]
    public GameObject menuPanel;

    private SpriteRenderer spriteRenderer;
    private bool isHovering = false;
    private bool isDragging = false;
    private Collider2D myCollider;
    private Camera cam;
    private MaterialPropertyBlock outlineBlock;

    void Awake()
    {
        myCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        cam = Camera.main;
    }

    void Update()
    {
        if (Mouse.current == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null || myCollider == null) return;

        Vector3 mouseScreen = Mouse.current.position.value;
        mouseScreen.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = transform.position.z;

        bool hit = myCollider.OverlapPoint(mouseWorld);
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (!isDragging)
        {
            if (hit && !overUI && !isHovering)
            {
                isHovering = true;
                SetOutline(true);
            }
            else if ((!hit || overUI) && isHovering)
            {
                isHovering = false;
                SetOutline(false);
            }
        }

        if (Mouse.current.leftButton.wasPressedThisFrame && hit && !overUI)
        {
            ToggleMenu();
        }

        // Книга не таскается — флаг не липнет навсегда.
        isDragging = false;
    }

    // Открыть/закрыть меню в этой же сцене.
    public void ToggleMenu()
    {
        GameObject panel = ResolveMenuPanel();
        if (panel == null)
        {
            Debug.LogWarning("Book_Setings: меню в этой сцене не найдено. " +
                             "Назначь menuPanel или выполни Tools → NTO → Добавить меню настроек к книге.");
            return;
        }

        panel.SetActive(!panel.activeSelf);
    }

    public void OpenMenu()
    {
        GameObject panel = ResolveMenuPanel();
        if (panel != null) panel.SetActive(true);
    }

    public void CloseMenu()
    {
        GameObject panel = ResolveMenuPanel();
        if (panel != null) panel.SetActive(false);
    }

    private GameObject ResolveMenuPanel()
    {
        if (menuPanel != null) return menuPanel;

        // Автопоиск: меню настроек в этой же сцене, даже если оно выключено.
        var settings = FindAnyObjectByType<SettingsUI>(FindObjectsInactive.Include);
        if (settings != null)
        {
            menuPanel = settings.transform.root.gameObject;
            return menuPanel;
        }

        return null;
    }

    private void SetOutline(bool active)
    {
        if (spriteRenderer == null) return;
        if (outlineBlock == null) outlineBlock = new MaterialPropertyBlock();
        spriteRenderer.GetPropertyBlock(outlineBlock);
        outlineBlock.SetFloat("_OutlineEnabled", active ? 1f : 0f);
        spriteRenderer.SetPropertyBlock(outlineBlock);
    }
}
