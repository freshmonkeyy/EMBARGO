
using UnityEngine;

public class FrancoCargoAssembly : MonoBehaviour
{
    [Header("Three Metal Parts")]
    public DraggableItemCargo metalPart1;
    public DraggableItemCargo metalPart2;
    public DraggableItemCargo metalPart3;

    // Kept for compatibility with old Inspector data.
    // Assembly no longer depends on fixed positions.
    [HideInInspector]
    public Transform part1Target;

    [HideInInspector]
    public Transform part3Target;

    [Header("Assembly Settings")]
    [Min(0.01f)]
    public float snapDistance = 0.15f;

    [Header("Completed Gun")]
    public GameObject combinedEvidence;
    public InspectionField evidenceField;

    [Tooltip(
        "Optional. Only needed if CombinedEvidence " +
        "does not already have a full gun sprite."
    )]
    public Sprite fullGunSprite;

    [Header("Completed Gun Hitbox")]
    [Min(0f)]
    public float colliderPadding = 0.05f;

    [Header("Franco Documents")]
    public GameObject francoDocsRoot;
    public GameObject[] additionalDocuments;

    public bool IsAssembled { get; private set; }

    private bool documentsHidden;

    // =====================================
    // INITIALIZATION
    // =====================================

    private void Awake()
    {
        IsAssembled = false;
        documentsHidden = false;

        if (combinedEvidence != null)
            combinedEvidence.SetActive(false);

        // Prevent the completed gun inspection field
        // from intercepting clicks before assembly.
        if (evidenceField != null)
        {
            BoxCollider2D hitbox =
                evidenceField.GetComponent<BoxCollider2D>();

            if (hitbox != null)
                hitbox.enabled = false;
        }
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

        CheckAssembly();
    }

    // =====================================
    // CHECK ASSEMBLY
    // =====================================

    private void CheckAssembly()
    {
        if (metalPart1 == null ||
            metalPart2 == null ||
            metalPart3 == null)
        {
            Debug.LogWarning(
                "FRANCO: Missing metal parts.",
                this
            );
            return;
        }

        if (!metalPart1.gameObject.activeInHierarchy ||
            !metalPart2.gameObject.activeInHierarchy ||
            !metalPart3.gameObject.activeInHierarchy)
        {
            return;
        }

        Collider2D c1 = GetPartCollider(metalPart1);
        Collider2D c2 = GetPartCollider(metalPart2);
        Collider2D c3 = GetPartCollider(metalPart3);

        if (c1 == null || c2 == null || c3 == null)
        {
            Debug.LogWarning(
                "FRANCO: Missing part colliders.",
                this
            );
            return;
        }

        Physics2D.SyncTransforms();

        bool connected12 = AreConnected(c1, c2);
        bool connected13 = AreConnected(c1, c3);
        bool connected23 = AreConnected(c2, c3);

        // All three parts must belong
        // to one connected assembly.
        bool complete =
            (connected12 && connected13) ||
            (connected12 && connected23) ||
            (connected13 && connected23);

        if (!complete)
            return;

        AssembleParts();
    }

    private Collider2D GetPartCollider(
        DraggableItemCargo item)
    {
        if (item == null)
            return null;

        PolygonCollider2D polygon =
            item.GetComponent<PolygonCollider2D>();

        if (polygon != null && polygon.enabled)
            return polygon;

        return item.GetComponentInChildren<Collider2D>();
    }

    private bool AreConnected(
        Collider2D a,
        Collider2D b)
    {
        if (a == null || b == null)
            return false;

        ColliderDistance2D distance = a.Distance(b);

        return distance.isValid &&
               distance.distance <= snapDistance;
    }

    // =====================================
    // ASSEMBLE COMPLETE GUN
    // =====================================

