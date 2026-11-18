
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(300)]
public class AyuDeleteDeparture : MonoBehaviour
{
    [Header("Ayu Character")]
    public Transform ayuCharacter;

    [Header("Sedan")]
    public GameObject sedanObject;
    public bool moveSedanWithAyu = true;

    [Header("Left Departure")]
    public Transform leftTarget;
    public float moveDuration = 1.5f;
    public int pixelsPerUnit = 16;

    [Header("Documents To Hide First")]
    public GameObject ayuDocsRoot;
    public GameObject[] additionalDocuments;

    [Header("Objects To Hide After Departure")]
    public GameObject cameraOnTable;
    public GameObject[] additionalExitObjects;

    [Header("Radio Warning")]
    public DialogueManager dialogueManager;
    public DialogueLine[] radioDialogue;

    // NEW - Warning Finished Event
    public UnityEvent onWarningFinished = new UnityEvent();

    [Header("After Departure")]
    public UnityEvent onDepartureFinished;

    public bool IsRunning { get; private set; }

    private bool documentsHidden;
    private bool departureStarted;

    private void OnEnable()
    {
        IsRunning = false;
        documentsHidden = false;
        departureStarted = false;
    }

    // =====================================
    // KEEP DOCUMENTS HIDDEN
    // =====================================

    private void LateUpdate()
    {
        if (documentsHidden)
        {
            ApplyDocumentVisibility();
        }
    }

    // =====================================
    // HIDE DOCUMENTS IMMEDIATELY
    // =====================================

    public void HideDocuments()
    {
        bool hasReference = ayuDocsRoot != null;

        if (additionalDocuments != null)
        {
            foreach (GameObject document
                in additionalDocuments)
            {
                if (document != null)
                {
                    hasReference = true;
                    break;
                }
            }
        }

        if (!hasReference)
        {
            Debug.LogError(
                "AyuDeleteDeparture: " +
                "No documents assigned! " +
                "Assign AyuDocs in Inspector.",
                this
            );

            return;
        }

        documentsHidden = true;

        ApplyDocumentVisibility();

        Debug.Log(
            "Ayu: Documents hidden after DELETE ALL.",
            this
        );
    }

