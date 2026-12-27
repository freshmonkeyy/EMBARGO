using UnityEngine;
using UnityEngine.EventSystems;

public class GuardHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    [Header("Hover UI")]
    public Canvas pointerCanvas;
    public RectTransform commandIndicator;

    [Header("Position")]
    public Vector2 pointerOffset = new Vector2(20f, 20f);

    [Header("Current Encounter")]
    public EncounterDecisionController decisionController;

    [Header("Click Sound")]
    [Tooltip("Created automatically if empty.")]
    public AudioSource audioSource;
    public AudioClip clickSound;

    [Range(0f, 1f)]
    public float clickVolume = 1f;

    [Tooltip("Seconds to wait after clicking the guard.")]
    [Min(0f)]
    public float clickDelay = 0.4f;

    private bool hoverUnlocked = false;
    private bool isHovering = false;
    private EncounterOutcome lastEncounter;

    private Collider2D guardCollider;

    // =====================================
    // PREPARE AUDIO
    // =====================================

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    private void Start()
    {
        guardCollider = GetComponent<Collider2D>();

        if (decisionController != null)
            lastEncounter = decisionController.currentEncounter;

        HideIndicator();
    }

    // =====================================
    // UNLOCK AFTER INTERROGATION
    // =====================================

    public void UnlockHover()
    {
        hoverUnlocked = true;

        if (decisionController != null)
        {
            lastEncounter =
                decisionController.currentEncounter;
        }

        // Detect if cursor is already over Guard.
        if (IsPointerOverGuard())
            isHovering = true;

        RefreshIndicator();

        Debug.Log("GUARD HOVER: UNLOCKED", this);
    }

    // =====================================
    // LOCK HOVER
    // =====================================

    public void LockHover()
    {
        hoverUnlocked = false;
        HideIndicator();

        Debug.Log("GUARD HOVER: LOCKED", this);
    }

    // =====================================
    // POINTER ENTER
    // =====================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;

        RefreshIndicator();
    }

    // =====================================
    // POINTER EXIT
    // =====================================

    public void OnPointerExit(PointerEventData eventData)
    {
        HideIndicator();
    }

    // =====================================
    // CLICK GUARD
    // =====================================

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (!hoverUnlocked)
            return;

        // Play the sound after the delay.
        PlayClickSound();

        // After clicking Guard once,
        // hide indicator and lock future hover.
        LockHover();

        Debug.Log(
            "GUARD HOVER: Locked after clicking Guard.",
            this
        );
    }

    private void PlayClickSound()
    {
        if (audioSource == null || clickSound == null)
            return;

        audioSource.Stop();

        audioSource.clip = clickSound;
        audioSource.volume = clickVolume;
        audioSource.PlayDelayed(clickDelay);
    }

    // =====================================
    // UPDATE INDICATOR
    // =====================================

    private void LateUpdate()
    {
        // Reset when traveler changes.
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

        if (canvasRect == null)
            return;

        Camera uiCamera =
            pointerCanvas.renderMode ==
            RenderMode.ScreenSpaceOverlay
                ? null
                : pointerCanvas.worldCamera;

        if (RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                canvasRect,
                Input.mousePosition,
                uiCamera,
                out Vector2 localPoint))
        {
            commandIndicator.localPosition =
                localPoint + pointerOffset;
        }
    }

    // =====================================
    // REFRESH INDICATOR
    // =====================================

    private void RefreshIndicator()
    {
        if (commandIndicator == null)
            return;

        commandIndicator.gameObject.SetActive(
            hoverUnlocked && isHovering
        );
    }

    // =====================================
    // CHECK CURSOR ON GUARD
    // =====================================

    private bool IsPointerOverGuard()
    {
        if (guardCollider == null)
            guardCollider = GetComponent<Collider2D>();

        Camera cam = Camera.main;

        if (guardCollider == null || cam == null)
            return false;

        Vector3 worldPos =
            cam.ScreenToWorldPoint(Input.mousePosition);

        return guardCollider.OverlapPoint(
            new Vector2(worldPos.x, worldPos.y)
        );
    }

    // =====================================
    // HIDE INDICATOR
    // =====================================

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