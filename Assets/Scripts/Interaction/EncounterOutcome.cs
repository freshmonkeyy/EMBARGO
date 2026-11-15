
using UnityEngine;
using UnityEngine.Events;

public enum EncounterResult
{
    None,
    Approved,
    Denied,
    Detained
}

[System.Serializable]
public class EncounterBranch
{
    [Header("Consequences")]
    public bool givesWarning = false;

    [Header("Events")]
    public UnityEvent onSelected = new UnityEvent();
}

public class EncounterOutcome : MonoBehaviour
{
    [Header("Character")]
    public string characterName = "Traveler";

    [Header("Available Actions")]
    public bool allowDetention = false;

    [Header("Outcome Branches")]
    public EncounterBranch approved = new EncounterBranch();
    public EncounterBranch denied = new EncounterBranch();
    public EncounterBranch detained = new EncounterBranch();

    public bool TryResolve(
        EncounterResult result,
        out bool givesWarning)
    {
        givesWarning = false;

        if (result == EncounterResult.Detained &&
            !allowDetention)
        {
            Debug.LogWarning(
                characterName + " cannot be detained.",
                this
            );

            return false;
        }

        EncounterBranch branch = null;

        switch (result)
        {
            case EncounterResult.Approved:
                branch = approved;
                break;

            case EncounterResult.Denied:
                branch = denied;
                break;

            case EncounterResult.Detained:
                branch = detained;
                break;
        }

        if (branch == null)
            return false;

        givesWarning = branch.givesWarning;

        Debug.Log(
            characterName + " - " + result +
            " | Warning: " + givesWarning,
            this
        );

        branch.onSelected?.Invoke();

        return true;
    }
}
