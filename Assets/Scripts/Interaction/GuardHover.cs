
using UnityEngine;
using UnityEngine.EventSystems;

public class GuardHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("Hover UI")]
    public Canvas pointerCanvas;
    public RectTransform commandIndicator;

    [Header("Position")]
    public Vector2 pointerOffset = new Vector2(20f, 20f);

    [Header("Current Encounter")]
    public EncounterDecisionController decisionController;

    private bool hoverUnlocked = false;
    private bool isHovering = false;
    private EncounterOutcome lastEncounter;

    private void Start()
    {
        if (decisionController != null)
            lastEncounter = decisionController.currentEncounter;

        HideIndicator();
    }

    // Called AFTER interrogation finishes.
    public void UnlockHover()
    {
        hoverUnlocked = true;
    }

    public void LockHover()
    {
        hoverUnlocked = false;
        HideIndicator();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!hoverUnlocked)
            return;

        isHovering = true;

        if (commandIndicator != null)
            commandIndicator.gameObject.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideIndicator();
    }

    private void LateUpdate()
    {
        // Lock again when the traveler changes.
        if (decisionController != null &&
            lastEncounter != decisionController.currentEncounter)
        {
            lastEncounter = decisionController.currentEncounter;
            LockHover();
        }

        if (!hoverUnlocked ||
            !isHovering ||
            pointerCanvas == null ||
            commandIndicator == null)
            return;

        RectTransform canvasRect =
            pointerCanvas.transform as RectTransform;

        Camera uiCamera =
            pointerCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : pointerCanvas.worldCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            Input.mousePosition,
            uiCamera,
            out Vector2 localPoint))
        {
            commandIndicator.localPosition =
                localPoint + pointerOffset;
        }
    }

    private void HideIndicator()
    {
        isHovering = false;

        if (commandIndicator != null)
            commandIndicator.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        LockHover();
    }
}
