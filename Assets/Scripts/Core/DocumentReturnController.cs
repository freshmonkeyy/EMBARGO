
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class DocumentReturnController : MonoBehaviour
{
    [Header("Required Documents")]
    public DraggableItem[] documentsToReturn;

    [Header("Passport Stamp Requirement")]
    public StampTarget passportStampTarget;
    public bool requireStampedPassport = true;

    [Header("Return Zone")]
    public Transform windowReturnZone;
    public Vector2 returnZoneSize =
        new Vector2(3f, 1.5f);

    public Vector2 minimumOverlap =
        new Vector2(0.3f, 0.2f);

    // =====================================
    // NEW - REQUIRED OVERLAP PERCENTAGE
    // =====================================

    [Header("Required Document Overlap")]
    [Range(0f, 1f)]
    public float requiredDocumentOverlap = 0.45f;

    public bool logOverlapPercentage = true;

    [Header("Return Animation")]
    public Transform returnPoint;
    public float returnDuration = 0.45f;
    public int pixelsPerUnit = 16;
    public int returnSortingOrder = 31;

    [Header("Existing Systems")]
    public ViewSwitcher viewSwitcher;

    [Header("Encounter Events")]
    public UnityEvent onAllDocumentsReturned =
        new UnityEvent();

    public bool IsComplete { get; private set; }

    public StampDecision FinalDecision
    {
        get;
        private set;
    } = StampDecision.None;

    private readonly HashSet<DraggableItem> returning =
        new HashSet<DraggableItem>();

    private readonly HashSet<DraggableItem> returned =
        new HashSet<DraggableItem>();

    private void OnEnable()
    {
        if (documentsToReturn == null)
            return;

        foreach (DraggableItem document in documentsToReturn)
        {
            if (document == null)
                continue;

            document.DragReleased -= OnDocumentReleased;
            document.DragReleased += OnDocumentReleased;
        }
    }

    private void OnDisable()
    {
        if (documentsToReturn != null)
        {
            foreach (DraggableItem document in documentsToReturn)
            {
                if (document != null)
                    document.DragReleased -= OnDocumentReleased;
            }
        }

        StopAllCoroutines();

        foreach (DraggableItem document in returning)
        {
            if (document != null &&
                document.gameObject.activeInHierarchy)
            {
                document.enabled = true;
            }
        }

        returning.Clear();
    }

    private bool CanReturnDocuments()
    {
        if (IsComplete)
            return false;

        if (viewSwitcher != null &&
            (viewSwitcher.IsMoving ||
             viewSwitcher.IsCargo))
        {
            return false;
        }

        if (InspectController.Instance != null &&
            InspectController.Instance.IsActive)
        {
            return false;
        }

        return true;
    }

    private void OnDocumentReleased(DraggableItem document)
    {
        if (!CanReturnDocuments() || document == null)
            return;

        if (!IsRequiredDocument(document))
            return;

        if (returning.Contains(document) ||
            returned.Contains(document))
        {
            return;
        }

        // Check document overlap percentage.
        if (!IsInsideReturnZone(document))
            return;

        if (requireStampedPassport)
        {
            if (passportStampTarget == null ||
                passportStampTarget.Decision ==
                StampDecision.None)
            {
                Debug.Log(
                    "Return denied: Stamp the Passport first.",
                    this
                );

                return;
            }
        }

        if (returnPoint == null)
        {
            Debug.LogWarning(
                "Document Return Point is missing.",
                this
            );

            return;
        }

        returning.Add(document);

        StartCoroutine(
            ReturnDocumentAnimation(document)
        );
    }

    private bool IsRequiredDocument(DraggableItem document)
    {
        if (documentsToReturn == null)
            return false;

        foreach (DraggableItem required in documentsToReturn)
        {
            if (required == document)
                return true;
        }

        return false;
    }

    // =====================================
    // RETURN ZONE + OVERLAP PERCENTAGE
    // =====================================

    private bool IsInsideReturnZone(DraggableItem document)
    {
        if (windowReturnZone == null)
            return false;

        SpriteRenderer renderer =
            document.GetComponent<SpriteRenderer>();

        if (renderer == null)
            return false;

        Bounds documentBounds = renderer.bounds;

        Vector3 zoneCenter =
            windowReturnZone.position;

        float halfWidth =
            returnZoneSize.x * 0.5f;

        float halfHeight =
            returnZoneSize.y * 0.5f;

        float zoneMinX =
            zoneCenter.x - halfWidth;

        float zoneMaxX =
            zoneCenter.x + halfWidth;

        float zoneMinY =
            zoneCenter.y - halfHeight;

        float zoneMaxY =
            zoneCenter.y + halfHeight;

        float overlapX = Mathf.Max(
            0f,
            Mathf.Min(
                documentBounds.max.x,
                zoneMaxX
            ) -
            Mathf.Max(
                documentBounds.min.x,
                zoneMinX
            )
        );

        float overlapY = Mathf.Max(
            0f,
            Mathf.Min(
                documentBounds.max.y,
                zoneMaxY
            ) -
            Mathf.Max(
                documentBounds.min.y,
                zoneMinY
            )
        );

        // Keep existing minimum overlap requirement.
        if (overlapX < minimumOverlap.x ||
            overlapY < minimumOverlap.y)
        {
            return false;
        }

        // =================================
        // NEW - CALCULATE OVERLAP PERCENTAGE
        // =================================

        float documentArea =
            documentBounds.size.x *
            documentBounds.size.y;

        if (documentArea <= 0f)
            return false;

        float overlapArea =
            overlapX * overlapY;

        float overlapPercentage =
            overlapArea / documentArea;

        if (logOverlapPercentage)
        {
            Debug.Log(
                "DOCUMENT RETURN: " + document.name +
                " | Overlap: " +
                (overlapPercentage * 100f).ToString("F1") +
                "%" +
                " | Required: " +
                (requiredDocumentOverlap * 100f).ToString("F1") +
                "%",
                this
            );
        }

        return overlapPercentage >= requiredDocumentOverlap;
    }

    private IEnumerator ReturnDocumentAnimation(
        DraggableItem document)
    {
        document.enabled = false;

        SpriteRenderer[] renderers =
            document.GetComponentsInChildren<SpriteRenderer>(true);

        foreach (SpriteRenderer renderer in renderers)
        {
            renderer.sortingOrder = returnSortingOrder;
        }

        Transform item = document.transform;

        Vector3 start = item.position;
        Vector3 destination = returnPoint.position;

        destination.z = start.z;

        float elapsed = 0f;

        float duration = Mathf.Max(
            0.01f,
            returnDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            float smooth = Mathf.SmoothStep(
                0f,
                1f,
                t
            );

            Vector3 position = Vector3.Lerp(
                start,
                destination,
                smooth
            );

            item.position = SnapToPixel(position);

            yield return null;
        }

        item.position = destination;

        document.gameObject.SetActive(false);

        returning.Remove(document);
        returned.Add(document);

        Debug.Log(
            "Document returned: " + document.gameObject.name,
            this
        );

        CheckEncounterCompletion();
    }

    private void CheckEncounterCompletion()
    {
        if (IsComplete ||
            documentsToReturn == null ||
            documentsToReturn.Length == 0)
        {
            return;
        }

        foreach (DraggableItem document in documentsToReturn)
        {
            if (document == null ||
                !returned.Contains(document))
            {
                return;
            }
        }

        IsComplete = true;

        FinalDecision = passportStampTarget != null
            ? passportStampTarget.Decision
            : StampDecision.None;

        Debug.Log(
            "All documents returned. Final decision: " +
            FinalDecision,
            this
        );

        onAllDocumentsReturned.Invoke();
    }

    private Vector3 SnapToPixel(Vector3 position)
    {
        float ppu = Mathf.Max(
            1,
            pixelsPerUnit
        );

        position.x =
            Mathf.Round(position.x * ppu) / ppu;

        position.y =
            Mathf.Round(position.y * ppu) / ppu;

        return position;
    }

    public void ResetReturnState()
    {
        StopAllCoroutines();

        foreach (DraggableItem document in returning)
        {
            if (document != null &&
                document.gameObject.activeInHierarchy)
            {
                document.enabled = true;
            }
        }

        returning.Clear();
        returned.Clear();

        IsComplete = false;
        FinalDecision = StampDecision.None;
    }

    private void OnDrawGizmosSelected()
    {
        if (windowReturnZone == null)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireCube(
            windowReturnZone.position,
            new Vector3(
                returnZoneSize.x,
                returnZoneSize.y,
                0.01f
            )
        );
    }
}
