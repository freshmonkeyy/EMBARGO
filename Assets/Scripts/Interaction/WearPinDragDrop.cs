
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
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

    // Temporary UI pin displayed above the Fabric.
    private GameObject dragGhost;
    private RectTransform dragGhostRect;
    private Image dragGhostImage;
    private Vector2 dragGhostPointerOffset;

    // =====================================
    // RESET SESSION
    // =====================================

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionState()
    {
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

        // Follow the cursor with the UI copy of the pin.
        if (dragStarted && dragGhostRect != null)
        {
            dragGhostRect.anchoredPosition =
                ScreenToCanvas(Input.mousePosition)
                + dragGhostPointerOffset;
        }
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

        // Create a temporary UI image of the pin
        // above the Fabric.
        CreateDragGhost(eventData.position);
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

        Camera uiCamera =
            wearPinCanvas.renderMode ==
            RenderMode.ScreenSpaceOverlay
                ? null
                : wearPinCanvas.worldCamera;

        // Detect the mouse over Fabric in screen space.
        bool droppedInside =
            RectTransformUtility.RectangleContainsScreenPoint(
                fabricDropArea,
                eventData.position,
                uiCamera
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

        if (dragGhostRect != null)
        {
            dragGhostRect.anchoredPosition =
                ScreenToCanvas(eventData.position)
                + dragGhostPointerOffset;
        }

        isWearingPin = true;
        WearingPin = true;
        isInserting = true;

        StartCoroutine(
            InsertPinAnimation(eventData.position)
        );
    }

    // =====================================
    // PIN INSERT ANIMATION
    // =====================================

    private IEnumerator InsertPinAnimation(
        Vector2 pointerScreenPosition)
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
            CreateDragGhost(pointerScreenPosition);
        }

        RectTransform ghostRect = dragGhostRect;
        Image ghostImage = dragGhostImage;

        // Hide original world pin.
        if (pinRenderer != null)
        {
            pinRenderer.enabled = false;
        }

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

            Camera uiCamera =
                wearPinCanvas.renderMode ==
                RenderMode.ScreenSpaceOverlay
                    ? null
                    : wearPinCanvas.worldCamera;

            // Target: center of Fabric.
            Vector2 targetScreen =
                RectTransformUtility.WorldToScreenPoint(
                    uiCamera,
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
    // CREATE UI PIN ABOVE FABRIC
    // =====================================

    private void CreateDragGhost(
        Vector2 pointerScreenPosition)
    {
        if (dragGhost != null ||
            wearPinCanvas == null ||
            pinRenderer == null ||
            pinRenderer.sprite == null)
        {
            return;
        }

        Camera cam =
            worldCamera != null
                ? worldCamera
                : Camera.main;

        Vector2 startScreen =
            cam != null
                ? (Vector2)cam.WorldToScreenPoint(
                    pinRenderer.bounds.center
                )
                : pointerScreenPosition;

        // Calculate the pin size on the Canvas.
        Vector2 size = new Vector2(32f, 32f);

        if (cam != null)
        {
            Vector2 min = ScreenToCanvas(
                cam.WorldToScreenPoint(
                    pinRenderer.bounds.min
                )
            );

            Vector2 max = ScreenToCanvas(
                cam.WorldToScreenPoint(
                    pinRenderer.bounds.max
                )
            );

            size = new Vector2(
                Mathf.Abs(max.x - min.x),
                Mathf.Abs(max.y - min.y)
            );
        }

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

        // Last sibling renders above Fabric.
        dragGhost.transform.SetAsLastSibling();

        dragGhostRect =
            dragGhost.GetComponent<RectTransform>();

        dragGhostRect.anchorMin = Vector2.zero;
        dragGhostRect.anchorMax = Vector2.zero;
        dragGhostRect.pivot =
            new Vector2(0.5f, 0.5f);

        dragGhostRect.anchoredPosition =
            ScreenToCanvas(startScreen);

        dragGhostRect.sizeDelta = new Vector2(
            Mathf.Clamp(size.x, 12f, 128f),
            Mathf.Clamp(size.y, 12f, 128f)
        );

        dragGhostImage =
            dragGhost.GetComponent<Image>();

        dragGhostImage.sprite = pinRenderer.sprite;
        dragGhostImage.preserveAspect = true;

        // Do not block pointer events.
        dragGhostImage.raycastTarget = false;

        dragGhostImage.color = pinRenderer.color;

        dragGhostPointerOffset =
            dragGhostRect.anchoredPosition -
            ScreenToCanvas(pointerScreenPosition);

        // Hide world pin during drag.
        pinRenderer.enabled = false;
    }

    // =====================================
    // RESTORE WORLD PIN
    // =====================================

    private void RestoreWorldPin()
    {
        if (!isWearingPin && pinRenderer != null)
        {
            pinRenderer.enabled = true;
        }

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

        Camera uiCamera =
            wearPinCanvas.renderMode ==
            RenderMode.ScreenSpaceOverlay
                ? null
                : wearPinCanvas.worldCamera;

        RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPoint,
                uiCamera,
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
