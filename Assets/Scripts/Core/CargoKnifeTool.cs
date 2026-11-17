
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(DraggableItemCargo))]
[RequireComponent(typeof(PolygonCollider2D))]
public class CargoKnifeTool : MonoBehaviour,
    IBeginDragHandler,
    IEndDragHandler
{
    [Header("Existing Drag System")]
    public DraggableItemCargo draggableItem;
    public ViewSwitcher viewSwitcher;

    [Header("Knife Colliders")]
    public PolygonCollider2D dragCollider;
    public PolygonCollider2D bladeCollider;

    [Header("Breakable Targets")]
    public CargoBreakableItem[] targets;

    [Header("Settings")]
    public bool returnToStartOnRelease = true;
    public bool requireInspectMode = false;
    public bool disableWhenNoTargets = true;

    [Min(0f)]
    public float contactTolerance = 0.001f;

    [Header("Runtime")]
    [SerializeField]
    private bool damageActive = false;

    public bool DamageActive => damageActive;

    private Vector3 startingLocalPosition;
    private bool[] previousContacts;
    private bool originalCanDrag;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        if (draggableItem == null)
            draggableItem = GetComponent<DraggableItemCargo>();

        if (dragCollider == null)
            dragCollider = GetComponent<PolygonCollider2D>();

        if (viewSwitcher == null &&
            draggableItem != null)
        {
            viewSwitcher = draggableItem.viewSwitcher;
        }

        startingLocalPosition = transform.localPosition;

        if (draggableItem != null)
            originalCanDrag = draggableItem.canBeDragged;

        ResetContacts();

        damageActive = false;
    }

    private void OnEnable()
    {
        damageActive = false;
        ResetContacts();
    }

    // =====================================
    // ENABLE / DISABLE KNIFE AVAILABILITY
    // =====================================

    private void Update()
    {
        if (damageActive)
        {
            if (!CanUseKnife())
                StopKnife();

            return;
        }

        if (!disableWhenNoTargets)
            return;

        bool available = HasAvailableTarget();

        if (draggableItem != null)
        {
            draggableItem.canBeDragged =
                originalCanDrag && available;
        }

        if (dragCollider != null)
            dragCollider.enabled = available;

        if (bladeCollider != null)
            bladeCollider.enabled = available;
    }

    // =====================================
    // START DRAG - DAMAGE ON
    // =====================================

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (!CanUseKnife())
            return;

        if (bladeCollider == null)
        {
            Debug.LogError(
                "CargoKnifeTool: Blade Collider missing!",
                this
            );
            return;
        }

        damageActive = true;

        ResetContacts();

        Physics2D.SyncTransforms();

        // Ignore any target already touching
        // the blade when drag begins.
        for (int i = 0; i < previousContacts.Length; i++)
        {
            if (IsValidTarget(targets[i]))
            {
                previousContacts[i] =
                    IsBladeTouching(targets[i]);
            }
        }

        Debug.Log("Knife Damage: ON", this);
    }

    // =====================================
    // DETECT DAMAGE
    // =====================================

    private void LateUpdate()
    {
        // No damage unless the player
        // is actively dragging THIS knife.
        if (!damageActive)
            return;

        if (!CanUseKnife())
        {
            StopKnife();
            return;
        }

        if (targets == null || bladeCollider == null)
            return;

        if (previousContacts == null ||
            previousContacts.Length != targets.Length)
        {
            ResetContacts();
        }

        // DraggableItemCargo moves via Transform.
        // Sync the collider positions before testing.
        Physics2D.SyncTransforms();

        for (int i = 0; i < targets.Length; i++)
        {
            CargoBreakableItem target = targets[i];

            if (!IsValidTarget(target))
            {
                previousContacts[i] = false;
                continue;
            }

            bool touching = IsBladeTouching(target);

            // Count only a new contact.
            if (touching && !previousContacts[i])
            {
                target.ReceiveHit();
            }

            // Must leave before another hit.
            previousContacts[i] = touching;
        }
    }

    // =====================================
    // POLYGON TO POLYGON CONTACT
    // =====================================

    private bool IsBladeTouching(
        CargoBreakableItem target)
    {
        if (bladeCollider == null ||
            !bladeCollider.enabled ||
            target == null ||
            target.hitCollider == null ||
            !target.hitCollider.enabled)
        {
            return false;
        }

        // Accurate shape-to-shape distance.
        // Unlike Bounds.Intersects, this checks
        // the actual 2D collider geometry.
        ColliderDistance2D distance =
            Physics2D.Distance(
                bladeCollider,
                target.hitCollider
            );

        return distance.isOverlapped ||
               distance.distance <= contactTolerance;
    }

    // =====================================
    // END DRAG - DAMAGE OFF
    // =====================================

    public void OnEndDrag(PointerEventData eventData)
    {
        StopKnife();
    }

    private void StopKnife()
    {
        if (!damageActive)
            return;

        damageActive = false;

        ResetContacts();

        if (returnToStartOnRelease)
        {
            transform.localPosition =
                startingLocalPosition;

            Physics2D.SyncTransforms();
        }

        Debug.Log("Knife Damage: OFF", this);
    }

    // =====================================
    // VALID TARGET
    // =====================================

    private bool IsValidTarget(CargoBreakableItem target)
    {
        return target != null &&
               target.gameObject.activeInHierarchy &&
               target.isActiveAndEnabled &&
               !target.IsBroken &&
               target.hitCollider != null &&
               target.hitCollider.enabled;
    }

    private bool HasAvailableTarget()
    {
        if (targets == null)
            return false;

        foreach (CargoBreakableItem target in targets)
        {
            if (IsValidTarget(target))
                return true;
        }

        return false;
    }

    // =====================================
    // CAN USE KNIFE
    // =====================================

    private bool CanUseKnife()
    {
        if (draggableItem == null ||
            !draggableItem.isActiveAndEnabled ||
            !draggableItem.canBeDragged ||
            bladeCollider == null ||
            !bladeCollider.enabled ||
            !HasAvailableTarget())
        {
            return false;
        }

        // Cargo View only.
        if (viewSwitcher != null)
        {
            if (viewSwitcher.IsMoving ||
                !viewSwitcher.IsCargo)
            {
                return false;
            }
        }

        if (InspectController.Instance != null)
        {
            bool inspectActive =
                InspectController.Instance.IsActive;

            if (requireInspectMode && !inspectActive)
                return false;

            if (draggableItem.lockDuringInspection &&
                inspectActive)
                return false;
        }
        else if (requireInspectMode)
        {
            return false;
        }

        return true;
    }

    // =====================================
    // RESET CONTACTS
    // =====================================

    private void ResetContacts()
    {
        previousContacts = new bool[
            targets != null ? targets.Length : 0
        ];
    }

    private void OnDisable()
    {
        StopKnife();
        damageActive = false;
        ResetContacts();
    }
}
