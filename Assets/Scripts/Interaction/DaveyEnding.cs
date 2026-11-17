
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class DaveyEnding : MonoBehaviour
{
    [Header("Colonel Davey")]
    public Transform davey;
    public EncounterInteraction daveyInteraction;
    public DaveyArrival daveyArrival;

    [Header("Pin")]
    public DraggableItem daveyPin;

    [Header("Final Dialogue Detection")]
    public TMP_Text dialogueText;
    public GameObject dialoguePanel;
    public DialogueManager dialogueManager;

    [Tooltip("A unique phrase from Davey's final line.")]
    public string finalLineTrigger =
        "when the time comes";

    [Tooltip("Number of the conversation step containing the final line. Set 0 to use the last step.")]
    public int finalConversationStep = 0;

    [Min(0f)]
    public float finalLineHoldSeconds = 1.5f;

    public bool requirePinHandover = true;

    [Header("Land Rover")]
    public Transform landRover;

    [Header("Exit Points")]
    public Transform daveyExitPoint;
    public Transform landRoverExitPoint;

    [Header("Departure Settings")]
    public float departureDuration = 2f;
    public int pixelsPerUnit = 16;
    public bool hideAtEnd = true;

    [Header("Dark Tone")]
    public bool useDarkTone = true;

    [Range(0f, 1f)]
    public float endingBrightness = 0.25f;

    [Header("Next Traveler")]
    public bool automaticallyNextTraveler = false;
    public EncounterManager encounterManager;

    [Header("Completion Event")]
    public UnityEvent onDepartureFinished =
        new UnityEvent();

    public bool IsRunning { get; private set; }
    public bool HasFinished { get; private set; }

    private bool finalLineDetected;
    private bool departureStarted;

    private BoxCollider2D daveyCollider;
    private SpriteRenderer[] daveyRenderers;
    private Color[] originalColors;

    private void Start()
    {
        if (daveyInteraction != null)
        {
            daveyCollider =
                daveyInteraction.GetComponent<BoxCollider2D>();
        }
    }

    // =====================================
    // DETECT FINAL DIALOGUE ON SCREEN
    // =====================================

    private void Update()
    {
        if (finalLineDetected ||
            departureStarted ||
            HasFinished)
            return;

        if (davey == null ||
            daveyInteraction == null ||
            dialogueText == null)
            return;

        if (!davey.gameObject.activeInHierarchy)
            return;

        if (daveyArrival != null &&
            daveyArrival.IsRunning)
            return;

        EncounterInteractionStep[] steps =
            daveyInteraction.conversationSteps;

        if (steps == null || steps.Length == 0)
            return;

        int requiredStep = finalConversationStep > 0
            ? finalConversationStep
            : steps.Length;

        // Wait until the correct conversation
        // step has been started.
        if (daveyInteraction.ClickCount < requiredStep)
            return;

        if (requirePinHandover &&
            !daveyInteraction.ObjectGiven)
            return;

        if (string.IsNullOrWhiteSpace(finalLineTrigger))
            return;

        // Read the currently displayed dialogue.
        string currentText = dialogueText.GetParsedText();

        if (string.IsNullOrEmpty(currentText))
            return;

        if (currentText.IndexOf(
            finalLineTrigger,
            System.StringComparison.OrdinalIgnoreCase
        ) < 0)
            return;

        // Support TMP typewriter animations.
        dialogueText.ForceMeshUpdate();

        if (dialogueText.maxVisibleCharacters <
            dialogueText.textInfo.characterCount)
            return;

        // The last line is now fully visible.
        finalLineDetected = true;

        LockDaveyClicks();

        Debug.Log(
            "DaveyEnding: Final line detected. Departure scheduled.",
            this
        );

        StartCoroutine(LeaveAfterFinalLine());
    }

    // =====================================
    // LEAVE WITHOUT ANOTHER CLICK
    // =====================================

    private IEnumerator LeaveAfterFinalLine()
    {
        // Give the player time to read the last line.
        yield return new WaitForSeconds(
            Mathf.Max(0f, finalLineHoldSeconds)
        );

        BeginDeparture();
    }

    // =====================================
    // LOCK CHARACTER INTERACTION
    // =====================================

    private void LockDaveyClicks()
    {
        if (daveyCollider != null)
            daveyCollider.enabled = false;

        if (daveyInteraction != null &&
            daveyInteraction.questionMark != null)
        {
            daveyInteraction.questionMark.gameObject
                .SetActive(false);
        }
    }

    // =====================================
    // START DEPARTURE
    // =====================================

    public void BeginDeparture()
    {
        if (departureStarted || HasFinished)
            return;

        if (davey == null)
        {
            Debug.LogError(
                "DaveyEnding: Davey is missing.",
                this
            );
            return;
        }

        Transform characterExit =
            daveyExitPoint != null
                ? daveyExitPoint
                : daveyArrival != null
                    ? daveyArrival.characterStartPoint
                    : null;

        bool roverSeparate =
            landRover != null &&
            landRover != davey &&
            !landRover.IsChildOf(davey);

        Transform vehicleExit =
            landRoverExitPoint != null
                ? landRoverExitPoint
                : daveyArrival != null
                    ? daveyArrival.landRoverStartPoint
                    : null;

        if (characterExit == null)
        {
            Debug.LogError(
                "DaveyEnding: Davey Exit Point missing.",
                this
            );
            return;
        }

        if (roverSeparate && vehicleExit == null)
        {
            Debug.LogError(
                "DaveyEnding: Land Rover Exit Point missing.",
                this
            );
            return;
        }

        departureStarted = true;
        IsRunning = true;

        LockDaveyClicks();

        // The final line has already been shown.
        // Stop Davey's remaining dialogue and
        // close the dialogue UI automatically.
        if (daveyInteraction != null)
            daveyInteraction.enabled = false;

        if (dialogueManager != null)
            dialogueManager.StopAllCoroutines();

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        daveyRenderers =
            davey.GetComponentsInChildren<SpriteRenderer>(true);

        originalColors =
            new Color[daveyRenderers.Length];

        for (int i = 0; i < daveyRenderers.Length; i++)
        {
            originalColors[i] =
                daveyRenderers[i].color;
        }

        StartCoroutine(
            DepartureSequence(
                characterExit,
                vehicleExit,
                roverSeparate
            )
        );
    }

    // =====================================
    // DEPARTURE ANIMATION
    // =====================================

    private IEnumerator DepartureSequence(
        Transform characterExit,
        Transform vehicleExit,
        bool roverSeparate)
    {
        Debug.Log(
            "DaveyEnding: Davey is driving away.",
            this
        );

        Vector3 daveyStart = davey.position;
        Vector3 daveyEnd = characterExit.position;
        daveyEnd.z = daveyStart.z;

        Vector3 roverStart = Vector3.zero;
        Vector3 roverEnd = Vector3.zero;

        bool daveyInsideRover =
            roverSeparate &&
            davey.IsChildOf(landRover);

        if (roverSeparate)
        {
            roverStart = landRover.position;
            roverEnd = vehicleExit.position;
            roverEnd.z = roverStart.z;
        }

        float elapsed = 0f;
        float duration = Mathf.Max(
            0.01f,
            departureDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            float eased = t * t;

            // Move Davey toward exit.
            if (!daveyInsideRover)
            {
                davey.position = SnapToPixel(
                    Vector3.Lerp(
                        daveyStart,
                        daveyEnd,
                        eased
                    )
                );
            }

            // Move Land Rover.
            if (roverSeparate && landRover != null)
            {
                landRover.position = SnapToPixel(
                    Vector3.Lerp(
                        roverStart,
                        roverEnd,
                        eased
                    )
                );
            }

            ApplyDarkTone(t);

            yield return null;
        }

        if (!daveyInsideRover)
            davey.position = daveyEnd;

        if (roverSeparate && landRover != null)
            landRover.position = roverEnd;

        RestoreColors();

        if (hideAtEnd)
        {
            if (davey != null)
                davey.gameObject.SetActive(false);

            if (landRover != null)
                landRover.gameObject.SetActive(false);
        }

        IsRunning = false;
        HasFinished = true;

        Debug.Log(
            "DaveyEnding: Davey has departed.",
            this
        );

        onDepartureFinished?.Invoke();

        if (automaticallyNextTraveler &&
            encounterManager != null)
        {
            encounterManager.NextTraveler();
        }
    }

    // =====================================
    // DARK TONE
    // =====================================

    private void ApplyDarkTone(float progress)
    {
        if (!useDarkTone ||
            daveyRenderers == null)
            return;

        float brightness = Mathf.Lerp(
            1f,
            endingBrightness,
            progress
        );

        for (int i = 0; i < daveyRenderers.Length; i++)
        {
            if (daveyRenderers[i] == null)
                continue;

            Color c = originalColors[i];

            daveyRenderers[i].color = new Color(
                c.r * brightness,
                c.g * brightness,
                c.b * brightness,
                c.a
            );
        }
    }

    private void RestoreColors()
    {
        if (daveyRenderers == null)
            return;

        for (int i = 0; i < daveyRenderers.Length; i++)
        {
            if (daveyRenderers[i] != null)
            {
                daveyRenderers[i].color =
                    originalColors[i];
            }
        }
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
