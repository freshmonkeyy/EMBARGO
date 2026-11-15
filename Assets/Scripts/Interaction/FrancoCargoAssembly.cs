
using UnityEngine;

public class FrancoCargoAssembly : MonoBehaviour
{
    [Header("Three Metal Parts")]
    public DraggableItemCargo metalPart1;
    public DraggableItemCargo metalPart2;
    public DraggableItemCargo metalPart3;

    [Header("Assembly Targets")]
    public Transform part1Target;
    public Transform part3Target;

    [Header("Snap Settings")]
    [Min(0.01f)]
    public float snapDistance = 0.5f;

    [Header("Completed Evidence")]
    public GameObject combinedEvidence;
    public InspectionField evidenceField;

    public bool IsAssembled { get; private set; }

    // =====================================
    // INITIALIZATION
    // =====================================

    private void Awake()
    {
        IsAssembled = false;

        if (combinedEvidence != null)
            combinedEvidence.SetActive(false);
    }

    // =====================================
    // DRAG EVENTS
    // =====================================

    private void OnEnable()
    {
        Subscribe(metalPart1);
        Subscribe(metalPart2);
        Subscribe(metalPart3);
    }

    private void OnDisable()
    {
        Unsubscribe(metalPart1);
        Unsubscribe(metalPart2);
        Unsubscribe(metalPart3);
    }

    private void Subscribe(DraggableItemCargo item)
    {
        if (item == null)
            return;

        item.DragReleased -= OnPartReleased;
        item.DragReleased += OnPartReleased;
    }

    private void Unsubscribe(DraggableItemCargo item)
    {
        if (item == null)
            return;

        item.DragReleased -= OnPartReleased;
    }

    private void OnPartReleased(DraggableItemCargo item)
    {
        if (IsAssembled)
            return;

        Debug.Log(
            "FRANCO: Released " + item.gameObject.name,
            this
        );

        CheckAssembly();
    }

    // =====================================
    // CHECK ASSEMBLY
    // =====================================

    private void CheckAssembly()
    {
        if (metalPart1 == null ||
            metalPart2 == null ||
            metalPart3 == null ||
            part1Target == null ||
            part3Target == null)
        {
            Debug.LogWarning(
                "FrancoCargoAssembly: Missing metal parts or targets.",
                this
            );

            return;
        }

        // All three parts must be active.
        if (!metalPart1.gameObject.activeInHierarchy ||
            !metalPart2.gameObject.activeInHierarchy ||
            !metalPart3.gameObject.activeInHierarchy)
        {
            return;
        }

        // Check Metal1's distance from its target.
        float distance1 = Vector2.Distance(
            metalPart1.transform.position,
            part1Target.position
        );

        // Check Metal3's distance from its target.
        float distance3 = Vector2.Distance(
            metalPart3.transform.position,
            part3Target.position
        );

        Debug.Log(
    "FRANCO ASSEMBLY CHECK\n" +
    "Metal1 Distance: " + distance1.ToString("F3") +
    "\nMetal3 Distance: " + distance3.ToString("F3") +
    "\nRequired Distance: " + snapDistance,
    this
);

        // Both parts must be close enough.
        if (distance1 > snapDistance ||
            distance3 > snapDistance)
        {
            return;
        }

        AssembleParts();
    }

    // =====================================
    // COMPLETE ASSEMBLY
    // =====================================

    private void AssembleParts()
    {
        if (combinedEvidence == null ||
            evidenceField == null)
        {
            Debug.LogError(
                "FrancoCargoAssembly: Combined Evidence references missing!",
                this
            );

            return;
        }

        IsAssembled = true;

        // Snap Metal1 and Metal3 into position.
        SnapPart(metalPart1, part1Target);
        SnapPart(metalPart3, part3Target);

        // Lock Metal2 in its current position.
        LockPart(metalPart2);

        // Position the evidence at Metal2.
        combinedEvidence.transform.position =
            metalPart2.transform.position;

        combinedEvidence.transform.rotation =
            metalPart2.transform.rotation;

        // Activate the combined inspection object.
        combinedEvidence.SetActive(true);

        // Enable the inspection evidence.
        evidenceField.RevealEvidence();

        // IMPORTANT:
        // No SetParent() calls.
        // All three metal parts stay under
        // their original BoxTopVisual parents.

        Debug.Log(
            "FRANCO: All three metal parts assembled!",
            this
        );
    }

    // =====================================
    // SNAP INDIVIDUAL PART
    // =====================================

    private void SnapPart(
        DraggableItemCargo item,
        Transform target)
    {
        if (item == null || target == null)
            return;

        Vector3 position = target.position;

        // Preserve original depth.
        position.z = item.transform.position.z;

        item.transform.position = position;
        item.transform.rotation = target.rotation;

        LockPart(item);
    }

    // =====================================
    // LOCK PART AFTER ASSEMBLY
    // =====================================

    private void LockPart(DraggableItemCargo item)
    {
        if (item == null)
            return;

        item.canBeDragged = false;
        item.enabled = false;

        // Disable the part's colliders so
        // they don't block CombinedEvidence.
        Collider2D[] colliders =
            item.GetComponentsInChildren<Collider2D>(true);

        foreach (Collider2D col in colliders)
        {
            if (col != null)
                col.enabled = false;
        }
    }
}
