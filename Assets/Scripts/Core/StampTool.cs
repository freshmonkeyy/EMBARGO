using System.Collections;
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

    // NEW
    [Header("Press Animation")]
    [Tooltip("How many pixels the stamp moves down.")]
    [Min(0)]
    public int pressPixels = 3;

    [Tooltip("1 = no squash.")]
    [Range(0.5f, 1f)]
    public float pressSquash = 0.9f;

    [Min(0.01f)]
    public float pressDownTime = 0.05f;

    [Min(0f)]
    public float pressHoldTime = 0.04f;

    [Min(0.01f)]
    public float pressUpTime = 0.1f;

    [Header("Existing Systems")]
    public ViewSwitcher viewSwitcher;
    public StampManager stampManager;

    [Header("Movement")]
    public int pixelsPerUnit = 16;
    public bool keepInsideCamera = true;

    [Header("Desk Limits - Found Automatically")]
    [Tooltip("Same DragBounds as the guidebook.")]
    public Collider2D dragBounds;

    [Tooltip("Same top limit as the guidebook.")]
    public Transform topLimit;

    [Header("Return Home")]
    public bool rightClickReturnsHome = true;

    private Camera mainCamera;
    private SpriteRenderer spriteRenderer;

    private Vector3 homePosition;
    private Vector3 dragOffset;

    private bool isDragging;
    private bool hasBeenPlaced;

    // The passport this stamp was last used on
    private StampTarget lastPassport;

    // Avoid accidental stamping on drag release
    private int lastDragEndFrame = -100;

    // NEW
    private Coroutine pressRoutine;
    private Vector3 restLocalPosition;
    private Vector3 restLocalScale;

    void Awake()
    {
        mainCamera = Camera.main;

        spriteRenderer =
            GetComponent<SpriteRenderer>();

        homePosition = transform.position;
        restLocalScale = transform.localScale;

        usedCount = 0;
        hasBeenPlaced = false;

        FindDeskLimits();
    }

    // Copies the limits already set on the guidebook.
    private void FindDeskLimits()
    {
        if (dragBounds != null && topLimit != null)
            return;

        DraggableItem[] items =
            FindObjectsByType<DraggableItem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (DraggableItem item in items)
        {
            if (!item.isGuidebook)
                continue;

            if (dragBounds == null)
                dragBounds = item.dragBounds;

            if (topLimit == null)
                topLimit = item.guidebookTopLimit;

            return;
        }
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

    // =====================================
    // DRAG
    // =====================================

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

        // NEW: Dragging cancels the animation.
        StopPressAnimation();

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

        next = SnapToPixel(KeepOnDesk(next));

        transform.position = StayUnderTopLimit(next);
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

    // =====================================
    // CLICK
    // =====================================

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

        // NEW: Cut the previous animation first,
        // so the mark lands in the right place.
        StopPressAnimation();

        TryStamp();
    }

    // =====================================
    // STAMP
    // =====================================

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

            // A new passport gets full ink again.
            if (target != lastPassport)
            {
                lastPassport = target;
                RefillInk();
            }

            // Spamming one passport still dries it up.
            if (RemainingUses <= 0)
            {
                Debug.Log(
                    gameObject.name + " has no ink left."
                );

                return;
            }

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

            // NEW: Play the press animation.
            PlayPressAnimation();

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

    // =====================================
    // NEW - PRESS ANIMATION
    // =====================================

    private void PlayPressAnimation()
    {
        StopPressAnimation();

        restLocalPosition = transform.localPosition;

        pressRoutine =
            StartCoroutine(PressAnimation());
    }

    private void StopPressAnimation()
    {
        if (pressRoutine == null)
            return;

        StopCoroutine(pressRoutine);
        pressRoutine = null;

        // Return to the normal position and size.
        transform.localPosition = restLocalPosition;
        transform.localScale = restLocalScale;
    }

    private IEnumerator PressAnimation()
    {
        float down = Mathf.Max(0.01f, pressDownTime);
        float hold = Mathf.Max(0f, pressHoldTime);
        float up = Mathf.Max(0.01f, pressUpTime);

        float total = down + hold + up;
        float elapsed = 0f;

        while (elapsed < total)
        {
            elapsed += Time.deltaTime;

            float amount;

            if (elapsed < down)
                amount = elapsed / down;
            else if (elapsed < down + hold)
                amount = 1f;
            else
                amount = 1f - (elapsed - down - hold) / up;

            ApplyPress(Mathf.Clamp01(amount));

            yield return null;
        }

        transform.localPosition = restLocalPosition;
        transform.localScale = restLocalScale;

        pressRoutine = null;
    }

    private void ApplyPress(float amount)
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);

        // Move down in whole pixels.
        float offset =
            Mathf.Round(pressPixels * amount) / ppu;

        transform.localPosition =
            restLocalPosition +
            Vector3.down * offset;

        // Shorter and slightly wider.
        float height = Mathf.Lerp(
            1f,
            pressSquash,
            amount
        );

        float width = Mathf.Lerp(
            1f,
            1f + (1f - pressSquash) * 0.5f,
            amount
        );

        transform.localScale = new Vector3(
            restLocalScale.x * width,
            restLocalScale.y * height,
            restLocalScale.z
        );
    }

    // =====================================
    // RETURN HOME
    // =====================================

    public void ReturnHome()
    {
        if (isDragging)
            return;

        StopPressAnimation();

        transform.position = homePosition;
        hasBeenPlaced = false;
    }

    // Called automatically for every new passport
    public void RefillInk()
    {
        usedCount = 0;
    }

    // =====================================
    // POSITION HELPERS
    // =====================================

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

    // The WHOLE stamp stays on the desk,
    // so it can never get lost off-screen.
    private Vector3 KeepOnDesk(Vector3 next)
    {
        if (spriteRenderer == null)
            return next;

        Bounds stamp = spriteRenderer.bounds;

        Vector3 centerOffset =
            stamp.center - transform.position;

        float minX = float.NegativeInfinity;
        float maxX = float.PositiveInfinity;
        float minY = float.NegativeInfinity;
        float maxY = float.PositiveInfinity;

        // Camera edges
        if (keepInsideCamera && mainCamera.orthographic)
        {
            Vector3 cam = mainCamera.transform.position;

            float height = mainCamera.orthographicSize;
            float width = height * mainCamera.aspect;

            minX = cam.x - width;
            maxX = cam.x + width;
            minY = cam.y - height;
            maxY = cam.y + height;
        }

        // Desk edges
        if (dragBounds != null &&
            dragBounds.isActiveAndEnabled)
        {
            Bounds desk = dragBounds.bounds;

            minX = Mathf.Max(minX, desk.min.x);
            maxX = Mathf.Min(maxX, desk.max.x);
            minY = Mathf.Max(minY, desk.min.y);
            maxY = Mathf.Min(maxY, desk.max.y);
        }

        // Guidebook top limit
        if (topLimit != null)
            maxY = Mathf.Min(maxY, topLimit.position.y);

        // Leave room for the full size of the stamp.
        minX += stamp.extents.x;
        maxX -= stamp.extents.x;
        minY += stamp.extents.y;
        maxY -= stamp.extents.y;

        Vector3 center = next + centerOffset;

        if (minX <= maxX)
            center.x = Mathf.Clamp(center.x, minX, maxX);

        if (minY <= maxY)
            center.y = Mathf.Clamp(center.y, minY, maxY);

        next.x = center.x - centerOffset.x;
        next.y = center.y - centerOffset.y;

        return next;
    }

    // Stops pixel snapping from pushing it 1 pixel too high.
    private Vector3 StayUnderTopLimit(Vector3 next)
    {
        if (topLimit == null || spriteRenderer == null)
            return next;

        float topOffset =
            spriteRenderer.bounds.max.y -
            transform.position.y;

        if (next.y + topOffset >
            topLimit.position.y + 0.001f)
        {
            next.y -= 1f / Mathf.Max(1, pixelsPerUnit);
        }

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
        StopPressAnimation();
        isDragging = false;
    }
}