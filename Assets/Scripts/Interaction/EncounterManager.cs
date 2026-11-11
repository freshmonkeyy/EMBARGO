
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TravelerEntry
{
    [Header("traveler")]
    public string travelerName;

    [Header("booth")]
    public GameObject boothCharacter;

    [Header("documents")]
    public GameObject documentSet;

    [Header("cargo")]
    public GameObject cargoVehicle;
    public GameObject cargoSet;
}

public class EncounterManager : MonoBehaviour
{
    [Header("travelers")]
    public TravelerEntry[] travelers;

    [Header("systems")]
    public ViewSwitcher viewSwitcher;
    public InspectController inspectController;

    [Header("settings")]
    public int startingIndex = 0;

    public int CurrentIndex { get; private set; } = -1;

    private Dictionary<Transform, Vector3> savedPositions =
        new Dictionary<Transform, Vector3>();

    void Awake()
    {
        // save the starting positions of each document
        foreach (TravelerEntry traveler in travelers)
        {
            if (traveler == null)
                continue;

            SavePositions(traveler.documentSet);
            SavePositions(traveler.cargoSet);
        }
    }

    void Start()
    {
        LoadTraveler(startingIndex);
    }

    public void LoadTraveler(int index)
    {
        if (travelers == null ||
            index < 0 ||
            index >= travelers.Length)
        {
            Debug.LogWarning("invalid traveler index");
            return;
        }

        if (travelers[index] == null)
            return;

        // only switch travelers while at the booth
        if (viewSwitcher != null &&
            (viewSwitcher.IsMoving || viewSwitcher.IsCargo))
        {
            Debug.LogWarning("return to the booth first");
            return;
        }

        // clear the previous inspection
        if (inspectController != null)
            inspectController.ResetEncounter();

        // hide all travelers and their objects
        foreach (TravelerEntry traveler in travelers)
        {
            if (traveler != null)
                SetTravelerActive(traveler, false);
        }

        TravelerEntry current = travelers[index];

        // restore document and cargo positions
        RestorePositions(current.documentSet);
        RestorePositions(current.cargoSet);

        // show the selected traveler
        SetTravelerActive(current, true);

        CurrentIndex = index;

        Debug.Log("current traveler: " + current.travelerName);
    }

    public void NextTraveler()
    {
        if (CurrentIndex + 1 >= travelers.Length)
        {
            Debug.Log("no more travelers");
            return;
        }

        LoadTraveler(CurrentIndex + 1);
    }

    private void SetTravelerActive(
        TravelerEntry traveler,
        bool active)
    {
        SetActive(traveler.boothCharacter, active);
        SetActive(traveler.documentSet, active);
        SetActive(traveler.cargoVehicle, active);
        SetActive(traveler.cargoSet, active);
    }

    private void SetActive(GameObject obj, bool active)
    {
        if (obj != null)
            obj.SetActive(active);
    }

    private void SavePositions(GameObject group)
    {
        if (group == null)
            return;

        foreach (Transform item in group.transform)
        {
            savedPositions[item] = item.localPosition;
        }
    }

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
