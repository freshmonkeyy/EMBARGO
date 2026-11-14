
using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(200)]
public class LanceArrival : MonoBehaviour
{
    [Header("Character References")]
    public Transform lance;
    public Transform lanceStart;
    public Transform handPoint;

    [Header("Document References")]
    public GameObject lanceDocs;
    public Transform passport;
    public Transform visa;

    [Header("Top View Visuals")]
    public GameObject passportTopVisual;
    public GameObject visaTopVisual;

    [Header("Arrival Settings")]
    public bool playOnStart = true;
    public float arrivalDuration = 2f;
    public float documentDelay = 0.4f;

    [Header("Document Throw Settings")]
    public float throwDuration = 0.5f;
    public float secondDocumentDelay = 0.15f;
    public float passportArcHeight = 0.5f;
    public float visaArcHeight = 0.35f;
    public float throwStartAngle = 12f;

    [Header("Pixel Settings")]
    public int pixelsPerUnit = 16;

    private Vector3 lanceFinalPosition;
    private Vector3 passportFinalPosition;
    private Vector3 visaFinalPosition;

    private Quaternion passportFinalRotation;
    private Quaternion visaFinalRotation;

    private DraggableItem passportDrag;
    private DraggableItem visaDrag;

    private bool hasStarted;

    void Start()
    {
        if (lance == null ||
            lanceStart == null ||
            handPoint == null ||
            lanceDocs == null ||
            passport == null ||
            visa == null)
        {
            Debug.LogError(
                "LanceArrival is missing Inspector references",
                this
            );

            enabled = false;
            return;
        }

        // Save the positions set in Edit Mode
        lanceFinalPosition = lance.position;

        // Keep the document group active
        lanceDocs.SetActive(true);

        passportFinalPosition = passport.position;
        visaFinalPosition = visa.position;

        passportFinalRotation = passport.rotation;
        visaFinalRotation = visa.rotation;

        // Find the existing drag components
        passportDrag = passport.GetComponent<DraggableItem>();
        visaDrag = visa.GetComponent<DraggableItem>();

        // Prevent dragging during the arrival sequence
        if (passportDrag != null)
            passportDrag.enabled = false;

        if (visaDrag != null)
            visaDrag.enabled = false;

        // Hide both documents before they are thrown
        passport.gameObject.SetActive(false);
        visa.gameObject.SetActive(false);

        // Move Lance to the left-side starting marker
        lance.position = SnapToPixel(lanceStart.position);

        if (playOnStart)
            BeginArrival();
    }

    public void BeginArrival()
    {
        if (hasStarted || !enabled)
            return;

        hasStarted = true;
        StartCoroutine(ArrivalSequence());
    }

    private IEnumerator ArrivalSequence()
    {
        // Move Lance toward the booth window
        Vector3 start = lance.position;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, arrivalDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            lance.position = SnapToPixel(
                Vector3.Lerp(start, lanceFinalPosition, eased)
            );

            yield return null;
        }

        lance.position = lanceFinalPosition;

        // Pause before Lance hands over his documents
        yield return new WaitForSeconds(documentDelay);

        // Throw the passport first
        yield return StartCoroutine(
            ThrowDocument(
                passport,
                passportFinalPosition,
                passportFinalRotation,
                passportArcHeight,
                passportTopVisual
            )
        );

        if (passportDrag != null)
            passportDrag.enabled = true;

        yield return new WaitForSeconds(secondDocumentDelay);

        // Throw the visa second
        yield return StartCoroutine(
            ThrowDocument(
                visa,
                visaFinalPosition,
                visaFinalRotation,
                visaArcHeight,
                visaTopVisual
            )
        );

        if (visaDrag != null)
            visaDrag.enabled = true;

        Debug.Log("Lance has handed over his documents");
    }

    private IEnumerator ThrowDocument(
        Transform document,
        Vector3 target,
        Quaternion targetRotation,
        float arcHeight,
        GameObject topVisual)
    {
        // Start from Lance's hand
        Vector3 start = handPoint.position;

        // Keep the document on its original rendering plane
        start.z = target.z;

        Quaternion startRotation =
            Quaternion.Euler(0f, 0f, throwStartAngle);

        document.position = SnapToPixel(start);
        document.rotation = startRotation;

        // Reveal the document and its existing masked visual
        document.gameObject.SetActive(true);

        if (topVisual != null)
            topVisual.SetActive(true);

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, throwDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // Move toward the document's original desk position
            Vector3 position = Vector3.Lerp(start, target, t);

            // Add a small curved throwing motion
            position.y += 4f * arcHeight * t * (1f - t);

            document.position = SnapToPixel(position);

            // Rotate the document toward its landing angle
            document.rotation = Quaternion.Lerp(
                startRotation,
                targetRotation,
                t
            );

            yield return null;
        }

        // Finish exactly at the assigned landing position
        document.position = target;
        document.rotation = targetRotation;
    }

    private Vector3 SnapToPixel(Vector3 position)
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);

        position.x = Mathf.Round(position.x * ppu) / ppu;
        position.y = Mathf.Round(position.y * ppu) / ppu;

        return position;
    }
}
