using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class DraggableItem : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("Drag Settings")]
    public bool canBeDragged = true;
    public int pixelsPerUnit = 16;

    [Header("Existing Systems")]
    public ViewSwitcher viewSwitcher;
    public bool lockDuringInspection = true;

    [Header("Drag Bounds")]
    public Collider2D dragBounds;

    [Range(0.05f, 1f)]
    public float minimumVisibleFraction = 0.25f;

    [Header("Guidebook Only")]
    public bool isGuidebook = false;
    public Transform guidebookTopLimit;

    [Header("Camera")]
    public Camera worldCamera;

    // Used by DocumentReturnController and other systems
    public event Action<DraggableItem> DragReleased;

    private bool isDragging;
    private Vector3 dragOffset;

    private SpriteRenderer itemRenderer;
    private Collider2D itemCollider;

    private void Awake()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        itemRenderer = GetComponent<SpriteRenderer>();
        itemCollider = GetComponent<Collider2D>();
    }

    private bool CanDrag()
    {
        if (!canBeDragged)
            return false;

        if (viewSwitcher != null && viewSwitcher.IsMoving)
            return false;

        if (lockDuringInspection &&
            InspectController.Instance != null &&
            InspectController.Instance.IsActive)
        {
            return false;
        }

        return true;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (!CanDrag())
            return;

        if (worldCamera == null)
            worldCamera = Camera.main;

        if (worldCamera == null)
            return;

        isDragging = true;

        Vector3 mousePosition =
            MouseWorld(eventData.position);

        dragOffset = transform.position - mousePosition;
        dragOffset.z = 0f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || !CanDrag())
            return;

        Vector3 next =
            MouseWorld(eventData.position) + dragOffset;

        // Snap movement to pixel grid
        int ppu = Mathf.Max(1, pixelsPerUnit);

        next.x = Mathf.Round(next.x * ppu) / ppu;
        next.y = Mathf.Round(next.y * ppu) / ppu;
        next.z = transform.position.z;

        // Existing DragBounds
        next = KeepItemReachable(next);

        // SPECIAL: Guidebook cannot enter Eye-to-Eye
        if (isGuidebook && guidebookTopLimit != null)
        {
            float topOffset = GetTopOffset();

            float maximumY =
                guidebookTopLimit.position.y - topOffset;

            // Align maximum Y to pixel grid
            maximumY =
                Mathf.Floor(maximumY * ppu) / ppu;

            next.y = Mathf.Min(next.y, maximumY);
        }

        // Move only once to prevent jitter
        transform.position = next;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        isDragging = false;

        // Notify DocumentReturnController, etc.
        DragReleased?.Invoke(this);
    }

    private Vector3 MouseWorld(Vector2 screenPosition)
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        if (worldCamera == null)
            return transform.position;

        float distance =
            transform.position.z -
            worldCamera.transform.position.z;

        Vector3 screenPoint = new Vector3(
            screenPosition.x,
            screenPosition.y,
            Mathf.Abs(distance)
        );

        Vector3 worldPoint =
            worldCamera.ScreenToWorldPoint(screenPoint);

        worldPoint.z = transform.position.z;

        return worldPoint;
    }

    private Bounds GetItemBounds()
    {
        if (itemRenderer != null)
            return itemRenderer.bounds;

        if (itemCollider != null)
            return itemCollider.bounds;

        SpriteRenderer childRenderer =
            GetComponentInChildren<SpriteRenderer>();

        if (childRenderer != null)
            return childRenderer.bounds;

        return new Bounds(
            transform.position,
            Vector3.zero
        );
    }

    private float GetTopOffset()
    {
        Bounds bounds = GetItemBounds();

        // Distance from object pivot to its top edge
        return bounds.max.y - transform.position.y;
    }

    private Vector3 KeepItemReachable(Vector3 requestedPosition)
    {
        if (dragBounds == null)
            return requestedPosition;

        Bounds area = dragBounds.bounds;
        Bounds item = GetItemBounds();

        if (item.size.x <= 0f || item.size.y <= 0f)
        {
            requestedPosition.x = Mathf.Clamp(
                requestedPosition.x,
                area.min.x,
                area.max.x
            );

            requestedPosition.y = Mathf.Clamp(
                requestedPosition.y,
                area.min.y,
                area.max.y
            );

            return requestedPosition;
        }

        // Offset between pivot and visual center
        Vector3 centerOffset =
            item.center - transform.position;

        float visibleWidth =
            item.size.x * minimumVisibleFraction;

        float visibleHeight =
            item.size.y * minimumVisibleFraction;

        // Permit partial movement outside DragBounds,
        // while keeping part of the item reachable
        float minCenterX =
            area.min.x - item.extents.x + visibleWidth;

        float maxCenterX =
            area.max.x + item.extents.x - visibleWidth;

        float minCenterY =
            area.min.y - item.extents.y + visibleHeight;

        float maxCenterY =
            area.max.y + item.extents.y - visibleHeight;

        Vector3 requestedCenter =
            requestedPosition + centerOffset;

        requestedCenter.x = Mathf.Clamp(
            requestedCenter.x,
            minCenterX,
            maxCenterX
        );

        requestedCenter.y = Mathf.Clamp(
            requestedCenter.y,
            minCenterY,
            maxCenterY
        );

        requestedPosition.x =
            requestedCenter.x - centerOffset.x;

        requestedPosition.y =
            requestedCenter.y - centerOffset.y;

        return requestedPosition;
    }

    private void OnDisable()
    {
        isDragging = false;
    }
}