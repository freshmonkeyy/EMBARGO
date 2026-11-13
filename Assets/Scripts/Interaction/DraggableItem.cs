
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(SpriteRenderer))]
public class DraggableItem : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Drag Settings")]
    public int pixelsPerUnit = 16;
    public ViewSwitcher viewSwitcher;

    [Header("Screen Boundaries")]
    public BoxCollider2D dragBounds;

    [Header("Visible Edges")]
    public int visibleRightPixels = 30;
    public int visibleBottomPixels = 30;

    [Header("Window Handover")]
    public bool allowDragAboveTop = true;

    private Camera mainCamera;
    private SpriteRenderer spriteRenderer;

    private Vector3 dragOffset;
    private bool isDragging;

    void Awake()
    {
        mainCamera = Camera.main;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (!CanDrag())
            return;

        isDragging = true;

        dragOffset = transform.position -
            MouseWorld(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || !CanDrag())
            return;

        Vector3 next =
            MouseWorld(eventData.position) + dragOffset;

        // snap movement to the pixel grid
        int ppu = Mathf.Max(1, pixelsPerUnit);

        next.x = Mathf.Round(next.x * ppu) / ppu;
        next.y = Mathf.Round(next.y * ppu) / ppu;
        next.z = transform.position.z;

        // apply screen boundaries
        if (dragBounds != null)
            next = KeepItemReachable(next);

        transform.position = next;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
    }

    private bool CanDrag()
    {
        // disable dragging during inspection mode
        if (InspectController.Instance != null &&
            InspectController.Instance.IsActive)
            return false;

        // disable dragging during view transitions
        if (viewSwitcher != null && viewSwitcher.IsMoving)
            return false;

        return true;
    }

    private Vector3 KeepItemReachable(Vector3 next)
    {
        Bounds screen = dragBounds.bounds;
        Bounds item = spriteRenderer.bounds;

        int ppu = Mathf.Max(1, pixelsPerUnit);

        // account for different sprite pivots
        Vector3 centerOffset =
            item.center - transform.position;

        Vector3 center = next + centerOffset;

        float visibleRight = Mathf.Min(
            item.size.x,
            Mathf.Max(1, visibleRightPixels) / (float)ppu
        );

        float visibleBottom = Mathf.Min(
            item.size.y,
            Mathf.Max(1, visibleBottomPixels) / (float)ppu
        );

        // keep the document inside the left boundary
        float minX = screen.min.x + item.extents.x;

        // allow partial movement beyond the right edge
        float maxX =
            screen.max.x + item.extents.x - visibleRight;

        // allow partial movement beyond the bottom edge
        float minY =
            screen.min.y - item.extents.y + visibleBottom;

        // original top boundary
        float maxY = screen.max.y - item.extents.y;

        // clamp horizontal movement
        if (minX <= maxX)
            center.x = Mathf.Clamp(center.x, minX, maxX);
        else
            center.x = screen.center.x;

        // allow documents to move freely above the desk
        if (allowDragAboveTop)
        {
            center.y = Mathf.Max(center.y, minY);
        }
        else
        {
            if (minY <= maxY)
                center.y = Mathf.Clamp(center.y, minY, maxY);
            else
                center.y = screen.center.y;
        }

        next.x = center.x - centerOffset.x;
        next.y = center.y - centerOffset.y;

        return next;
    }

    private Vector3 MouseWorld(Vector2 screenPosition)
    {
        float depth =
            transform.position.z -
            mainCamera.transform.position.z;

        return mainCamera.ScreenToWorldPoint(
            new Vector3(
                screenPosition.x,
                screenPosition.y,
                depth
            )
        );
    }
}
