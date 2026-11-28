using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class SayMyName : MonoBehaviour
{
    [Header("Настройки обводки")]
    [SerializeField] private float outlineThickness = 2f;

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

    void Start()
    {
        if (TimeOfDayManager.Instance != null)
            TimeOfDayManager.Instance.OnTimeChanged += OnTimeUpdated;
    }

    void OnDestroy()
    {
        if (TimeOfDayManager.Instance != null)
            TimeOfDayManager.Instance.OnTimeChanged -= OnTimeUpdated;
    }

    void Update()
    {
        if (Mouse.current == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 mouseScreen = Mouse.current.position.value;
        mouseScreen.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = transform.position.z;

        bool hit = myCollider.OverlapPoint(mouseWorld);

        if (!isDragging)
        {
            if (hit && !isHovering)
            {
                isHovering = true;
                SetOutline(true);
                ShowCurrentTime();
            }
            else if (!hit && isHovering)
            {
                isHovering = false;
                SetOutline(false);
                if (ItemTooltipUI.Instance != null)
                    ItemTooltipUI.Instance.Hide();
            }
        }
    }

    private void OnTimeUpdated(int h, int m)
    {
        if (isHovering && !isDragging)
        {
            ShowTime(h, m);
        }
    }

    private void ShowCurrentTime()
    {
        if (TimeOfDayManager.Instance != null)
            ShowTime(TimeOfDayManager.Instance.Hour, TimeOfDayManager.Instance.Minute);
    }

    private void ShowTime(int h, int m)
    {
        if (ItemTooltipUI.Instance != null)
            ItemTooltipUI.Instance.SayMyName($"{h:00}:{m:00}");
    }

    private void SetOutline(bool active)
    {
        if (spriteRenderer == null) return;
        if (outlineBlock == null) outlineBlock = new MaterialPropertyBlock();

        spriteRenderer.GetPropertyBlock(outlineBlock);
        outlineBlock.SetFloat("_OutlineEnabled", active ? 1f : 0f);
        outlineBlock.SetFloat("_OutlineSize", outlineThickness);
        spriteRenderer.SetPropertyBlock(outlineBlock);
    }
}
