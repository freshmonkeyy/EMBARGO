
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
    public int visibleTopPixels = 30;
    public int visibleBottomPixels = 30;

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

        // Snap movement to the pixel grid
        int ppu = Mathf.Max(1, pixelsPerUnit);

        next.x = Mathf.Round(next.x * ppu) / ppu;
        next.y = Mathf.Round(next.y * ppu) / ppu;
        next.z = transform.position.z;

        // Limit movement without blocking the Booth Window
        next = KeepItemReachable(next);

        transform.position = next;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
    }

    private bool CanDrag()
    {
        // Disable dragging during Inspection Mode
        if (InspectController.Instance != null &&
            InspectController.Instance.IsActive)
            return false;

        // Disable dragging during view transitions
        if (viewSwitcher != null && viewSwitcher.IsMoving)
            return false;

        return true;
    }

    private Vector3 KeepItemReachable(Vector3 next)
    {
        if (mainCamera == null)
            return next;

        float cameraHeight = mainCamera.orthographicSize;

        float cameraWidth =
            cameraHeight * mainCamera.aspect;

        Vector3 cameraPosition =
            mainCamera.transform.position;

        // Use the camera as the full-screen boundary
        float left = cameraPosition.x - cameraWidth;
        float right = cameraPosition.x + cameraWidth;
        float top = cameraPosition.y + cameraHeight;
        float bottom = cameraPosition.y - cameraHeight;

        Bounds item = spriteRenderer.bounds;

        int ppu = Mathf.Max(1, pixelsPerUnit);

        // Account for different sprite pivots
        Vector3 centerOffset =
            item.center - transform.position;

        Vector3 center = next + centerOffset;

        float visibleBottom = Mathf.Min(
            item.size.y,
            Mathf.Max(1, visibleBottomPixels) / (float)ppu
        );

        // Keep the document inside the left and right edges
        float minX = left + item.extents.x;
        float maxX = right - item.extents.x;

        // Allow partial movement below the screen
        float minY =
            bottom - item.extents.y + visibleBottom;

        // Allow movement through the entire Booth Window
        // Stop only at the very top edge of the camera
        // Keep part of the document visible at the top edge
        float visibleTop = Mathf.Min(
            item.size.y,
            Mathf.Max(1, visibleTopPixels) / (float)ppu
        );

        float maxY = top + item.extents.y - visibleTop;

        if (minX <= maxX)
            center.x = Mathf.Clamp(center.x, minX, maxX);
        else
            center.x = cameraPosition.x;

        if (minY <= maxY)
            center.y = Mathf.Clamp(center.y, minY, maxY);
        else
            center.y = maxY;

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
