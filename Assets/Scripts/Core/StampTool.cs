
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class StampTool : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IPointerClickHandler
{
    [Header("Stamp Type")]
    public StampDecision stampDecision =
        StampDecision.Approved;

    [Header("Imprint Asset")]
    public Sprite imprintSprite;

    [Header("Ink Settings")]
    [Min(1)]
    public int maxUses = 10;

    [SerializeField]
    private int usedCount = 0;

    public int RemainingUses =>
        Mathf.Max(0, maxUses - usedCount);

    public float NextOpacity =>
        RemainingUses > 0
            ? Mathf.Clamp01(
                1f - usedCount * 0.1f
            )
            : 0f;

    [Header("Existing Systems")]
    public ViewSwitcher viewSwitcher;
    public StampManager stampManager;

    [Header("Movement")]
    public int pixelsPerUnit = 16;
    public bool keepInsideCamera = true;

    [Header("Return Home")]
    public bool rightClickReturnsHome = true;

    private Camera mainCamera;
    private SpriteRenderer spriteRenderer;

    private Vector3 homePosition;
    private Vector3 dragOffset;

    private bool isDragging;
    private bool hasBeenPlaced;

    // Avoid accidental stamping on drag release
    private int lastDragEndFrame = -100;

    void Awake()
    {
        mainCamera = Camera.main;

        spriteRenderer =
            GetComponent<SpriteRenderer>();

        homePosition = transform.position;

        usedCount = 0;
        hasBeenPlaced = false;
    }

    private bool CanInteract()
    {
        if (mainCamera == null)
            return false;

        // Prevent dragging during view transitions
        if (viewSwitcher != null &&
            viewSwitcher.IsMoving)
        {
            return false;
        }

        // Prevent stamping during Inspection Mode
        if (InspectController.Instance != null &&
            InspectController.Instance.IsActive)
        {
            return false;
        }

        return true;
    }

    public void OnBeginDrag(
        PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (!CanInteract())
            return;

        isDragging = true;

        dragOffset =
            transform.position -
            MouseWorld(eventData.position);
    }

    public void OnDrag(
        PointerEventData eventData)
    {
        if (!isDragging || !CanInteract())
            return;

        Vector3 next =
            MouseWorld(eventData.position) +
            dragOffset;

        next.z = transform.position.z;

        if (keepInsideCamera)
            next = ClampToCamera(next);

        transform.position = SnapToPixel(next);
    }

    public void OnEndDrag(
        PointerEventData eventData)
    {
        if (!isDragging)
            return;

        isDragging = false;

        // Mark that the stamp has been moved
        hasBeenPlaced = true;

        // Do not count release as a stamp click
        lastDragEndFrame = Time.frameCount;
    }

    public void OnPointerClick(
        PointerEventData eventData)
    {
        if (!CanInteract() || isDragging)
            return;

        // Right click returns the tool home
        if (eventData.button ==
            PointerEventData.InputButton.Right)
        {
            if (rightClickReturnsHome)
                ReturnHome();

            return;
        }

        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        // Drag release must not print a mark
        if (Time.frameCount == lastDragEndFrame)
            return;

        // Require drag and release before stamping
        if (!hasBeenPlaced)
            return;

        if (RemainingUses <= 0)
        {
            Debug.Log(
                gameObject.name + " has no ink left."
            );
            return;
        }

        TryStamp();
    }

    private void TryStamp()
    {
        if (imprintSprite == null)
        {
            Debug.LogWarning(
                "Assign an Imprint Sprite to " +
                gameObject.name,
                this
            );
            return;
        }

        // Search active passport stamp areas
        StampTarget[] targets =
            FindObjectsByType<StampTarget>(
                FindObjectsSortMode.None
            );

        foreach (StampTarget target in targets)
        {
            if (target == null)
                continue;

            // Stamp center must be inside the area
            if (!target.ContainsPoint(transform.position))
                continue;

            float opacity = NextOpacity;

            bool success = target.TryStamp(
                stampDecision,
                transform.position,
                imprintSprite,
                opacity
            );

            if (!success)
                continue;

            // Consume one ink usage
            usedCount++;

            // Register the decision
            if (stampManager != null)
            {
                stampManager.RegisterStamp(target);
            }

            Debug.Log(
                gameObject.name +
                " | Remaining ink: " +
                RemainingUses + "/" + maxUses +
                " | Next opacity: " +
                NextOpacity,
                this
            );

            return;
        }

        Debug.Log(
            "No available Passport StampTarget " +
            "at this position.",
            this
        );
    }

    public void ReturnHome()
    {
        if (isDragging)
            return;

        transform.position = homePosition;

        hasBeenPlaced = false;
    }

    // Optional refill for later gameplay
    public void RefillInk()
    {
        usedCount = 0;
    }

    private Vector3 MouseWorld(
        Vector2 screenPosition)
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

    private Vector3 ClampToCamera(Vector3 next)
    {
        if (mainCamera == null ||
            !mainCamera.orthographic ||
            spriteRenderer == null)
        {
            return next;
        }

        float cameraHeight =
            mainCamera.orthographicSize;

        float cameraWidth =
            cameraHeight * mainCamera.aspect;

        Vector3 cameraPosition =
            mainCamera.transform.position;

        Bounds spriteBounds =
            spriteRenderer.bounds;

        Vector3 centerOffset =
            spriteBounds.center - transform.position;

        Vector3 center =
            next + centerOffset;

        float minX =
            cameraPosition.x -
            cameraWidth +
            spriteBounds.extents.x;

        float maxX =
            cameraPosition.x +
            cameraWidth -
            spriteBounds.extents.x;

        float minY =
            cameraPosition.y -
            cameraHeight +
            spriteBounds.extents.y;

        float maxY =
            cameraPosition.y +
            cameraHeight -
            spriteBounds.extents.y;

        if (minX <= maxX)
            center.x = Mathf.Clamp(
                center.x, minX, maxX
            );

        if (minY <= maxY)
            center.y = Mathf.Clamp(
                center.y, minY, maxY
            );

        next.x = center.x - centerOffset.x;
        next.y = center.y - centerOffset.y;

        return next;
    }

    private Vector3 SnapToPixel(Vector3 position)
    {
        float ppu = Mathf.Max(
            1,
            pixelsPerUnit
        );

        position.x =
            Mathf.Round(position.x * ppu) / ppu;

        position.y =
            Mathf.Round(position.y * ppu) / ppu;

        return position;
    }

    void OnDisable()
    {
        isDragging = false;
    }
}
