
using UnityEngine;
using UnityEngine.EventSystems;

public enum GuidebookTurnDirection
{
    Previous,
    Next
}

[RequireComponent(typeof(BoxCollider2D))]
public class GuidebookPageButton : MonoBehaviour,
    IPointerClickHandler
{
    [Header("Navigation")]
    public GuidebookPager pager;

    public GuidebookTurnDirection direction =
        GuidebookTurnDirection.Next;

    private BoxCollider2D hitbox;
    private bool available = true;

    private void Awake()
    {
        hitbox = GetComponent<BoxCollider2D>();
    }

    public void SetAvailable(bool value)
    {
        available = value;

        if (hitbox == null)
            hitbox = GetComponent<BoxCollider2D>();

        // Disable the click area at the first/last page
        if (hitbox != null)
            hitbox.enabled = available;
    }

    public void OnPointerClick(
        PointerEventData eventData)
    {
        if (!available || pager == null)
            return;

        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        // Don't flip pages after dragging the book
        if (eventData.dragging)
            return;

        if (direction == GuidebookTurnDirection.Previous)
            pager.PreviousPage();
        else
            pager.NextPage();
    }
}
