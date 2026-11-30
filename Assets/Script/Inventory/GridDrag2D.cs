using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class GridDrag2D : MonoBehaviour
{
    private static readonly List<GridDrag2D> AllItems = new List<GridDrag2D>();

    [Header("Описание предмета")]
    [SerializeField] private string itemName = "Предмет";
    [SerializeField] private string rarity = "Обычная";
    [SerializeField] private int marketPrice = 100;

    [Header("Привязка к компоненту Grid")]
    [SerializeField] private Grid targetGrid;
    [SerializeField] private bool useGridCellSize = true;
    [SerializeField] private Vector2 cellSize = new Vector2(1f, 1f);
    [SerializeField] private Vector2 cellOffset = new Vector2(0.5f, 0.5f);

    [Header("Размер этого объекта (в клетках)")]
    [Tooltip("Сколько клеток занимает объект по ширине (X) и высоте (Y)")]
    [SerializeField] private Vector2Int itemSize = new Vector2Int(1, 1);

    [Header("Границы области (в индексах клеток)")]
    [SerializeField] private bool useBounds = true;
    [SerializeField] private Vector2Int minCell = new Vector2Int(0, 0);
    [SerializeField] private Vector2Int maxCell = new Vector2Int(7, 5);

    public string ItemName => itemName;
    public int MarketPrice => marketPrice;
    public Vector2Int ItemSize => itemSize;

    [Header("Подсветка и слой при перетаскивании")]
    [SerializeField] private int dragSortingOrder = 1;
    [SerializeField] private Color validColor = Color.white;
    [SerializeField] private Color invalidColor = new Color(1f, 0.4f, 0.4f, 0.8f);

    [Header("Обводка")]
    [SerializeField] private float outlineThickness = 2f;

    private Camera cam;
    private Collider2D myCollider;
    private bool isDragging;
    private bool isHovering;
    private Vector3 grabOffset;
    private Vector2Int anchorCell;
    private Vector2Int lastValidCell;
    private int originalSortingOrder;
    private SpriteRenderer spriteRenderer;
    private bool active;
    private MaterialPropertyBlock outlineBlock;

    void OnEnable()
    {
        if (!AllItems.Contains(this))
            AllItems.Add(this);
    }

    void OnDisable()
    {
        AllItems.Remove(this);
        if (isHovering && ItemTooltipUI.Instance != null)
        {
            isHovering = false;
            ItemTooltipUI.Instance.Hide();
        }
    }

    void Awake()
    {
        cam = Camera.main;
        myCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalSortingOrder = spriteRenderer.sortingOrder;

        if (targetGrid == null)
            targetGrid = FindAnyObjectByType<Grid>();

        itemSize.x = Mathf.Max(1, itemSize.x);
        itemSize.y = Mathf.Max(1, itemSize.y);
    }

    void Start()
    {
        anchorCell = WorldToAnchorCell(transform.position);
        if (useBounds)
            anchorCell = ClampAnchorCell(anchorCell);

        // Если клетка занята (например, только что купленный предмет) — ищем свободную.
        if (!CanPlaceAt(anchorCell))
            anchorCell = FindFreeCell();

        lastValidCell = anchorCell;
        transform.position = AnchorCellToWorld(anchorCell);
    }

    private Vector2Int FindFreeCell()
    {
        if (!useBounds) return anchorCell;

        int maxX = Mathf.Max(minCell.x, maxCell.x - (itemSize.x - 1));
        int maxY = Mathf.Max(minCell.y, maxCell.y - (itemSize.y - 1));

        for (int y = minCell.y; y <= maxY; y++)
        {
            for (int x = minCell.x; x <= maxX; x++)
            {
                var cell = new Vector2Int(x, y);
                if (CanPlaceAt(cell)) return cell;
            }
        }

        return anchorCell;
    }

    void Update()
    {
        if (Mouse.current == null || cam == null) return;

        Vector3 mouseScreen = Mouse.current.position.value;
        mouseScreen.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = transform.position.z;

        bool hit = myCollider.OverlapPoint(mouseWorld);

        // Клики по UI (панель торговли и т.п.) не должны хватать предметы в мире.
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // Отслеживание наведения курсора для показа тултипа
        if (!isDragging)
        {
            if (hit && !overUI && !isHovering)
            {
                isHovering = true;
                if (ItemTooltipUI.Instance != null)
                    ItemTooltipUI.Instance.Show(itemName, rarity, marketPrice);
            }
            else if ((!hit || overUI) && isHovering)
            {
                isHovering = false;
                if (ItemTooltipUI.Instance != null)
                    ItemTooltipUI.Instance.Hide();
            }
        }

        if (Mouse.current.leftButton.wasPressedThisFrame && !overUI)
        {
            if (hit)
            {
                isDragging = true;
                grabOffset = transform.position - mouseWorld;
                lastValidCell = anchorCell;

                if (ItemTooltipUI.Instance != null)
                    ItemTooltipUI.Instance.Hide();

                if (spriteRenderer != null)
                {
                    originalSortingOrder = spriteRenderer.sortingOrder;
                    spriteRenderer.sortingOrder = dragSortingOrder;
                }
            }
        }

        if (Mouse.current.rightButton.wasPressedThisFrame && !overUI)
        {
            if (hit)
            {
                // В магазине ПКМ по своему предмету не должен добавлять его в покупки.
                var tradeUi = FindAnyObjectByType<TradeUI>();
                bool merchantOpen = tradeUi != null && tradeUi.IsOpen && tradeUi.IsMerchantMode;

                if (!merchantOpen && TradeSystem.Instance != null)
                {
                    SetOutline();
                    TradeSystem.Instance.ToggleInBasket(this, itemName, marketPrice);
                }
            }
        }

        if (isDragging && Mouse.current.leftButton.isPressed)
        {
            Vector3 targetPos = mouseWorld + grabOffset;
            Vector2Int candidate = WorldToAnchorCell(targetPos);

            if (useBounds)
                candidate = ClampAnchorCell(candidate);

            anchorCell = candidate;
            transform.position = AnchorCellToWorld(anchorCell);

            UpdateVisual(CanPlaceAt(anchorCell));
        }

        if (isDragging && Mouse.current.leftButton.wasReleasedThisFrame)
        {
            isDragging = false;

            if (CanPlaceAt(anchorCell))
            {
                lastValidCell = anchorCell;
            }
            else
            {
                anchorCell = lastValidCell;
                transform.position = AnchorCellToWorld(anchorCell);
            }

            if (spriteRenderer != null)
                spriteRenderer.sortingOrder = originalSortingOrder;

            UpdateVisual(true);

            // Если курсор всё ещё на предмете после отпускания — снова показываем описание
            if (myCollider.OverlapPoint(mouseWorld))
            {
                isHovering = true;
                if (ItemTooltipUI.Instance != null)
                    ItemTooltipUI.Instance.Show(itemName, rarity, marketPrice);
            }
            else
            {
                isHovering = false;
            }
        }
    }

    private Vector2 GetActiveCellSize()
    {
        if (targetGrid != null && useGridCellSize)
        {
            return new Vector2(
                Mathf.Max(0.0001f, targetGrid.cellSize.x),
                Mathf.Max(0.0001f, targetGrid.cellSize.y)
            );
        }
        return new Vector2(
            Mathf.Max(0.0001f, cellSize.x),
            Mathf.Max(0.0001f, cellSize.y)
        );
    }

    private Vector2Int WorldToAnchorCell(Vector3 worldCenterPos)
    {
        Vector2 size = GetActiveCellSize();
        Vector3 localCenter = targetGrid != null
            ? targetGrid.transform.InverseTransformPoint(worldCenterPos)
            : worldCenterPos;

        float bottomLeftX = localCenter.x - (itemSize.x - 1) * size.x * 0.5f;
        float bottomLeftY = localCenter.y - (itemSize.y - 1) * size.y * 0.5f;

        int cx = Mathf.RoundToInt((bottomLeftX - cellOffset.x) / size.x);
        int cy = Mathf.RoundToInt((bottomLeftY - cellOffset.y) / size.y);
        return new Vector2Int(cx, cy);
    }

    private Vector3 AnchorCellToWorld(Vector2Int cell)
    {
        Vector2 size = GetActiveCellSize();
        float bottomLeftX = cell.x * size.x + cellOffset.x;
        float bottomLeftY = cell.y * size.y + cellOffset.y;

        Vector3 localCenter = new Vector3(
            bottomLeftX + (itemSize.x - 1) * size.x * 0.5f,
            bottomLeftY + (itemSize.y - 1) * size.y * 0.5f,
            0f
        );

        Vector3 worldPos = targetGrid != null
            ? targetGrid.transform.TransformPoint(localCenter)
            : localCenter;

        worldPos.z = transform.position.z;
        return worldPos;
    }

    private Vector2Int ClampAnchorCell(Vector2Int cell)
    {
        int maxAllowedX = Mathf.Max(minCell.x, maxCell.x - (itemSize.x - 1));
        int maxAllowedY = Mathf.Max(minCell.y, maxCell.y - (itemSize.y - 1));

        return new Vector2Int(
            Mathf.Clamp(cell.x, minCell.x, maxAllowedX),
            Mathf.Clamp(cell.y, minCell.y, maxAllowedY)
        );
    }

    private bool CanPlaceAt(Vector2Int candidateAnchor)
    {
        RectInt myRect = new RectInt(candidateAnchor.x, candidateAnchor.y, itemSize.x, itemSize.y);

        if (useBounds)
        {
            if (myRect.xMin < minCell.x || myRect.yMin < minCell.y ||
                myRect.xMax - 1 > maxCell.x || myRect.yMax - 1 > maxCell.y)
            {
                return false;
            }
        }

        foreach (var item in AllItems)
        {
            if (item == this) continue;

            RectInt otherRect = new RectInt(
                item.anchorCell.x,
                item.anchorCell.y,
                item.itemSize.x,
                item.itemSize.y
            );

            if (myRect.Overlaps(otherRect))
                return false;
        }

        return true;
    }

    // Проверяет, поместится ли предмет с заданным размером в свободную ячейку.
    public bool CanFit(int width, int height)
    {
        int w = Mathf.Max(1, width);
        int h = Mathf.Max(1, height);

        int maxX = Mathf.Max(minCell.x, maxCell.x - (w - 1));
        int maxY = Mathf.Max(minCell.y, maxCell.y - (h - 1));

        for (int y = minCell.y; y <= maxY; y++)
        {
            for (int x = minCell.x; x <= maxX; x++)
            {
                var rect = new RectInt(x, y, w, h);
                if (useBounds &&
                    (rect.xMin < minCell.x || rect.yMin < minCell.y ||
                     rect.xMax - 1 > maxCell.x || rect.yMax - 1 > maxCell.y))
                    continue;

                bool free = true;
                foreach (var item in AllItems)
                {
                    if (item == this) continue;

                    var otherRect = new RectInt(
                        item.anchorCell.x,
                        item.anchorCell.y,
                        item.itemSize.x,
                        item.itemSize.y
                    );

                    if (rect.Overlaps(otherRect))
                    {
                        free = false;
                        break;
                    }
                }

                if (free) return true;
            }
        }

        return false;
    }

    private void UpdateVisual(bool isValid)
    {
        if (spriteRenderer != null)
            spriteRenderer.color = isValid ? validColor : invalidColor;
    }

    public void SetOutline()
    {
        active = !active;
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) return;

        if (outlineBlock == null)
            outlineBlock = new MaterialPropertyBlock();

        spriteRenderer.GetPropertyBlock(outlineBlock);
        outlineBlock.SetFloat("_OutlineEnabled", active ? 1f : 0f);
        outlineBlock.SetFloat("_OutlineSize", outlineThickness);
        spriteRenderer.SetPropertyBlock(outlineBlock);
    }

    void OnDrawGizmosSelected()
    {
        Vector2 size = GetActiveCellSize();

        if (useBounds)
        {
            Gizmos.color = Color.green;
            for (int x = minCell.x; x <= maxCell.x; x++)
            {
                for (int y = minCell.y; y <= maxCell.y; y++)
                {
                    Vector3 localPos = new Vector3(x * size.x + cellOffset.x, y * size.y + cellOffset.y, 0f);
                    Vector3 center = targetGrid != null ? targetGrid.transform.TransformPoint(localPos) : localPos;
                    center.z = transform.position.z;
                    Gizmos.DrawWireCube(center, new Vector3(size.x, size.y, 0.01f));
                }
            }
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x * itemSize.x, size.y * itemSize.y, 0.01f));
    }
}