    private void AssembleParts()
    {
        if (combinedEvidence == null ||
            evidenceField == null)
        {
            Debug.LogError(
                "FRANCO: CombinedEvidence or " +
                "EvidenceField missing!",
                this
            );
            return;
        }

        // InspectionField cannot also be one
        // of the metal parts we're about to hide.
        if (evidenceField.gameObject == metalPart1.gameObject ||
            evidenceField.gameObject == metalPart2.gameObject ||
            evidenceField.gameObject == metalPart3.gameObject)
        {
            Debug.LogError(
                "FRANCO: EvidenceField must be a " +
                "separate object from Metal Parts.",
                this
            );
            return;
        }

        // =================================
        // 1. PROTECT COMPLETED GUN HIERARCHY
        // =================================

        Transform gun = combinedEvidence.transform;

        bool insideMetalPart =
            gun.IsChildOf(metalPart1.transform) ||
            gun.IsChildOf(metalPart2.transform) ||
            gun.IsChildOf(metalPart3.transform);

        bool insideDocuments =
            francoDocsRoot != null &&
            gun.IsChildOf(francoDocsRoot.transform);

        bool insideField =
            evidenceField.transform != gun &&
            gun.IsChildOf(evidenceField.transform);

        // If completed gun is inside an object
        // that will be hidden, move it out first.
        if (insideMetalPart ||
            insideDocuments ||
            insideField)
        {
            gun.SetParent(
                metalPart2.transform.parent,
                true
            );
        }

        // =================================
        // 2. POSITION COMPLETE GUN
        // =================================

        gun.position = metalPart2.transform.position;
        gun.rotation = metalPart2.transform.rotation;

        combinedEvidence.SetActive(true);

        // =================================
        // 3. ALIGN INSPECTION FIELD
        // =================================

        Transform field = evidenceField.transform;

        // Automatically attach a standalone field
        // to the completed gun.
        if (field != gun &&
            !field.IsChildOf(gun))
        {
            field.SetParent(gun, false);

            field.localPosition = Vector3.zero;
            field.localRotation = Quaternion.identity;
        }

        evidenceField.gameObject.SetActive(true);

        // =================================
        // 4. PREPARE ONE VISIBLE GUN SPRITE
        // =================================

        SpriteRenderer gunVisual =
            PrepareGunVisual();

        if (gunVisual == null)
        {
            Debug.LogError(
                "FRANCO: Full gun sprite missing! " +
                "Assign a sprite to CombinedEvidence " +
                "or Full Gun Sprite.",
                this
            );

            combinedEvidence.SetActive(false);
            return;
        }

        // =================================
        // 5. PREPARE ONE INSPECTION HITBOX
        // =================================

        if (!ConfigureGunHitbox(gunVisual))
        {
            Debug.LogError(
                "FRANCO: Cannot configure " +
                "completed gun inspection collider.",
                this
            );

            combinedEvidence.SetActive(false);
            return;
        }

        // =================================
        // 6. HIDE THE ORIGINAL THREE PARTS
        // =================================

        // They are no longer needed:
        // the finished gun replaces all three.
        HideOriginalPart(metalPart1);
        HideOriginalPart(metalPart2);
        HideOriginalPart(metalPart3);

        // =================================
        // 7. ACTIVATE EVIDENCE
        // =================================

        evidenceField.RevealEvidence();

        // =================================
        // 8. HIDE FRANCO DOCUMENTS
        // =================================

        HideFrancoDocuments();

        IsAssembled = true;

        Physics2D.SyncTransforms();

        Debug.Log(
            "FRANCO: Assembly completed! " +
            "Three parts replaced with " +
            "ONE full gun image and ONE collider.",
            this
        );
    }

    // =====================================
    // CREATE / FIND FULL GUN VISUAL
    // =====================================

    private SpriteRenderer PrepareGunVisual()
    {
        SpriteRenderer fieldRenderer =
            evidenceField.GetComponent<SpriteRenderer>();

        SpriteRenderer gunRenderer = null;

        // First preference:
        // SpriteRenderer on CombinedEvidence itself.
        SpriteRenderer rootRenderer =
            combinedEvidence.GetComponent<SpriteRenderer>();

        if (rootRenderer != null &&
            rootRenderer != fieldRenderer &&
            rootRenderer.sprite != null)
        {
            gunRenderer = rootRenderer;
        }

        // Second preference:
        // Existing separate visual child.
        if (gunRenderer == null)
        {
            SpriteRenderer[] renderers =
                combinedEvidence.GetComponentsInChildren
                    <SpriteRenderer>(true);

            foreach (SpriteRenderer sr in renderers)
            {
                if (sr == null ||
                    sr == fieldRenderer ||
                    sr.sprite == null)
                    continue;

                gunRenderer = sr;
                break;
            }
        }

        // Third preference:
        // Generate a separate visual automatically
        // using Full Gun Sprite, or the sprite
        // already assigned to EvidenceField.
        if (gunRenderer == null)
        {
            Sprite sourceSprite = fullGunSprite;

            if (sourceSprite == null &&
                fieldRenderer != null)
            {
                sourceSprite = fieldRenderer.sprite;
            }

            if (sourceSprite == null)
                return null;

            GameObject visualObject =
                new GameObject("CompletedGunVisual");

            visualObject.transform.SetParent(
                evidenceField.transform,
                false
            );

            SpriteRenderer newRenderer =
                visualObject.AddComponent<SpriteRenderer>();

            newRenderer.sprite = sourceSprite;

            if (fieldRenderer != null)
            {
                newRenderer.sortingLayerID =
                    fieldRenderer.sortingLayerID;

                newRenderer.sortingOrder =
                    fieldRenderer.sortingOrder;

                newRenderer.flipX = fieldRenderer.flipX;
                newRenderer.flipY = fieldRenderer.flipY;

                newRenderer.maskInteraction =
                    fieldRenderer.maskInteraction;
            }

            gunRenderer = newRenderer;
        }

        // Explicit full gun sprite takes priority
        // over an existing placeholder.
        if (fullGunSprite != null)
            gunRenderer.sprite = fullGunSprite;

        // Make sure only the chosen visual
        // is visible inside CombinedEvidence.
        SpriteRenderer[] allRenderers =
            combinedEvidence.GetComponentsInChildren
                <SpriteRenderer>(true);

        foreach (SpriteRenderer sr in allRenderers)
        {
            if (sr == null || sr == fieldRenderer)
                continue;

            sr.enabled = sr == gunRenderer;
        }

        gunRenderer.gameObject.SetActive(true);
        gunRenderer.enabled = true;

        // Force the actual gun image to be visible.
        Color color = gunRenderer.color;
        color.a = 1f;
        gunRenderer.color = color;

        return gunRenderer;
    }

