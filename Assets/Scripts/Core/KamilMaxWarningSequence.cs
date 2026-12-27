using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class KamilMaxWarningSequence : MonoBehaviour
{
    [Header("Kamil Arrival")]
    public Transform kamilCharacter;
    public Transform kamilStartPoint;

    [Min(0.01f)]
    public float arrivalDuration = 2f;

    public int pixelsPerUnit = 16;

    [Header("Arrival Appearance")]
    public bool revealFromDark = true;

    [Range(0f, 1f)]
    public float initialBrightness = 0.25f;

    [Header("Wait For The Traveler To Leave")]
    [Tooltip("Found automatically if empty.")]
    public EncounterManager encounterManager;

    [Tooltip("Short pause after the traveler has left.")]
    [Min(0f)]
    public float delayAfterTravelerLeaves = 0.5f;

    [Header("Dialogue System")]
    public DialogueManager dialogueManager;

    [Header("1 - Bird's Eye Speaks First")]
    public DialogueLine[] birdsEyeDialogue;

    [Header("2 - Kamil Speaks After Arrival")]
    public DialogueLine[] kamilDialogue;

    [Header("Navigation Scripts To Lock")]
    public Behaviour[] navigationScripts;

    [Header("Left / Right Navigation Colliders")]
    public BoxCollider2D[] navigationButtonColliders;

    [Header("Black Screen")]
    public CanvasGroup blackOverlay;

    [Min(0f)]
    public float fadeToBlackDuration = 0.7f;

    [Min(0f)]
    public float minimumBlackHold = 0.4f;

    [Header("Handcuffs Sound")]
    public AudioSource audioSource;
    public AudioClip handcuffsSound;

    [Range(0f, 1f)]
    public float handcuffsVolume = 1f;

    [Header("Future GAME OVER Scene")]
    public UnityEvent onSequenceFinished =
        new UnityEvent();

    [Header("Runtime")]
    [SerializeField] private bool waitingForTraveler;
    [SerializeField] private bool sequenceStarted;
    [SerializeField] private bool sequenceFinished;

    public bool IsRunning =>
        sequenceStarted && !sequenceFinished;

    public bool HasFinished => sequenceFinished;

    private bool[] originalNavigationStates;
    private bool[] originalColliderStates;

    private SpriteRenderer[] kamilRenderers;
    private Color[] originalColors;

    // NEW - Nobody else may enter.
    private bool blockTravelers;
    private bool lastTravelerLeft;
    private int lastTravelerIndex = -1;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (encounterManager == null)
        {
            encounterManager =
                FindFirstObjectByType<EncounterManager>();
        }

        if (kamilCharacter != null)
            kamilCharacter.gameObject.SetActive(false);

        ResetBlackOverlay();
    }

    // =====================================
    // START ON MAXIMUM WARNING
    // =====================================

    public void BeginSequence()
    {
        if (waitingForTraveler ||
            sequenceStarted ||
            sequenceFinished)
        {
            return;
        }

        if (kamilCharacter == null ||
            kamilStartPoint == null ||
            dialogueManager == null ||
            blackOverlay == null)
        {
            Debug.LogError(
                "KAMIL: Missing Character, Start Point, " +
                "Dialogue Manager, or Black Overlay!",
                this
            );

            return;
        }

        // NEW: From now on, only the current
        // traveler may stay until they leave.
        lastTravelerIndex = encounterManager != null
            ? encounterManager.CurrentIndex
            : -1;

        lastTravelerLeft = false;
        blockTravelers = true;

        StartCoroutine(BeginAfterTravelerLeaves());
    }

    // =====================================
    // WAIT UNTIL THE TRAVELER HAS LEFT
    // =====================================

    private IEnumerator BeginAfterTravelerLeaves()
    {
        waitingForTraveler = true;

        TravelerEntry traveler = GetLastTraveler();

        Debug.Log(
            "KAMIL: Maximum warnings reached. " +
            "Waiting for the traveler to leave.",
            this
        );

        // Let the current ending finish its last frame.
        yield return null;

        while (!TravelerHasLeft(traveler) ||
               dialogueManager.IsPlaying ||
               !IsAtBooth())
        {
            yield return null;
        }

        // NEW: Hide the last traveler too.
        lastTravelerLeft = true;

        if (delayAfterTravelerLeaves > 0f)
        {
            yield return new WaitForSeconds(
                delayAfterTravelerLeaves
            );
        }

        waitingForTraveler = false;
        sequenceStarted = true;

        // Lock left/right immediately.
        LockNavigation();

        Debug.Log(
            "KAMIL: Traveler has left. " +
            "Investigation sequence started.",
            this
        );

        yield return StartCoroutine(KamilSequence());
    }

    private TravelerEntry GetLastTraveler()
    {
        if (encounterManager == null ||
            encounterManager.travelers == null ||
            lastTravelerIndex < 0 ||
            lastTravelerIndex >=
                encounterManager.travelers.Length)
        {
            return null;
        }

        return encounterManager.travelers[lastTravelerIndex];
    }

    private bool TravelerHasLeft(TravelerEntry traveler)
    {
        if (traveler == null ||
            traveler.boothCharacter == null)
        {
            return true;
        }

        EncounterEndingSequence ending =
            traveler.endingSequence;

        // Still talking or walking away.
        if (ending != null && ending.IsRunning)
            return false;

        // Normal ending is completely done.
        if (ending != null && ending.HasFinished)
            return true;

        // Special departures hide the character.
        return !traveler.boothCharacter.activeInHierarchy;
    }

    private bool IsAtBooth()
    {
        if (encounterManager == null ||
            encounterManager.viewSwitcher == null)
        {
            return true;
        }

        ViewSwitcher view = encounterManager.viewSwitcher;

        return !view.IsCargo && !view.IsMoving;
    }

    // =====================================
    // NEW - KEEP EVERYONE ELSE OUT
    // =====================================

    private void KeepTravelersOut()
    {
        if (encounterManager == null ||
            encounterManager.travelers == null)
        {
            return;
        }

        for (int i = 0;
             i < encounterManager.travelers.Length;
             i++)
        {
            // Let the last traveler finish first.
            if (i == lastTravelerIndex && !lastTravelerLeft)
                continue;

            HideTraveler(encounterManager.travelers[i]);
        }
    }

    private void HideTraveler(TravelerEntry traveler)
    {
        if (traveler == null)
            return;

        Hide(traveler.boothCharacter);
        Hide(traveler.documentSet);
        Hide(traveler.cargoVehicle);
        Hide(traveler.cargoSet);

        if (traveler.encounterArrival != null)
            Hide(traveler.encounterArrival.gameObject);

        if (traveler.daveyArrival != null)
            Hide(traveler.daveyArrival.gameObject);
    }

    private void Hide(GameObject obj)
    {
        if (obj != null && obj.activeSelf)
            obj.SetActive(false);
    }

    // =====================================
    // MAIN SEQUENCE
    // =====================================

    private IEnumerator KamilSequence()
    {
        // 1. BIRD'S EYE speaks first.
        if (birdsEyeDialogue != null &&
            birdsEyeDialogue.Length > 0)
        {
            DialogueVoiceSFX.Instance?.BeginBirdsEye();

            yield return StartCoroutine(
                dialogueManager.PlayDialogue(birdsEyeDialogue)
            );

            DialogueVoiceSFX.Instance?.EndBirdsEye();
        }

        // 2. Kamil arrives ONCE.
        yield return StartCoroutine(KamilArrival());

        // 3. Kamil announces investigation.
        if (kamilDialogue != null &&
            kamilDialogue.Length > 0)
        {
            yield return StartCoroutine(
                dialogueManager.PlayDialogue(
                    kamilDialogue
                )
            );
        }

        // 4. Handcuffs sound.
        if (audioSource != null &&
            handcuffsSound != null)
        {
            audioSource.PlayOneShot(
                handcuffsSound,
                handcuffsVolume
            );
        }

        // 5. Fade to black.
        yield return StartCoroutine(FadeToBlack());

        float remainingSoundTime =
            handcuffsSound != null
                ? Mathf.Max(
                    0f,
                    handcuffsSound.length -
                    fadeToBlackDuration
                )
                : 0f;

        float holdTime = Mathf.Max(
            minimumBlackHold,
            remainingSoundTime
        );

        if (holdTime > 0f)
            yield return new WaitForSeconds(holdTime);

        // 6. Remain black.
        sequenceFinished = true;

        Debug.Log(
            "KAMIL: Sequence finished. " +
            "Ready for GAME OVER scene.",
            this
        );

        onSequenceFinished?.Invoke();
    }

    // =====================================
    // KAMIL ARRIVAL - LIKE DAVEY
    // =====================================

    private IEnumerator KamilArrival()
    {
        Vector3 destination = kamilCharacter.position;

        Vector3 origin = kamilStartPoint.position;
        origin.z = destination.z;

        kamilRenderers =
            kamilCharacter.GetComponentsInChildren
                <SpriteRenderer>(true);

        originalColors =
            new Color[kamilRenderers.Length];

        for (int i = 0; i < kamilRenderers.Length; i++)
        {
            originalColors[i] =
                kamilRenderers[i].color;
        }

        kamilCharacter.position = SnapToPixel(origin);
        kamilCharacter.gameObject.SetActive(true);

        SetKamilBrightness(0f);

        float elapsed = 0f;
        float duration = Mathf.Max(
            0.01f,
            arrivalDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            float eased = Mathf.SmoothStep(
                0f, 1f, t
            );

            kamilCharacter.position = SnapToPixel(
                Vector3.Lerp(
                    origin,
                    destination,
                    eased
                )
            );

            SetKamilBrightness(t);

            yield return null;
        }

        kamilCharacter.position = destination;
        SetKamilBrightness(1f);

        Debug.Log(
            "KAMIL: Arrival completed.",
            this
        );
    }

    // =====================================
    // ARRIVAL BRIGHTNESS
    // =====================================

    private void SetKamilBrightness(float progress)
    {
        if (!revealFromDark ||
            kamilRenderers == null ||
            originalColors == null)
            return;

        float brightness = Mathf.Lerp(
            initialBrightness,
            1f,
            progress
        );

        for (int i = 0; i < kamilRenderers.Length; i++)
        {
            if (kamilRenderers[i] == null)
                continue;

            Color original = originalColors[i];

            kamilRenderers[i].color = new Color(
                original.r * brightness,
                original.g * brightness,
                original.b * brightness,
                original.a
            );
        }
    }

    // =====================================
    // LOCK NAVIGATION
    // =====================================

    private void LockNavigation()
    {
        int scriptCount = navigationScripts != null
            ? navigationScripts.Length
            : 0;

        originalNavigationStates =
            new bool[scriptCount];

        for (int i = 0; i < scriptCount; i++)
        {
            Behaviour script = navigationScripts[i];

            if (script == null ||
                script == this ||
                script == dialogueManager)
                continue;

            originalNavigationStates[i] =
                script.enabled;

            script.enabled = false;
        }

        // Lock actual BoxCollider2D
        // used by Left and Right navigation.
        int colliderCount =
            navigationButtonColliders != null
                ? navigationButtonColliders.Length
                : 0;

        originalColliderStates =
            new bool[colliderCount];

        for (int i = 0; i < colliderCount; i++)
        {
            BoxCollider2D collider =
                navigationButtonColliders[i];

            if (collider == null)
                continue;

            originalColliderStates[i] =
                collider.enabled;

            collider.enabled = false;
        }

        Debug.Log(
            "KAMIL: Left/Right navigation LOCKED.",
            this
        );
    }

    // =====================================
    // LATE UPDATE
    // =====================================

    private void LateUpdate()
    {
        // NEW: Nobody else gets in.
        if (blockTravelers)
            KeepTravelersOut();

        if (!sequenceStarted)
            return;

        if (navigationScripts != null)
        {
            foreach (Behaviour script in navigationScripts)
            {
                if (script != null &&
                    script != this &&
                    script != dialogueManager)
                {
                    script.enabled = false;
                }
            }
        }

        // Keep Left/Right colliders disabled.
        if (navigationButtonColliders != null)
        {
            foreach (BoxCollider2D collider
                in navigationButtonColliders)
            {
                if (collider != null)
                    collider.enabled = false;
            }
        }
    }

    // =====================================
    // FADE TO BLACK
    // =====================================

    private IEnumerator FadeToBlack()
    {
        blackOverlay.gameObject.SetActive(true);

        blackOverlay.blocksRaycasts = true;
        blackOverlay.interactable = false;

        float startAlpha = blackOverlay.alpha;
        float elapsed = 0f;

        float duration = Mathf.Max(
            0.01f,
            fadeToBlackDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            blackOverlay.alpha = Mathf.Lerp(
                startAlpha,
                1f,
                t
            );

            yield return null;
        }

        blackOverlay.alpha = 1f;
    }

    // =====================================
    // RESET FOR TESTING
    // =====================================

    public void ResetSequence()
    {
        StopAllCoroutines();

        waitingForTraveler = false;
        sequenceStarted = false;
        sequenceFinished = false;

        blockTravelers = false;
        lastTravelerLeft = false;
        lastTravelerIndex = -1;

        if (navigationScripts != null &&
            originalNavigationStates != null)
        {
            int count = Mathf.Min(
                navigationScripts.Length,
                originalNavigationStates.Length
            );

            for (int i = 0; i < count; i++)
            {
                Behaviour script = navigationScripts[i];

                if (script != null)
                    script.enabled =
                        originalNavigationStates[i];
            }
        }

        if (navigationButtonColliders != null &&
            originalColliderStates != null)
        {
            int count = Mathf.Min(
                navigationButtonColliders.Length,
                originalColliderStates.Length
            );

            for (int i = 0; i < count; i++)
            {
                BoxCollider2D collider =
                    navigationButtonColliders[i];

                if (collider != null)
                    collider.enabled =
                        originalColliderStates[i];
            }
        }

        if (kamilCharacter != null)
            kamilCharacter.gameObject.SetActive(false);

        ResetBlackOverlay();
    }

    // =====================================
    // RESET BLACK OVERLAY
    // =====================================

    private void ResetBlackOverlay()
    {
        if (blackOverlay == null)
            return;

        blackOverlay.alpha = 0f;
        blackOverlay.blocksRaycasts = false;
        blackOverlay.interactable = false;
    }

    // =====================================
    // PIXEL PERFECT
    // =====================================

    private Vector3 SnapToPixel(Vector3 position)
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);

        position.x =
            Mathf.Round(position.x * ppu) / ppu;

        position.y =
            Mathf.Round(position.y * ppu) / ppu;

        return position;
    }
}