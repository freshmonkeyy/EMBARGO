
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

    // =====================================
    // NEW - ENCOUNTER DECISION REFERENCES
    // =====================================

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

    // =====================================
    // NEW - SHARED DECISION CONTROLLER
    // =====================================

    [Header("Decision System")]
    public EncounterDecisionController decisionController;

    [Header("Settings")]
    public int startingIndex = 0;

    public int CurrentIndex { get; private set; } = -1;

    private Dictionary<Transform, Vector3> savedPositions =
        new Dictionary<Transform, Vector3>();

    private Coroutine pendingArrival;
    private bool preparingArrival;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        if (travelers == null)
            return;

        foreach (TravelerEntry traveler in travelers)
        {
            if (traveler == null)
                continue;

            // Save original positions.
            SavePositions(traveler.documentSet);
            SavePositions(traveler.cargoSet);

            // EncounterManager controls arrivals.
            if (traveler.encounterArrival != null)
            {
                traveler.encounterArrival.playOnStart = false;
            }
        }
    }

    // =====================================
    // START
    // =====================================

    private void Start()
    {
        LoadTraveler(startingIndex);
    }

    // =====================================
    // LOAD TRAVELER
    // =====================================

    public void LoadTraveler(int index)
    {
        if (travelers == null ||
            index < 0 ||
            index >= travelers.Length)
        {
            Debug.LogWarning(
                "EncounterManager: Invalid traveler index."
            );

            return;
        }

        TravelerEntry current = travelers[index];

        if (current == null)
        {
            Debug.LogWarning(
                "EncounterManager: Traveler entry is null."
            );

            return;
        }

        // Only switch travelers in Booth.
        if (viewSwitcher != null &&
            (viewSwitcher.IsMoving ||
             viewSwitcher.IsCargo))
        {
            Debug.LogWarning(
                "EncounterManager: Return to Booth first."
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
            current.travelerName
        );

        // =================================
        // NEW - CONFIGURE DECISION SYSTEM
        // =================================

        ConfigureTravelerDecision(current);

        // =================================
        // BEGIN ARRIVAL
        // =================================

        if (current.encounterArrival != null)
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
                current.travelerName
            );
        }
    }

    // =====================================
    // NEW - CONFIGURE TRAVELER DECISION
    // =====================================

    private void ConfigureTravelerDecision(
        TravelerEntry traveler)
    {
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
                traveler.travelerName +
                ". Check EncounterOutcome, " +
                "DocumentReturnController and " +
                "EncounterEndingSequence.",
                this
            );
        }

        // Configure even if a reference is missing.
        // This prevents accidentally reusing
        // the previous traveler's ending.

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
    // BEGIN TRAVELER ARRIVAL
    // =====================================

    private IEnumerator BeginTravelerArrival(
        TravelerEntry traveler)
    {
        // Allow EncounterArrival.Start() to run.
        yield return null;

        if (traveler == null ||
            traveler.encounterArrival == null ||
            CurrentIndex < 0 ||
            CurrentIndex >= travelers.Length ||
            travelers[CurrentIndex] != traveler)
        {
            preparingArrival = false;
            pendingArrival = null;

            yield break;
        }

        EncounterArrival arrival =
            traveler.encounterArrival;

        if (arrival.isActiveAndEnabled)
        {
            arrival.BeginArrival();

            Debug.Log(
                "EncounterManager: Starting arrival for " +
                traveler.travelerName
            );
        }
        else
        {
            Debug.LogWarning(
                "EncounterManager: Arrival inactive for " +
                traveler.travelerName
            );
        }

        preparingArrival = false;
        pendingArrival = null;
    }

    // =====================================
    // NEXT TRAVELER
    // =====================================

    public void NextTraveler()
    {
        if (travelers == null ||
            travelers.Length == 0)
        {
            return;
        }

        if (preparingArrival)
        {
            Debug.LogWarning(
                "EncounterManager: Preparing arrival."
            );

            return;
        }

        if (CurrentIndex >= 0 &&
            CurrentIndex < travelers.Length)
        {
            TravelerEntry current =
                travelers[CurrentIndex];

            if (current != null &&
                current.encounterArrival != null &&
                current.encounterArrival.IsRunning)
            {
                Debug.LogWarning(
                    "EncounterManager: Wait until " +
                    "arrival is finished."
                );

                return;
            }
        }

        int nextIndex = CurrentIndex + 1;

        if (nextIndex >= travelers.Length)
        {
            Debug.Log(
                "EncounterManager: No more travelers."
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
