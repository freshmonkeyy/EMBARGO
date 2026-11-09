
using UnityEngine;
using UnityEngine.EventSystems;

public class DraggableInspectionItem : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int pixelsPerUnit = 11;

    private Camera cam;
    private Vector3 offset;
    private SpriteRenderer spriteRenderer;
    private int originalOrder;
    private bool dragging;

    void Awake()
    {
        cam = Camera.main;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    Vector3 MouseToWorld(Vector2 screenPosition)
    {
        float distance = transform.position.z -
                         cam.transform.position.z;

        return cam.ScreenToWorldPoint(
            new Vector3(
                screenPosition.x,
                screenPosition.y,
                distance
            )
        );
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        dragging = true;

        offset = transform.position -
                 MouseToWorld(eventData.position);

        if (spriteRenderer != null)
        {
            originalOrder = spriteRenderer.sortingOrder;
            spriteRenderer.sortingOrder = 50;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging) return;

        Vector3 pos = MouseToWorld(eventData.position) + offset;

        pos.x = Mathf.Round(pos.x * pixelsPerUnit)
                / pixelsPerUnit;

        pos.y = Mathf.Round(pos.y * pixelsPerUnit)
                / pixelsPerUnit;

        pos.z = transform.position.z;

        transform.position = pos;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        dragging = false;

        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = originalOrder;
    }
}
