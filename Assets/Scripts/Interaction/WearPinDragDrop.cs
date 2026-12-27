using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Add to DaveyPin alongside its EXISTING DraggableItem.
// DraggableItem still owns movement.
// This script handles the wear UI, drop detection, and animations.

[RequireComponent(typeof(DraggableItem))]
public class WearPinDragDrop : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IBeginDragHandler,
    IEndDragHandler
{
    [Header("Existing Wear Pin UI")]
    public Canvas wearPinCanvas;
    public RectTransform fabricDropArea;

    [Header("Position: Bottom-Left of Inspection Table")]
    public Transform boothTableLowerLeft;
    public Transform cargoTableLowerLeft;
    public Camera worldCamera;

    public Vector2 tableOffset = new Vector2(8f, 50f);
    public Vector2 fallbackScreenOffset = new Vector2(20f, 100f);
    public float screenMargin = 12f;

    [Header("Animation")]
    [Min(0.01f)]
    public float fabricSlideDuration = 0.22f;

    [Min(0.01f)]
    public float pinInsertDuration = 0.38f;

    [Header("Existing Systems")]
    public ViewSwitcher viewSwitcher;
    public bool lockDuringInspection = true;

    [Header("Top View - Found Automatically If Empty")]
    [Tooltip("The small pin shown in the top view.")]
    public SpriteRenderer smallPinRenderer;

    [Tooltip("The mask that covers the top view.")]
    public SpriteMask topMask;

    [Header("When Pin Is Worn")]
    public UnityEvent onPinWorn = new UnityEvent();

    [Header("Runtime (Read Only)")]
    [SerializeField]
    private bool isWearingPin;

    public bool IsWearingPin => isWearingPin;
    public static bool WearingPin { get; private set; }

    private DraggableItem draggableItem;
    private SpriteRenderer pinRenderer;

    private CanvasGroup fabricCanvasGroup;
    private Coroutine fabricAnimation;

    private bool dragStarted;
    private bool isInserting;

    // UI copy of the pin. Only used while the pin
    // is over the Fabric, so it can be drawn on top.
    private GameObject dragGhost;
    private RectTransform dragGhostRect;
    private Image dragGhostImage;

    private readonly Vector3[] fabricCorners = new Vector3[4];

    // =====================================
    // RESET SESSION
    // =====================================

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionState()
    {
        WearingPin = false;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Takes the pin off every time the game scene starts again,
    // like after RETRY or from the main menu.
    // Works even if the pin object is still hidden.
    private static void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        WearPinDragDrop pin =
            FindFirstObjectByType<WearPinDragDrop>(
                FindObjectsInactive.Include
            );

        if (pin != null)
            WearingPin = false;
    }

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        draggableItem = GetComponent<DraggableItem>();

        pinRenderer = GetComponent<SpriteRenderer>();

        if (pinRenderer == null)
        {
            pinRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        FindTopViewParts();

        if (fabricDropArea != null)
        {
            fabricCanvasGroup =
                fabricDropArea.GetComponent<CanvasGroup>();

            if (fabricCanvasGroup == null)
            {
                fabricCanvasGroup =
                    fabricDropArea.gameObject
                    .AddComponent<CanvasGroup>();
            }

            // Fabric must not block the pin's drag.
            fabricCanvasGroup.blocksRaycasts = false;
            fabricCanvasGroup.interactable = false;
        }

        HideFabricImmediately();
    }

    private void FindTopViewParts()
    {
        // The small pin is the child that only
        // shows up inside the top view mask.
        if (smallPinRenderer == null)
        {
            foreach (SpriteRenderer child in
                     GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (child != pinRenderer &&
                    child.maskInteraction ==
                    SpriteMaskInteraction.VisibleInsideMask)
                {
                    smallPinRenderer = child;
                    break;
                }
            }
        }

        if (topMask == null)
        {
            foreach (SpriteMask mask in
                     FindObjectsByType<SpriteMask>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (topMask == null || mask.name == "TopMask")
                    topMask = mask;
            }
        }
    }

    private void OnEnable()
    {
        dragStarted = false;
        isInserting = false;

        HideFabricImmediately();
    }

    // =====================================
    // UPDATE
    // =====================================

    private void LateUpdate()
    {
        // Keep Fabric positioned at the inspection table.
        if (fabricDropArea != null &&
            fabricDropArea.gameObject.activeSelf)
        {
            UpdateFabricPosition();
        }

        if (dragStarted)
        {
            // The real pin is what you see and drag.
            KeepPinInside();

            // The UI copy only appears over the Fabric.
            if (IsPinOverFabric())
                ShowGhost();
            else
                HideGhost();
        }
    }

    // =====================================
    // KEEP PIN INSIDE
    // The WHOLE visible pin stays inside the border,
    // big on the table or small in the top view.
    // =====================================

    private bool IsInTopView()
    {
        return smallPinRenderer != null &&
               topMask != null &&
               pinRenderer != null &&
               pinRenderer.bounds.center.y >
               topMask.bounds.min.y;
    }

    private void KeepPinInside()
    {
        if (draggableItem == null ||
            draggableItem.dragBounds == null ||
            pinRenderer == null)
        {
            return;
        }

        Bounds area = draggableItem.dragBounds.bounds;

        Bounds pin = IsInTopView()
            ? smallPinRenderer.bounds
            : pinRenderer.bounds;

        float ppu = Mathf.Max(1, draggableItem.pixelsPerUnit);

        Vector3 position = transform.position;

        position.x += PushInside(
            pin.min.x, pin.max.x,
            area.min.x, area.max.x, ppu);

        position.y += PushInside(
            pin.min.y, pin.max.y,
            area.min.y, area.max.y, ppu);

        transform.position = position;
    }

    // Moves in whole pixels, so the pin stays sharp.
    private float PushInside(
        float pinMin, float pinMax,
        float areaMin, float areaMax,
        float ppu)
    {
        const float tiny = 0.001f;

        if (pinMin < areaMin - tiny)
        {
            return Mathf.Ceil(
                (areaMin - pinMin) * ppu - tiny) / ppu;
        }

        if (pinMax > areaMax + tiny)
        {
            return -Mathf.Ceil(
                (pinMax - areaMax) * ppu - tiny) / ppu;
        }

        return 0f;
    }

    private bool IsPinOverFabric()
    {
        if (fabricDropArea == null ||
            !fabricDropArea.gameObject.activeSelf ||
            !GetPinOnCanvas(out Rect pin))
        {
            return false;
        }

        Camera uiCamera = GetUICamera();

        fabricDropArea.GetWorldCorners(fabricCorners);

        Vector2 a = ScreenToCanvas(
            RectTransformUtility.WorldToScreenPoint(
                uiCamera, fabricCorners[0]));

        Vector2 b = ScreenToCanvas(
            RectTransformUtility.WorldToScreenPoint(
                uiCamera, fabricCorners[2]));

        return pin.Overlaps(
            Rect.MinMaxRect(a.x, a.y, b.x, b.y));
    }

    // Exact place and size of the visible pin on the Canvas.
    private bool GetPinOnCanvas(out Rect rect)
    {
        rect = new Rect();

        Camera cam =
            worldCamera != null
                ? worldCamera
                : Camera.main;

        if (cam == null || pinRenderer == null)
            return false;

        Bounds bounds = IsInTopView()
            ? smallPinRenderer.bounds
            : pinRenderer.bounds;

        Vector2 min = ScreenToCanvas(
            cam.WorldToScreenPoint(bounds.min));

        Vector2 max = ScreenToCanvas(
            cam.WorldToScreenPoint(bounds.max));

        rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    private Camera GetUICamera()
    {
        return wearPinCanvas == null ||
               wearPinCanvas.renderMode ==
               RenderMode.ScreenSpaceOverlay
            ? null
            : wearPinCanvas.worldCamera;
    }

    // =====================================
    // CAN USE
    // =====================================

    private bool CanUse()
    {
        if (isWearingPin ||
            WearingPin ||
            isInserting ||
            draggableItem == null ||
            !draggableItem.isActiveAndEnabled ||
            wearPinCanvas == null ||
            fabricDropArea == null)
        {
            return false;
        }

        if (viewSwitcher != null &&
            viewSwitcher.IsMoving)
        {
            return false;
        }

        if (lockDuringInspection &&
            InspectController.Instance != null &&
            InspectController.Instance.IsActive)
        {
            return false;
        }

        // Works in both Booth and Cargo.
        return true;
    }

    // =====================================
    // POINTER DOWN
    // =====================================

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (!CanUse())
            return;

        // Fabric slides in when the player holds the pin.
        AnimateFabric(true);
    }

    // =====================================
    // BEGIN DRAG
    // =====================================

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (!CanUse())
            return;

        dragStarted = true;

        AnimateFabric(true);
    }

    // =====================================
    // POINTER UP
    // =====================================

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        // Preserve Fabric until OnEndDrag.
        if (!dragStarted && !isInserting)
        {
            AnimateFabric(false);
        }
    }

    // =====================================
    // END DRAG
    // =====================================

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragStarted || !CanUse())
        {
            dragStarted = false;

            if (!isInserting)
            {
                RestoreWorldPin();
                AnimateFabric(false);
            }

            return;
        }

        dragStarted = false;

        KeepPinInside();

        // Detect the mouse over Fabric in screen space.
        bool droppedInside =
            RectTransformUtility.RectangleContainsScreenPoint(
                fabricDropArea,
                eventData.position,
                GetUICamera()
            );

        // =================================
        // DROP OUTSIDE FABRIC
        // =================================

        if (!droppedInside)
        {
            RestoreWorldPin();
            AnimateFabric(false);
            return;
        }

        // =================================
        // DROP INSIDE FABRIC
        // =================================

        ShowGhost();

        isWearingPin = true;
        WearingPin = true;
        isInserting = true;

        StartCoroutine(InsertPinAnimation());
    }

    // =====================================
    // PIN INSERT ANIMATION
    // =====================================

    private IEnumerator InsertPinAnimation()
    {
        // Let the existing DraggableItem finish its drag.
        yield return null;

        StopFabricAnimation();
        UpdateFabricPosition();

        fabricDropArea.gameObject.SetActive(true);
        fabricDropArea.localScale = Vector3.one;

        if (fabricCanvasGroup != null)
        {
            fabricCanvasGroup.alpha = 1f;
        }

        // Ensure the UI pin is visible.
        if (dragGhostRect == null)
        {
            ShowGhost();
        }

        RectTransform ghostRect = dragGhostRect;
        Image ghostImage = dragGhostImage;

        // Hide original world pin.
        SetWorldPinVisible(false);

        foreach (Collider2D col in
                 GetComponentsInChildren<Collider2D>(true))
        {
            col.enabled = false;
        }

        draggableItem.enabled = false;

        if (ghostRect != null)
        {
            Vector2 start =
                ghostRect.anchoredPosition;

            // Target: center of Fabric.
            Vector2 targetScreen =
                RectTransformUtility.WorldToScreenPoint(
                    GetUICamera(),
                    fabricDropArea.TransformPoint(
                        fabricDropArea.rect.center
                    )
                );

            Vector2 end =
                ScreenToCanvas(targetScreen);

            float elapsed = 0f;

            while (elapsed < pinInsertDuration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    elapsed / pinInsertDuration
                );

                float eased = Mathf.SmoothStep(
                    0f, 1f, t
                );

                // Move pin into Fabric.
                ghostRect.anchoredPosition =
                    Vector2.Lerp(start, end, eased);

                // Shrink pin gradually.
                ghostRect.localScale =
                    Vector3.one *
                    Mathf.Lerp(1f, 0.05f, eased);

                // Fade the pin out.
                if (ghostImage != null)
                {
                    Color color = ghostImage.color;

                    color.a = Mathf.Lerp(
                        pinRenderer.color.a,
                        0f,
                        eased
                    );

                    ghostImage.color = color;
                }

                yield return null;
            }

            Destroy(dragGhost);

            dragGhost = null;
            dragGhostRect = null;
            dragGhostImage = null;
        }

        // Close Fabric after insertion.
        yield return StartCoroutine(
            FabricTween(false)
        );

        HideFabricImmediately();

        Debug.Log(
            "Wear Pin: player equipped Davey's pin.",
            this
        );

        onPinWorn?.Invoke();

        // Remove the real pin after successful wear.
        gameObject.SetActive(false);
    }

    // =====================================
    // UI PIN ABOVE FABRIC
    // Always the same size and place as the real pin,
    // so you can't see the switch.
    // =====================================

    private void ShowGhost()
    {
        if (wearPinCanvas == null ||
            pinRenderer == null ||
            pinRenderer.sprite == null ||
            !GetPinOnCanvas(out Rect rect))
        {
            return;
        }

        if (dragGhost == null)
        {
            // Create an Image in the SAME Canvas as Fabric.
            dragGhost = new GameObject(
                "DaveyPinUI",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

            dragGhost.transform.SetParent(
                wearPinCanvas.transform,
                false
            );

            dragGhostRect =
                dragGhost.GetComponent<RectTransform>();

            dragGhostRect.anchorMin = Vector2.zero;
            dragGhostRect.anchorMax = Vector2.zero;
            dragGhostRect.pivot =
                new Vector2(0.5f, 0.5f);

            dragGhostImage =
                dragGhost.GetComponent<Image>();

            // Do not block pointer events.
            dragGhostImage.raycastTarget = false;
        }

        SpriteRenderer visible = IsInTopView()
            ? smallPinRenderer
            : pinRenderer;

        dragGhostImage.sprite = visible.sprite;
        dragGhostImage.color = visible.color;

        dragGhostRect.anchoredPosition = rect.center;
        dragGhostRect.sizeDelta = rect.size;

        // Last sibling renders above Fabric.
        dragGhost.transform.SetAsLastSibling();
        dragGhost.SetActive(true);

        SetWorldPinVisible(false);
    }

    private void HideGhost()
    {
        if (dragGhost != null)
            dragGhost.SetActive(false);

        SetWorldPinVisible(true);
    }

    private void SetWorldPinVisible(bool visible)
    {
        if (pinRenderer != null)
            pinRenderer.enabled = visible;

        if (smallPinRenderer != null)
            smallPinRenderer.enabled = visible;
    }

    // =====================================
    // RESTORE WORLD PIN
    // =====================================

    private void RestoreWorldPin()
    {
        if (!isWearingPin)
            SetWorldPinVisible(true);

        if (dragGhost != null)
        {
            Destroy(dragGhost);
        }

        dragGhost = null;
        dragGhostRect = null;
        dragGhostImage = null;
    }

    // =====================================
    // FABRIC ANIMATION CONTROLLER
    // =====================================

    private void AnimateFabric(bool show)
    {
        if (fabricDropArea == null || isInserting)
            return;

        StopFabricAnimation();

        fabricAnimation = StartCoroutine(
            FabricTween(show)
        );
    }

    // =====================================
    // FABRIC SLIDE LEFT TO RIGHT
    // =====================================

    private IEnumerator FabricTween(bool show)
    {
        if (fabricDropArea == null)
            yield break;

        if (show)
        {
            UpdateFabricPosition();

            fabricDropArea.gameObject.SetActive(true);
        }

        float startScale =
            fabricDropArea.localScale.x;

        float startAlpha =
            fabricCanvasGroup != null
                ? fabricCanvasGroup.alpha
                : 1f;

        float targetScale =
            show ? 1f : 0.01f;

        float targetAlpha =
            show ? 1f : 0f;

        float elapsed = 0f;
        float duration = Mathf.Max(
            0.01f,
            fabricSlideDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            // Expand horizontally from left to right.
            fabricDropArea.localScale = new Vector3(
                Mathf.Lerp(startScale, targetScale, t),
                1f,
                1f
            );

            if (fabricCanvasGroup != null)
            {
                fabricCanvasGroup.alpha =
                    Mathf.Lerp(
                        startAlpha,
                        targetAlpha,
                        t
                    );
            }

            yield return null;
        }

        fabricDropArea.localScale = new Vector3(
            targetScale,
            1f,
            1f
        );

        if (fabricCanvasGroup != null)
        {
            fabricCanvasGroup.alpha = targetAlpha;
        }

        if (!show)
        {
            fabricDropArea.gameObject.SetActive(false);
        }
    }

    // =====================================
    // STOP FABRIC ANIMATION
    // =====================================

    private void StopFabricAnimation()
    {
        if (fabricAnimation != null)
        {
            StopCoroutine(fabricAnimation);
            fabricAnimation = null;
        }
    }

    // =====================================
    // HIDE FABRIC IMMEDIATELY
    // =====================================

    private void HideFabricImmediately()
    {
        StopFabricAnimation();

        if (fabricDropArea == null)
            return;

        fabricDropArea.localScale =
            new Vector3(0.01f, 1f, 1f);

        if (fabricCanvasGroup != null)
        {
            fabricCanvasGroup.alpha = 0f;
        }

        fabricDropArea.gameObject.SetActive(false);
    }

    // =====================================
    // POSITION FABRIC ON TABLE
    // =====================================

    private void UpdateFabricPosition()
    {
        if (fabricDropArea == null ||
            wearPinCanvas == null)
        {
            return;
        }

        // Select marker based on current view.
        Transform marker = null;

        if (viewSwitcher != null &&
            viewSwitcher.IsCargo &&
            cargoTableLowerLeft != null)
        {
            marker = cargoTableLowerLeft;
        }
        else
        {
            marker = boothTableLowerLeft;
        }

        Vector2 point = fallbackScreenOffset;

        if (marker != null)
        {
            Camera cam =
                worldCamera != null
                    ? worldCamera
                    : Camera.main;

            if (cam != null)
            {
                point = ScreenToCanvas(
                    cam.WorldToScreenPoint(
                        marker.position
                    )
                ) + tableOffset;
            }
        }

        // Keep Fabric inside the Canvas.
        RectTransform canvasRect =
            wearPinCanvas.transform as RectTransform;

        if (canvasRect == null)
            return;

        float width = canvasRect.rect.width;
        float height = canvasRect.rect.height;

        float fabricWidth =
            fabricDropArea.rect.width;

        float fabricHeight =
            fabricDropArea.rect.height;

        point.x = Mathf.Clamp(
            point.x,
            screenMargin,
            Mathf.Max(
                screenMargin,
                width - fabricWidth - screenMargin
            )
        );

        point.y = Mathf.Clamp(
            point.y,
            screenMargin + fabricHeight * 0.5f,
            Mathf.Max(
                screenMargin + fabricHeight * 0.5f,
                height - screenMargin -
                fabricHeight * 0.5f
            )
        );

        fabricDropArea.anchoredPosition = point;
    }

    // =====================================
    // SCREEN TO CANVAS POSITION
    // =====================================

    private Vector2 ScreenToCanvas(
        Vector2 screenPoint)
    {
        RectTransform canvasRect =
            wearPinCanvas != null
                ? wearPinCanvas.transform
                    as RectTransform
                : null;

        if (canvasRect == null)
            return screenPoint;

        RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPoint,
                GetUICamera(),
                out Vector2 localPoint
            );

        // Canvas bottom-left coordinates.
        return localPoint - canvasRect.rect.min;
    }

    // =====================================
    // DISABLE
    // =====================================

    private void OnDisable()
    {
        dragStarted = false;
        isInserting = false;

        RestoreWorldPin();
        HideFabricImmediately();
    }
}