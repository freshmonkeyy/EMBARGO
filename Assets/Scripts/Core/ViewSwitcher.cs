
using System.Collections;
using UnityEngine;

public class ViewSwitcher : MonoBehaviour
{
    [Header("Dialogue & Animation Locks")]
    [SerializeField] private GameObject dialoguePanel;

    // Kept for existing Inspector compatibility.
    [SerializeField] private EncounterArrival arrivalSequence;

    [SerializeField] private EncounterEndingSequence endingSequence;

    [Header("Top View")]
    public Transform boothEnv;
    public Transform standEnv;

    [Header("Inspection Items")]
    public Transform boothItems;
    public Transform cargoItems;

    [Header("Desk Brightness")]
    public SpriteRenderer inspectionBG;

    public Color boothDeskColor =
        new Color(0.65f, 0.65f, 0.65f, 1f);

    public Color cargoDeskColor = Color.white;

    [Header("Transition Settings")]
    public int screenWidthPixels = 496;
    public int pixelsPerUnit = 16;
    public float transitionDuration = 0.7f;
    public bool snapToPixels = true;

    public bool IsMoving { get; private set; }
    public bool IsCargo { get; private set; }

    private Vector3 boothEnvHome;
    private Vector3 standEnvHome;

    private Vector3 boothItemsHome;
    private Vector3 cargoItemsHome;

    private float slideDistance;

    private void Awake()
    {
        if (boothEnv == null ||
            standEnv == null ||
            boothItems == null ||
            cargoItems == null)
        {
            Debug.LogError(
                "ViewSwitcher is missing references.",
                this
            );

            enabled = false;
            return;
        }

        // Calculate the width of one view.
        slideDistance =
            (float)screenWidthPixels /
            Mathf.Max(1, pixelsPerUnit);

        // Remember original positions.
        boothEnvHome = boothEnv.localPosition;
        standEnvHome = standEnv.localPosition;

        boothItemsHome = boothItems.localPosition;
        cargoItemsHome = cargoItems.localPosition;

        // Keep both environments active for sliding.
        boothEnv.gameObject.SetActive(true);
        standEnv.gameObject.SetActive(true);

        IsMoving = false;
        IsCargo = false;

        // Start at the booth.
        ApplyView(false);
    }

    // =====================================
    // VIEW CONTROLS
    // =====================================

    public void GoToCargo()
    {
        if (IsViewSwitchLocked())
            return;

        if (IsMoving || IsCargo)
            return;

        StartCoroutine(SlideToView(true));
    }

    public void GoToBooth()
    {
        if (IsViewSwitchLocked())
            return;

        if (IsMoving || !IsCargo)
            return;

        StartCoroutine(SlideToView(false));
    }

    // =====================================
    // VIEW TRANSITION
    // =====================================

    private IEnumerator SlideToView(bool toCargo)
    {
        IsMoving = true;

        // Save current positions.
        Vector3 boothStart = boothEnv.localPosition;
        Vector3 standStart = standEnv.localPosition;

        Vector3 boothItemsStart = boothItems.localPosition;
        Vector3 cargoItemsStart = cargoItems.localPosition;

        // Booth on the right, cargo on the left.
        Vector3 boothTarget =
            boothEnvHome +
            Vector3.right * (toCargo ? slideDistance : 0f);

        Vector3 standTarget =
            standEnvHome +
            Vector3.left * (toCargo ? 0f : slideDistance);

        // Lower inspection items.
        Vector3 boothItemsTarget =
            boothItemsHome +
            Vector3.right * (toCargo ? slideDistance : 0f);

        Vector3 cargoItemsTarget =
            cargoItemsHome +
            Vector3.left * (toCargo ? 0f : slideDistance);

        Color startDeskColor = inspectionBG != null
            ? inspectionBG.color
            : Color.white;

        Color targetDeskColor = toCargo
            ? cargoDeskColor
            : boothDeskColor;

        float elapsed = 0f;

        float duration = Mathf.Max(
            0.01f,
            transitionDuration
        );

        // Animate both environments and document groups.
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            t = Mathf.SmoothStep(0f, 1f, t);

            boothEnv.localPosition = SlidePosition(
                boothStart,
                boothTarget,
                t
            );

            standEnv.localPosition = SlidePosition(
                standStart,
                standTarget,
                t
            );

            boothItems.localPosition = SlidePosition(
                boothItemsStart,
                boothItemsTarget,
                t
            );

            cargoItems.localPosition = SlidePosition(
                cargoItemsStart,
                cargoItemsTarget,
                t
            );

            // Booth darker, cargo brighter.
            if (inspectionBG != null)
            {
                inspectionBG.color = Color.Lerp(
                    startDeskColor,
                    targetDeskColor,
                    t
                );
            }

            yield return null;
        }

        IsCargo = toCargo;

        // Snap everything to exact positions.
        ApplyView(IsCargo);

        IsMoving = false;
    }

    // =====================================
    // PIXEL-PERFECT MOVEMENT
    // =====================================

    private Vector3 SlidePosition(
        Vector3 start,
        Vector3 target,
        float t)
    {
        Vector3 position = Vector3.Lerp(
            start,
            target,
            t
        );

        if (snapToPixels && pixelsPerUnit > 0)
        {
            position.x =
                Mathf.Round(position.x * pixelsPerUnit) /
                pixelsPerUnit;
        }

        return position;
    }

    // =====================================
    // APPLY VIEW
    // =====================================

    private void ApplyView(bool cargo)
    {
        // Upper view.
        boothEnv.localPosition =
            boothEnvHome +
            Vector3.right * (cargo ? slideDistance : 0f);

        standEnv.localPosition =
            standEnvHome +
            Vector3.left * (cargo ? 0f : slideDistance);

        // Lower inspection items.
        boothItems.localPosition =
            boothItemsHome +
            Vector3.right * (cargo ? slideDistance : 0f);

        cargoItems.localPosition =
            cargoItemsHome +
            Vector3.left * (cargo ? 0f : slideDistance);

        // Desk brightness.
        if (inspectionBG != null)
        {
            inspectionBG.color = cargo
                ? cargoDeskColor
                : boothDeskColor;
        }
    }

    // =====================================
    // VIEW SWITCH LOCKS
    // =====================================

    private bool IsViewSwitchLocked()
    {
        // Lock during ANY active traveler arrival,
        // including movement, dialogue and handover.
        if (IsAnyArrivalRunning())
            return true;

        // Lock while dialogue panel is active.
        if (dialoguePanel != null &&
            dialoguePanel.activeInHierarchy)
            return true;

        // Lock during departure and ending sequences.
        if (endingSequence != null &&
            endingSequence.IsRunning)
            return true;

        return false;
    }

    // =====================================
    // CHECK ALL ENCOUNTER ARRIVALS
    // =====================================

    private bool IsAnyArrivalRunning()
    {
        EncounterArrival[] arrivals =
    FindObjectsByType<EncounterArrival>(
        FindObjectsInactive.Include,
        FindObjectsSortMode.None
    );

        foreach (EncounterArrival arrival in arrivals)
        {
            if (arrival == null)
                continue;

            // Ignore disabled arrival components.
            if (!arrival.isActiveAndEnabled)
                continue;

            // Lock if any active arrival is running.
            if (arrival.IsRunning)
                return true;
        }

        return false;
    }
}
