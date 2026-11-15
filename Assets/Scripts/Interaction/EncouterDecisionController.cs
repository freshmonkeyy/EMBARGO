
using UnityEngine;

public class EncounterDecisionController : MonoBehaviour
{
    [Header("Current Encounter")]
    public EncounterOutcome currentEncounter;

    [Header("Document Return")]
    public DocumentReturnController documentReturnController;

    [Header("Ending Sequence")]
    public EncounterEndingSequence endingSequence;

    [Header("Current Passport Stamp")]
    public StampTarget currentPassportStamp;

    public bool IsResolved { get; private set; }

    public EncounterResult LastResult { get; private set; }
        = EncounterResult.None;

    public bool WarningPending { get; private set; }

    // =====================================
    // RESOLVE PASSPORT DECISION
    // =====================================

    public void ResolveDecision()
    {
        Debug.Log(
            "[RESOLVE CHECK] " +
            "Controller=" + gameObject.name +
            " | IsResolved=" + IsResolved +
            " | Documents=" +
            (documentReturnController != null
                ? documentReturnController.name
                : "NULL") +
            " | IsComplete=" +
            (documentReturnController != null
                ? documentReturnController.IsComplete.ToString()
                : "NULL") +
            " | PassportStamp=" +
            (currentPassportStamp != null
                ? currentPassportStamp.Decision.ToString()
                : "NULL") +
            " | Ending=" +
            (endingSequence != null
                ? endingSequence.name
                : "NULL"),
            this
        );

        if (IsResolved)
            return;

        if (documentReturnController == null)
        {
            Debug.LogError(
                "DocumentReturnController is missing!",
                this
            );
            return;
        }

        if (!documentReturnController.IsComplete)
        {
            Debug.LogWarning(
                "Documents are not fully returned yet.",
                this
            );
            return;
        }

        // =====================================
        // READ CURRENT TRAVELER'S PASSPORT
        // =====================================

        if (currentPassportStamp == null)
        {
            Debug.LogError(
                "Current Passport Stamp is missing! " +
                "Check EncounterManager traveler settings.",
                this
            );
            return;
        }

        StampDecision stamp =
            currentPassportStamp.Decision;

        // Diagnostic: compare with the document
        // controller's previously stored decision.
        StampDecision returnedDecision =
            documentReturnController.FinalDecision;

        Debug.Log(
            "Current Traveler: " +
            (currentEncounter != null
                ? currentEncounter.characterName
                : "NULL") +
            " | Passport: " +
            currentPassportStamp.gameObject.name +
            " | Live Stamp: " + stamp +
            " | Return Decision: " + returnedDecision,
            this
        );

        if (stamp == StampDecision.None)
        {
            Debug.LogWarning(
                "The current passport has no valid stamp.",
                currentPassportStamp
            );
            return;
        }

        // Detect stale decisions from another traveler.
        if (returnedDecision != StampDecision.None &&
            returnedDecision != stamp)
        {
            Debug.LogWarning(
                "Passport decision and DocumentReturnController " +
                "decision do not match! " +
                "Using the CURRENT passport stamp.",
                this
            );
        }

        // =====================================
        // RESOLVE USING LIVE PASSPORT STAMP
        // =====================================

        switch (stamp)
        {
            case StampDecision.Approved:
                Resolve(EncounterResult.Approved);
                break;

            case StampDecision.Denied:
                Resolve(EncounterResult.Denied);
                break;

            default:
                Debug.LogWarning(
                    "No valid stamp decision found.",
                    this
                );
                break;
        }
    }

    // =====================================
    // DETAIN
    // =====================================

    public void Detain()
    {
        Resolve(EncounterResult.Detained);
    }

    // =====================================
    // RESOLVE ENCOUNTER
    // =====================================

    private void Resolve(EncounterResult result)
    {
        if (IsResolved)
            return;

        if (currentEncounter == null)
        {
            Debug.LogError(
                "Current Encounter is missing!",
                this
            );
            return;
        }

        if (endingSequence == null)
        {
            Debug.LogError(
                "Ending Sequence is missing!",
                this
            );
            return;
        }

        bool warning;

        bool success = currentEncounter.TryResolve(
            result,
            out warning
        );

        if (!success)
            return;

        IsResolved = true;
        LastResult = result;
        WarningPending = warning;

        Debug.Log(
            "Decision Resolved: " +
            currentEncounter.characterName +
            " | " + result +
            " | Warning: " + warning,
            this
        );

        endingSequence.PlayResult(result);
    }

    // =====================================
    // CONFIGURE ENCOUNTER - LEGACY
    // =====================================

    public void ConfigureEncounter(
        EncounterOutcome nextEncounter,
        DocumentReturnController nextDocuments)
    {
        currentEncounter = nextEncounter;
        documentReturnController = nextDocuments;

        currentPassportStamp = null;

        ResetDecision();
    }

    // =====================================
    // CONFIGURE ENCOUNTER WITH ENDING
    // =====================================

    public void ConfigureEncounter(
        EncounterOutcome nextEncounter,
        DocumentReturnController nextDocuments,
        EncounterEndingSequence nextEnding)
    {
        ConfigureEncounter(
            nextEncounter,
            nextDocuments,
            nextEnding,
            null
        );
    }

    // =====================================
    // CONFIGURE ENCOUNTER WITH PASSPORT
    // =====================================

    public void ConfigureEncounter(
        EncounterOutcome nextEncounter,
        DocumentReturnController nextDocuments,
        EncounterEndingSequence nextEnding,
        StampTarget nextPassportStamp)
    {
        currentEncounter = nextEncounter;
        documentReturnController = nextDocuments;
        endingSequence = nextEnding;
        currentPassportStamp = nextPassportStamp;

        ResetDecision();

        if (endingSequence != null)
        {
            endingSequence.ResetEnding();
        }

        Debug.Log(
            "Configured encounter: " +
            (currentEncounter != null
                ? currentEncounter.characterName
                : "NULL") +
            " | Passport: " +
            (currentPassportStamp != null
                ? currentPassportStamp.gameObject.name
                : "NULL"),
            this
        );
    }

    // =====================================
    // RESET DECISION
    // =====================================

    public void ResetDecision()
    {
        IsResolved = false;
        LastResult = EncounterResult.None;
        WarningPending = false;
    }
}
