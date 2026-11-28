using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class ShowMyMoney : MonoBehaviour
{
    [Header("Настройки обводки")]
    [SerializeField] private float outlineThickness = 2f;

    private SpriteRenderer spriteRenderer;
    private bool isHovering = false;
    private bool isDragging = false;
    private Collider2D myCollider;
    private Camera cam;
    private MaterialPropertyBlock outlineBlock;
    private PlayerWallet wallet;

    void Awake()
    {
        myCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        cam = Camera.main;
    }

    void Start()
    {
        BindWallet();
    }

    void OnDestroy()
    {
        if (wallet != null)
            wallet.OnMoneyChanged -= OnMoneyChanged;
    }

    private void BindWallet()
    {
        if (wallet != null) return;

        wallet = PlayerWallet.Instance;
        if (wallet != null)
            wallet.OnMoneyChanged += OnMoneyChanged;
    }

    void Update()
    {
        if (wallet == null) BindWallet();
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
                ShowCurrentMoney();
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

    private void OnMoneyChanged(float money)
    {
        if (isHovering && !isDragging)
            ShowMoney(money);
    }

    private void ShowCurrentMoney()
    {
        if (wallet != null)
            ShowMoney(wallet.Money);
    }

    private void ShowMoney(float money)
    {
        if (ItemTooltipUI.Instance != null)
            ItemTooltipUI.Instance.SayMyName($"{money:F0}");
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