    // =====================================
    // CONFIGURE SINGLE GUN COLLIDER
    // =====================================

    private bool ConfigureGunHitbox(
        SpriteRenderer gunRenderer)
    {
        if (gunRenderer == null ||
            gunRenderer.sprite == null)
            return false;

        BoxCollider2D gunHitbox =
            evidenceField.GetComponent<BoxCollider2D>();

        SpriteRenderer fieldRenderer =
            evidenceField.GetComponent<SpriteRenderer>();

        if (gunHitbox == null ||
            fieldRenderer == null)
            return false;

        // Disable every other completed gun collider.
        // InspectionField keeps the ONLY active one.
        Collider2D[] colliders =
            combinedEvidence.GetComponentsInChildren
                <Collider2D>(true);

        foreach (Collider2D col in colliders)
        {
            if (col != null && col != gunHitbox)
                col.enabled = false;
        }

        // =================================
        // CALCULATE FULL GUN BOUNDS
        // =================================

        Bounds bounds = gunRenderer.sprite.bounds;

        Vector3 min = bounds.min;
        Vector3 max = bounds.max;

        Vector3[] corners =
        {
            new Vector3(min.x, min.y, 0f),
            new Vector3(min.x, max.y, 0f),
            new Vector3(max.x, min.y, 0f),
            new Vector3(max.x, max.y, 0f)
        };

        Vector2 localMin = new Vector2(
            float.PositiveInfinity,
            float.PositiveInfinity
        );

        Vector2 localMax = new Vector2(
            float.NegativeInfinity,
            float.NegativeInfinity
        );

        foreach (Vector3 corner in corners)
        {
            Vector3 worldPoint =
                gunRenderer.transform.TransformPoint(
                    corner
                );

            Vector3 localPoint =
                evidenceField.transform.InverseTransformPoint(
                    worldPoint
                );

            localMin = Vector2.Min(
                localMin,
                localPoint
            );

            localMax = Vector2.Max(
                localMax,
                localPoint
            );
        }

        // Center the hitbox on the gun artwork.
        gunHitbox.offset =
            (localMin + localMax) * 0.5f;

        Vector2 size = localMax - localMin;

        gunHitbox.size = new Vector2(
            Mathf.Max(
                0.01f,
                size.x + colliderPadding * 2f
            ),
            Mathf.Max(
                0.01f,
                size.y + colliderPadding * 2f
            )
        );

        // =================================
        // RELIABLE INSPECTION RAYCAST
        // =================================

        // The InspectionField SpriteRenderer is
        // transparent, but it determines the
        // field collider's sorting priority.
        fieldRenderer.sortingLayerID =
            gunRenderer.sortingLayerID;

        fieldRenderer.sortingOrder = Mathf.Clamp(
            gunRenderer.sortingOrder + 1,
            -32768,
            32767
        );

        // Keep the inspection overlay invisible
        // until InspectController selects it.
        evidenceField.SetHighlight(false);

        gunHitbox.enabled = true;

        Debug.Log(
            "FRANCO: One gun hitbox ready. Size: " +
            gunHitbox.size,
            this
        );

        return true;
    }

    // =====================================
    // HIDE ORIGINAL PARTS COMPLETELY
    // =====================================

    private void HideOriginalPart(
        DraggableItemCargo item)
    {
        if (item == null)
            return;

        item.canBeDragged = false;

        // Removes ALL original visual and
        // collider interactions at once.
        item.gameObject.SetActive(false);
    }

    // =====================================
    // HIDE FRANCO DOCUMENTS
    // =====================================

    public void HideFrancoDocuments()
    {
        documentsHidden = true;
        ApplyDocumentVisibility();
    }

    private void LateUpdate()
    {
        if (documentsHidden)
            ApplyDocumentVisibility();
    }

    private void ApplyDocumentVisibility()
    {
        if (francoDocsRoot != null &&
            francoDocsRoot.activeSelf)
        {
            francoDocsRoot.SetActive(false);
        }

        if (additionalDocuments == null)
            return;

        foreach (GameObject document
            in additionalDocuments)
        {
            if (document != null &&
                document.activeSelf)
            {
                document.SetActive(false);
            }
        }
    }
}
