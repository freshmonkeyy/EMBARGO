
using UnityEngine;

public class KamilSequenceTest : MonoBehaviour
{
    [Header("Existing Warning System")]
    public WarningManager warningManager;

    [Header("Test Settings")]
    public KeyCode testKey = KeyCode.F9;

    private void Awake()
    {
        if (warningManager == null)
            warningManager = GetComponent<WarningManager>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(testKey))
        {
            TriggerMaxWarnings();
        }
    }

    // =====================================
    // INSTANT MAXIMUM WARNING TEST
    // =====================================

    [ContextMenu("TEST - Trigger Maximum Warnings")]
    public void TriggerMaxWarnings()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning(
                "TEST: Enter Play Mode first.",
                this
            );
            return;
        }

        if (warningManager == null)
        {
            Debug.LogError(
                "TEST: WarningManager is missing!",
                this
            );
            return;
        }

        if (warningManager.HasReachedLimit)
        {
            Debug.LogWarning(
                "TEST: Maximum warnings already reached.",
                this
            );
            return;
        }

        Debug.Log(
            "TEST: Triggering maximum warnings...",
            this
        );

        // Add only the remaining warnings.
        // The final warning automatically
        // invokes On Max Warnings.
        while (!warningManager.HasReachedLimit)
        {
            warningManager.AddWarning();
        }

        Debug.Log(
            "TEST: Maximum warnings triggered!",
            this
        );
    }
}
