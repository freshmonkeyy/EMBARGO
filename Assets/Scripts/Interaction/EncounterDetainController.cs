
using UnityEngine;
using UnityEngine.EventSystems;

// Universal Detain Controller
// Works for Lance, Ayu, Franco, and future travelers.

[RequireComponent(typeof(BoxCollider2D))]
public class EncounterDetainController : MonoBehaviour,
    IPointerDownHandler,
    IPointerClickHandler
{
    [Header("Existing Game Systems")]
    public EncounterDecisionController decisionController;
    public InspectController inspectController;
    public ViewSwitcher viewSwitcher;

    [Header("Detention Requirements")]
    public bool requireEvidence = true;
    public bool requireInterrogation = true;

    [Header("Debug")]
    public bool logClicks = true;

    [Header("Current Encounter - Read Only During Play")]
    [SerializeField]
    private EncounterOutcome trackedEncounter;

    [SerializeField]
    private bool interrogationCompleted;

    public bool HasInterrogated => interrogationCompleted;

    // =====================================
    // INITIALIZATION
    // =====================================

    private void Awake()
    {
        trackedEncounter = null;
        interrogationCompleted = false;
    }

    // =====================================
    // CURRENT TRAVELER
    // =====================================

    private void SyncEncounter()
    {
        EncounterOutcome current =
            decisionController != null
                ? decisionController.currentEncounter
                : null;

        if (trackedEncounter == current)
            return;

        trackedEncounter = current;

        // Reset interrogation only when
        // the actual traveler changes.
        interrogationCompleted = false;

        if (logClicks)
        {
            Debug.Log(
                "[DETAIN] Current traveler: " +
                (current != null
                    ? current.characterName
                    : "NONE"),
                this
            );
        }
    }

    // =====================================
    // INTERROGATION FINISHED
    // =====================================

    public void MarkInterrogationFinished()
    {
        SyncEncounter();

        if (decisionController == null ||
            trackedEncounter == null ||
            decisionController.IsResolved)
        {
            Debug.LogWarning(
                "[DETAIN] Interrogation ignored: " +
                "no active unresolved encounter.",
                this
            );

            return;
        }

        interrogationCompleted = true;

        Debug.Log(
            "[DETAIN] Interrogation completed for " +
            trackedEncounter.characterName,
            this
        );
    }

    // =====================================
    // GUARD INPUT
    // =====================================

    public void OnPointerDown(
        PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (logClicks)
        {
            Debug.Log(
                "[DETAIN] Guard pointer DOWN",
                this
            );
        }
    }

    public void OnPointerClick(
        PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (logClicks)
        {
            Debug.Log(
                "[DETAIN] Guard CLICK",
                this
            );
        }

        TryDetain();
    }

    // =====================================
    // DETENTION
    // =====================================

    public void TryDetain()
    {
        if (decisionController == null ||
            inspectController == null)
        {
            Debug.LogError(
                "[DETAIN] Missing Decision Controller " +
                "or Inspect Controller.",
                this
            );

            return;
        }

        SyncEncounter();

        if (trackedEncounter == null)
        {
            Debug.LogWarning(
                "[DETAIN] BLOCKED: No active traveler.",
                this
            );
            return;
        }

        if (decisionController.IsResolved)
        {
            Debug.LogWarning(
                "[DETAIN] BLOCKED: Encounter already resolved.",
                this
            );
            return;
        }

        // Cannot detain during view movement.
        if (viewSwitcher != null &&
            viewSwitcher.IsMoving)
        {
            Debug.LogWarning(
                "[DETAIN] BLOCKED: View is moving.",
                this
            );
            return;
        }

        // Detention only happens in Booth View.
        if (viewSwitcher != null &&
            viewSwitcher.IsCargo)
        {
            Debug.LogWarning(
                "[DETAIN] BLOCKED: Return to Booth View.",
                this
            );
            return;
        }

        // Cannot detain during Inspection Mode.
        if (inspectController.IsActive)
        {
            Debug.LogWarning(
                "[DETAIN] BLOCKED: Exit Inspection Mode.",
                this
            );
            return;
        }

        // Check if this traveler can be detained.
        if (!trackedEncounter.allowDetention)
        {
            Debug.LogWarning(
                "[DETAIN] BLOCKED: " +
                trackedEncounter.characterName +
                " has Allow Detention = FALSE.",
                this
            );
            return;
        }

        // Require confirmed evidence.
        if (requireEvidence &&
            !inspectController.CanDetain)
        {
            Debug.LogWarning(
                "[DETAIN] BLOCKED: Compare detention " +
                "evidence with the Detain rule.",
                this
            );
            return;
        }

        // Require finished interrogation.
        if (requireInterrogation &&
            !interrogationCompleted)
        {
            Debug.LogWarning(
                "[DETAIN] BLOCKED: Finish the ! " +
                "interrogation first.",
                this
            );
            return;
        }

        // =================================
        // SUCCESS
        // =================================

        Debug.Log(
            "[DETAIN] SUCCESS: Detaining " +
            trackedEncounter.characterName,
            this
        );

        // Existing decision controller handles
        // the correct traveler's detained ending.
        decisionController.Detain();
    }
}
