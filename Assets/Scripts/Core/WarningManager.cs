
using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class WarningManager : MonoBehaviour
{
    [Header("Existing Systems")]
    public EncounterManager encounterManager;

    [Header("Warning Settings")]
    [Min(1)]
    public int maxWarnings = 3;

    [Header("Optional Warning UI")]
    public TMP_Text warningText;

    [Header("Events")]
    public UnityEvent onWarningAdded = new UnityEvent();
    public UnityEvent onMaxWarnings = new UnityEvent();

    [Header("Runtime")]
    [SerializeField] private int currentWarnings = 0;

    private bool limitTriggered = false;

    public int CurrentWarnings => currentWarnings;

    public bool HasReachedLimit =>
        currentWarnings >= maxWarnings;

    // =====================================
    // START
    // =====================================

    private void Start()
    {
        UpdateWarningText();
    }

    // =====================================
    // ADD WARNING
    // =====================================

    public void AddWarning()
    {
        // Do not count past the maximum.
        if (HasReachedLimit)
            return;

        currentWarnings++;

        Debug.Log(
            "WARNING: " +
            currentWarnings + "/" + maxWarnings,
            this
        );

        UpdateWarningText();

        onWarningAdded?.Invoke();

        // =================================
        // MAXIMUM WARNINGS
        // =================================

        if (HasReachedLimit && !limitTriggered)
        {
            limitTriggered = true;

            Debug.Log(
                "WARNING LIMIT REACHED! " +
                "Maximum warnings: " + maxWarnings,
                this
            );

            onMaxWarnings?.Invoke();
        }
    }

    // =====================================
    // CONTINUE TO NEXT TRAVELER
    // =====================================

    public void NextTravelerIfAllowed()
    {
        if (HasReachedLimit)
        {
            Debug.Log(
                "Cannot proceed. Warning limit reached.",
                this
            );

            return;
        }

        if (encounterManager == null)
        {
            Debug.LogError(
                "WarningManager: EncounterManager missing!",
                this
            );

            return;
        }

        encounterManager.NextTraveler();
    }

    // =====================================
    // WARNING UI
    // =====================================

    private void UpdateWarningText()
    {
        if (warningText != null)
        {
            warningText.text =
                "WARNINGS " +
                currentWarnings + "/" + maxWarnings;
        }
    }

    // =====================================
    // RESET
    // =====================================

    public void ResetWarnings()
    {
        currentWarnings = 0;
        limitTriggered = false;

        UpdateWarningText();

        Debug.Log(
            "WarningManager: Warnings reset.",
            this
        );
    }

    // =====================================
    // TEST USING INSPECTOR
    // =====================================

    [ContextMenu("TEST - Add Warning")]
    private void TestAddWarning()
    {
        AddWarning();
    }

    [ContextMenu("TEST - Reset Warnings")]
    private void TestResetWarnings()
    {
        ResetWarnings();
    }
}
