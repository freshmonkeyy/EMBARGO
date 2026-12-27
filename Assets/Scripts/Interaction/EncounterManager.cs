using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TravelerEntry
{
    [Header("Traveler")]
    public string travelerName;

    [Header("Booth")]
    public GameObject boothCharacter;

    [Header("Documents")]
    public GameObject documentSet;

    [Header("Cargo")]
    public GameObject cargoVehicle;
    public GameObject cargoSet;

    [Header("Arrival")]
    public EncounterArrival encounterArrival;

    [Header("Special Arrival Without Documents (Davey)")]
    public DaveyArrival daveyArrival;

    [Header("Encounter Decision")]
    public EncounterOutcome encounterOutcome;

    public DocumentReturnController documentReturnController;

    public EncounterEndingSequence endingSequence;

    [Header("Passport Stamp Target")]
    public StampTarget passportStampTarget;
}

[DefaultExecutionOrder(300)]
public class EncounterManager : MonoBehaviour
{
    [Header("Travelers")]
    public TravelerEntry[] travelers;

    [Header("Existing Systems")]
    public ViewSwitcher viewSwitcher;
    public InspectController inspectController;

    [Header("Decision System")]
    public EncounterDecisionController decisionController;

    [Header("Settings")]
    public int startingIndex = 0;

    // =====================================
    // OPENING TUTORIAL
    // =====================================

    [Header("Opening Tutorial")]
    public bool playIntro = true;

    public bool IsIntroPlaying { get; private set; }

    private InspectionIntroSequence intro;
    private bool fadeAfterRetry;

    // =====================================
    // RUNTIME
    // =====================================

    public int CurrentIndex { get; private set; } = -1;

    private readonly Dictionary<Transform, Vector3>
        savedPositions =
            new Dictionary<Transform, Vector3>();

    private Coroutine pendingArrival;
    private bool preparingArrival;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        // Automatically find the intro script.
        intro = GetComponent<InspectionIntroSequence>();

        // RETRY from Game Over skips the opening,
        // but keeps the same slow fade in.
        if (EmbargoGameOver.RetryRequested)
        {
            EmbargoGameOver.RetryRequested = false;
            playIntro = false;
            startingIndex = 0;

            fadeAfterRetry =
                intro != null &&
                intro.isActiveAndEnabled;

            if (intro != null && intro.greenLight != null)
                intro.greenLight.SetActive(true);
        }

        // Check whether opening should play.
        IsIntroPlaying =
            playIntro &&
            intro != null &&
            intro.isActiveAndEnabled;

        if (playIntro && !IsIntroPlaying)
        {
            Debug.LogWarning(
                "InspectionIntroSequence missing or disabled. " +
                "Skipping intro.",
                this
            );
        }

        if (travelers == null)
            return;

