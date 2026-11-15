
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

            // Prevent duplicate subscriptions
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

        // Only accept documents inside the window zone
        if (!IsInsideReturnZone(document))
            return;

        // Passport must be stamped before returning documents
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

    private bool IsInsideReturnZone(DraggableItem document)
    {
        if (windowReturnZone == null)
            return false;

        SpriteRenderer renderer =
            document.GetComponent<SpriteRenderer>();

        if (renderer == null)
            return false;

        // Get the document's world-space boundaries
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

        // Calculate how much of the document overlaps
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

        // Accept even when only part of the document
        // has entered the return window
        return
            overlapX >= minimumOverlap.x &&
            overlapY >= minimumOverlap.y;
    }

    private IEnumerator ReturnDocumentAnimation(
        DraggableItem document)
    {
        // Lock dragging during the return animation
        document.enabled = false;

        // Change sorting order when returning the document
        SpriteRenderer[] renderers =
            document.GetComponentsInChildren<SpriteRenderer>(true);

        foreach (SpriteRenderer renderer in renderers)
        {
            renderer.sortingOrder = returnSortingOrder;
        }

        Transform item = document.transform;

        Vector3 start = item.position;
        Vector3 destination = returnPoint.position;

        // Preserve original depth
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

        // Hide the returned document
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

        // Ready for departure and decision branching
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

    // For reuse when loading a different traveler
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

    // Visualize the valid return zone in Scene View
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