    private void ApplyDocumentVisibility()
    {
        if (ayuDocsRoot != null &&
            ayuDocsRoot.activeSelf)
        {
            ayuDocsRoot.SetActive(false);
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

    // =====================================
    // BEGIN DEPARTURE
    // =====================================

    public void BeginDeparture()
    {
        if (departureStarted || !isActiveAndEnabled)
            return;

        departureStarted = true;

        StartCoroutine(DepartureSequence());
    }

    private IEnumerator DepartureSequence()
    {
        IsRunning = true;

        // Move Ayu and optionally Sedan to Left.
        yield return StartCoroutine(
            MoveToLeft()
        );

        // When movement ends, hide ALL
        // required objects before radio dialogue.
        HideExitObjects();

        // Bird's Eye radio warning.

        if (dialogueManager != null &&
            radioDialogue != null &&
            radioDialogue.Length > 0)
        {
            // BIRD'S EYE: Radio sound once per line.
            DialogueVoiceSFX.Instance?.BeginBirdsEye();

            yield return StartCoroutine(
                dialogueManager.PlayDialogue(radioDialogue)
            );

            // Restore normal character typing sound.
            DialogueVoiceSFX.Instance?.EndBirdsEye();
        }


        // NEW - Add warning AFTER radio dialogue finishes.
        onWarningFinished?.Invoke();

        IsRunning = false;
        documentsHidden = false;

        onDepartureFinished?.Invoke();
    }

    // =====================================
    // MOVE TO LEFT
    // =====================================

    private IEnumerator MoveToLeft()
    {
        if (leftTarget == null)
        {
            Debug.LogWarning(
                "AyuDeleteDeparture: Left Target missing.",
                this
            );

            yield break;
        }

        Transform sedanTransform =
            sedanObject != null &&
            moveSedanWithAyu
                ? sedanObject.transform
                : null;

        if (ayuCharacter == null &&
            sedanTransform == null)
        {
            Debug.LogWarning(
                "AyuDeleteDeparture: " +
                "No moving character or sedan assigned.",
                this
            );

            yield break;
        }

        // Check whether Ayu is already
        // a child of the Sedan.
        bool ayuInsideSedan =
            sedanTransform != null &&
            ayuCharacter != null &&
            (ayuCharacter == sedanTransform ||
             ayuCharacter.IsChildOf(sedanTransform));

        Vector3 ayuStart =
            ayuCharacter != null
                ? ayuCharacter.position
                : Vector3.zero;

        Vector3 sedanStart =
            sedanTransform != null
                ? sedanTransform.position
                : Vector3.zero;

        // Preserve previous behavior:
        // Left Target determines Ayu's final X.
        float referenceX =
            ayuCharacter != null
                ? ayuStart.x
                : sedanStart.x;

        float distanceX =
            leftTarget.position.x - referenceX;

        float elapsed = 0f;

        float duration =
            Mathf.Max(0.01f, moveDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            Vector3 offset = new Vector3(
                distanceX * t,
                0f,
                0f
            );

            // Move Sedan if enabled.
            if (sedanTransform != null)
            {
                sedanTransform.position =
                    SnapToPixel(
                        sedanStart + offset
                    );
            }

            // Move Ayu separately only when
            // she is NOT already inside Sedan.
            if (ayuCharacter != null &&
                !ayuInsideSedan)
            {
                ayuCharacter.position =
                    SnapToPixel(
                        ayuStart + offset
                    );
            }

            yield return null;
        }

        Vector3 finalOffset = new Vector3(
            distanceX,
            0f,
            0f
        );

        if (sedanTransform != null)
        {
            sedanTransform.position =
                SnapToPixel(
                    sedanStart + finalOffset
                );
        }

        if (ayuCharacter != null &&
            !ayuInsideSedan)
        {
            ayuCharacter.position =
                SnapToPixel(
                    ayuStart + finalOffset
                );
        }
    }

    // =====================================
    // HIDE AFTER DEPARTURE ANIMATION
    // =====================================

    private void HideExitObjects()
    {
        // Hide camera on the table.
        if (cameraOnTable != null)
        {
            cameraOnTable.SetActive(false);
        }
        else
        {
            Debug.LogWarning(
                "AyuDeleteDeparture: " +
                "Camera On Table is not assigned.",
                this
            );
        }

        // Hide Sedan.
        if (sedanObject != null)
        {
            sedanObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning(
                "AyuDeleteDeparture: " +
                "Sedan Object is not assigned.",
                this
            );
        }

        // Hide Ayu herself.
        if (ayuCharacter != null)
        {
            ayuCharacter.gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning(
                "AyuDeleteDeparture: " +
                "Ayu Character is not assigned.",
                this
            );
        }

        // Hide optional additional objects.
        if (additionalExitObjects != null)
        {
            foreach (GameObject obj
                in additionalExitObjects)
            {
                if (obj != null)
                {
                    obj.SetActive(false);
                }
            }
        }

        Debug.Log(
            "Ayu: Departure finished. " +
            "Ayu, Sedan and camera hidden.",
            this
        );
    }

    // =====================================
    // PIXEL SNAP
    // =====================================

    private Vector3 SnapToPixel(Vector3 position)
    {
        float ppu =
            Mathf.Max(1, pixelsPerUnit);

        position.x =
            Mathf.Round(position.x * ppu) / ppu;

        position.y =
            Mathf.Round(position.y * ppu) / ppu;

        return position;
    }

    // =====================================
    // RESET
    // =====================================

    public void ResetDeparture()
    {
        StopAllCoroutines();

        IsRunning = false;
        documentsHidden = false;
        departureStarted = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        IsRunning = false;
        documentsHidden = false;
        departureStarted = false;
    }
}