        foreach (TravelerEntry traveler in travelers)
        {
            if (traveler == null)
                continue;

            // Save original positions.
            SavePositions(traveler.documentSet);
            SavePositions(traveler.cargoSet);

            // Prevent automatic arrivals.
            if (traveler.encounterArrival != null)
            {
                traveler.encounterArrival.playOnStart = false;
            }

            // Hide all travelers during the intro or retry fade.
            if (IsIntroPlaying || fadeAfterRetry)
            {
                SetTravelerActive(
                    traveler,
                    false
                );
            }
        }
    }

    // =====================================
    // START
    // =====================================

    private IEnumerator Start()
    {
        // Play the entire opening tutorial first.
        if (IsIntroPlaying)
        {
            Debug.Log(
                "EncounterManager: Starting opening tutorial.",
                this
            );

            yield return intro.Play(viewSwitcher);

            IsIntroPlaying = false;

            Debug.Log(
                "EncounterManager: Opening tutorial finished.",
                this
            );
        }
        else if (fadeAfterRetry)
        {
            // Blocks travelers until the fade is done.
            IsIntroPlaying = true;

            yield return intro.PlayRetryFade();

            IsIntroPlaying = false;
            fadeAfterRetry = false;
        }

        // Start normal gameplay.
        LoadTraveler(startingIndex);
    }

    // =====================================
    // LOAD TRAVELER
    // =====================================

    public void LoadTraveler(int index)
    {
        // Prevent loading during the opening.
        if (IsIntroPlaying)
            return;

        if (travelers == null ||
            index < 0 ||
            index >= travelers.Length)
        {
            Debug.LogWarning(
                "EncounterManager: Invalid traveler index.",
                this
            );

            return;
        }

        TravelerEntry current = travelers[index];

        if (current == null)
        {
            Debug.LogWarning(
                "EncounterManager: Traveler entry is null.",
                this
            );

            return;
        }

        if (viewSwitcher != null &&
            (viewSwitcher.IsMoving ||
             viewSwitcher.IsCargo))
        {
            Debug.LogWarning(
                "EncounterManager: Return to Booth first.",
                this
            );

            return;
        }

        // Cancel pending arrival.
        if (pendingArrival != null)
        {
            StopCoroutine(pendingArrival);
            pendingArrival = null;
        }

        preparingArrival = false;

        // Reset inspection.
        if (inspectController != null)
        {
            inspectController.ResetEncounter();
        }

        // =================================
        // HIDE ALL TRAVELERS
        // =================================

        foreach (TravelerEntry traveler in travelers)
        {
            if (traveler == null)
                continue;

            SetTravelerActive(traveler, false);
        }

        // =================================
        // RESTORE SELECTED TRAVELER
        // =================================

        RestorePositions(current.documentSet);
        RestorePositions(current.cargoSet);

        SetTravelerActive(current, true);

        CurrentIndex = index;

        Debug.Log(
            "EncounterManager: Current traveler is " +
            current.travelerName,
            this
        );

        // =================================
        // CONFIGURE DECISION SYSTEM
        // =================================

        ConfigureTravelerDecision(current);

        // =================================
        // BEGIN ARRIVAL
        // =================================

        if (current.daveyArrival != null)
        {
            current.daveyArrival.BeginArrival();

            Debug.Log(
                "EncounterManager: Starting Davey arrival.",
                this
            );
        }
        else if (current.encounterArrival != null)
        {
            preparingArrival = true;

            pendingArrival = StartCoroutine(
                BeginTravelerArrival(current)
            );
        }
        else
        {
            Debug.LogWarning(
                "EncounterManager: No EncounterArrival " +
                "assigned for " +
                current.travelerName,
                this
            );
        }
    }

    // =====================================
    // CONFIGURE TRAVELER DECISION
    // =====================================

    private void ConfigureTravelerDecision(
        TravelerEntry traveler)
    {
        // Davey has no passport, stamps,
        // document return or standard ending.
        if (traveler.daveyArrival != null)
        {
            if (decisionController != null)
            {
                decisionController.ConfigureEncounter(
                    null,
                    null,
                    null,
                    null
                );
            }

            return;
        }

        if (decisionController == null)
        {
            Debug.LogError(
                "EncounterManager: " +
                "Decision Controller is not assigned!",
                this
            );

            return;
        }

        if (traveler.encounterOutcome == null ||
            traveler.documentReturnController == null ||
            traveler.endingSequence == null)
        {
            Debug.LogError(
                "EncounterManager: Missing decision " +
                "references for " +
                traveler.travelerName,
                this
            );
        }

        decisionController.ConfigureEncounter(
            traveler.encounterOutcome,
            traveler.documentReturnController,
            traveler.endingSequence,
            traveler.passportStampTarget
        );

        Debug.Log(
            "EncounterManager: Decision configured for " +
            traveler.travelerName,
            this
        );
    }

    // =====================================
    // BEGIN NORMAL TRAVELER ARRIVAL
    // =====================================

    private IEnumerator BeginTravelerArrival(
        TravelerEntry traveler)
    {
        // Allow EncounterArrival.Start() to run.
        yield return null;

        if (traveler != null &&
            traveler.encounterArrival != null &&
            travelers != null &&
            CurrentIndex >= 0 &&
            CurrentIndex < travelers.Length &&
            travelers[CurrentIndex] == traveler)
        {
            EncounterArrival arrival =
                traveler.encounterArrival;

            if (arrival.isActiveAndEnabled)
            {
                arrival.BeginArrival();

                Debug.Log(
                    "EncounterManager: Starting arrival for " +
                    traveler.travelerName,
                    this
                );
            }
            else
            {
                Debug.LogWarning(
                    "EncounterManager: Arrival inactive for " +
                    traveler.travelerName,
                    this
                );
            }
        }

        preparingArrival = false;
        pendingArrival = null;
    }

    // =====================================
    // NEXT TRAVELER
    // =====================================

    public void NextTraveler()
    {
        // Prevent advancing during opening.
        if (IsIntroPlaying)
            return;

        if (travelers == null ||
            travelers.Length == 0)
        {
            return;
        }

        if (preparingArrival)
        {
            Debug.LogWarning(
                "EncounterManager: Preparing arrival.",
                this
            );

            return;
        }

        if (CurrentIndex >= 0 &&
            CurrentIndex < travelers.Length)
        {
            TravelerEntry current =
                travelers[CurrentIndex];

            // Wait until Davey finishes arriving.
            if (current != null &&
                current.daveyArrival != null &&
                current.daveyArrival.IsRunning)
            {
                Debug.LogWarning(
                    "EncounterManager: Wait until " +
                    "Davey arrival is finished.",
                    this
                );

                return;
            }

            // Wait until normal arrival finishes.
            if (current != null &&
                current.encounterArrival != null &&
                current.encounterArrival.IsRunning)
            {
                Debug.LogWarning(
                    "EncounterManager: Wait until " +
                    "arrival is finished.",
                    this
                );

                return;
            }
        }

        int nextIndex = CurrentIndex + 1;

        if (nextIndex >= travelers.Length)
        {
            Debug.Log(
                "EncounterManager: No more travelers.",
                this
            );

            return;
        }

        LoadTraveler(nextIndex);
    }

    // =====================================
    // ACTIVE / INACTIVE TRAVELER
    // =====================================

    private void SetTravelerActive(
        TravelerEntry traveler,
        bool active)
    {
        SetActive(traveler.boothCharacter, active);
        SetActive(traveler.documentSet, active);
        SetActive(traveler.cargoVehicle, active);
        SetActive(traveler.cargoSet, active);

        if (traveler.encounterArrival != null)
        {
            SetActive(
                traveler.encounterArrival.gameObject,
                active
            );
        }

        if (traveler.daveyArrival != null)
        {
            SetActive(
                traveler.daveyArrival.gameObject,
                active
            );
        }
    }

    private void SetActive(
        GameObject obj,
        bool active)
    {
        if (obj != null)
        {
            obj.SetActive(active);
        }
    }

    // =====================================
    // SAVE POSITIONS
    // =====================================

    private void SavePositions(GameObject group)
    {
        if (group == null)
            return;

        foreach (Transform item in group.transform)
        {
            savedPositions[item] =
                item.localPosition;
        }
    }

    // =====================================
    // RESTORE POSITIONS
    // =====================================

    private void RestorePositions(GameObject group)
    {
        if (group == null)
            return;

        foreach (Transform item in group.transform)
        {
            if (savedPositions.TryGetValue(
                item,
                out Vector3 position))
            {
                item.localPosition = position;
            }
        }
    }
}