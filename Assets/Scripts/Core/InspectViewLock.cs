
using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class InspectViewLock : MonoBehaviour
{
    [Header("Existing Inspection System")]
    public InspectController inspectController;

    [Header("Scripts That Switch Booth / Cargo")]
    public Behaviour[] navigationScripts;

    [Header("Runtime")]
    [SerializeField] private bool navigationLocked;

    private bool[] originalStates;

    private void Awake()
    {
        if (inspectController == null)
        {
            inspectController =
                GetComponent<InspectController>();
        }
    }

    private void Update()
    {
        if (inspectController == null)
            return;

        bool inspectActive =
            inspectController.isActiveAndEnabled &&
            inspectController.IsActive;

        if (inspectActive && !navigationLocked)
        {
            LockNavigation();
        }
        else if (!inspectActive && navigationLocked)
        {
            UnlockNavigation();
        }
    }

    // =====================================
    // LOCK NAVIGATION
    // =====================================

    private void LockNavigation()
    {
        if (navigationLocked)
            return;

        int count = navigationScripts != null
            ? navigationScripts.Length
            : 0;

        originalStates = new bool[count];

        for (int i = 0; i < count; i++)
        {
            Behaviour script = navigationScripts[i];

            if (script == null ||
                script == this ||
                script == inspectController)
                continue;

            originalStates[i] = script.enabled;
            script.enabled = false;
        }

        navigationLocked = true;

        Debug.Log(
            "INSPECT MODE ON: Booth/Cargo navigation LOCKED.",
            this
        );
    }

    // =====================================
    // UNLOCK NAVIGATION
    // =====================================

    private void UnlockNavigation()
    {
        if (!navigationLocked)
            return;

        if (navigationScripts != null &&
            originalStates != null)
        {
            int count = Mathf.Min(
                navigationScripts.Length,
                originalStates.Length
            );

            for (int i = 0; i < count; i++)
            {
                Behaviour script = navigationScripts[i];

                if (script == null ||
                    script == this ||
                    script == inspectController)
                    continue;

                script.enabled = originalStates[i];
            }
        }

        navigationLocked = false;

        Debug.Log(
            "INSPECT MODE OFF: Booth/Cargo navigation UNLOCKED.",
            this
        );
    }

    // =====================================
    // SAFETY RESET
    // =====================================

    private void OnDisable()
    {
        UnlockNavigation();
    }

    private void OnDestroy()
    {
        UnlockNavigation();
    }
}
