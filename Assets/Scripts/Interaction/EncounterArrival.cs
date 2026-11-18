
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

[DefaultExecutionOrder(200)]
public class EncounterArrival : MonoBehaviour
{
    [Header("Character References")]
    [FormerlySerializedAs("lance")]
    public Transform character;

    [FormerlySerializedAs("lanceStart")]
    public Transform startPoint;

    public Transform handPoint;

    [Header("Document References")]
    [FormerlySerializedAs("lanceDocs")]
    public GameObject documentGroup;

    [FormerlySerializedAs("passport")]
    public Transform firstDocument;

    [FormerlySerializedAs("visa")]
    public Transform secondDocument;

    [Header("Optional Third Document")]
    public Transform thirdDocument;

    [Header("Top View Visuals")]
    [FormerlySerializedAs("passportTopVisual")]
    public GameObject firstTopViewVisual;

    [FormerlySerializedAs("visaTopVisual")]
    public GameObject secondTopViewVisual;

    public GameObject thirdTopViewVisual;

    [Header("Window and Table")]
    public SpriteRenderer windowForeground;
    public SpriteRenderer tableRenderer;

    public int normalTableOrder = 2;
    public int animationTableOrder = 31;

    [Range(0f, 1f)]
    public float frontAtThrowProgress = 0.3f;

    public float deskBoundaryY = 0f;

    [Header("Arrival Settings")]
    public bool playOnStart = true;
    public float arrivalDuration = 2f;
    public float documentDelay = 0.4f;

    [Header("Opening Dialogue")]
    public DialogueManager dialogueManager;
    public DialogueLine[] openingDialogue;

    [Header("Dark Tone Reveal")]
    [Range(0f, 1f)]
    public float startingBrightness = 0.25f;

    [Range(0f, 1f)]
    public float revealStartProgress = 0.15f;

    [Range(0f, 1f)]
    public float revealEndProgress = 0.95f;

    [Header("Document Throw Settings")]
    public float throwDuration = 0.65f;
    public float secondDocumentDelay = 0.15f;
    public float thirdDocumentDelay = 0.15f;

    [FormerlySerializedAs("passportArcHeight")]
    public float firstArcHeight = 0.8f;

    [FormerlySerializedAs("visaArcHeight")]
    public float secondArcHeight = 0.7f;

    public float thirdArcHeight = 0.7f;
    public float throwStartAngle = 12f;

    [Header("Pixel Settings")]
    public int pixelsPerUnit = 16;

    private Vector3 characterFinalPosition;

    private Vector3 firstFinalPosition;
    private Vector3 secondFinalPosition;
    private Vector3 thirdFinalPosition;

    private Quaternion firstFinalRotation;
    private Quaternion secondFinalRotation;
    private Quaternion thirdFinalRotation;

    private DraggableItem firstDrag;
    private DraggableItem secondDrag;
    private DraggableItem thirdDrag;

    private SpriteRenderer[] characterRenderers;
    private Color[] originalCharacterColors;

    private bool hasStarted;
    private bool interactionsLocked;

    public bool IsRunning { get; private set; }

    private class DocumentInteractionState
    {
        public Collider2D[] colliders;
        public bool[] colliderStates;

        public InspectionField[] fields;
        public bool[] fieldStates;
    }

    private DocumentInteractionState firstLock;
    private DocumentInteractionState secondLock;
    private DocumentInteractionState thirdLock;

    // =====================================
    // START
    // =====================================

    private void Start()
    {
        if (character == null ||
            startPoint == null ||
            handPoint == null ||
            documentGroup == null ||
            firstDocument == null ||
            secondDocument == null ||
            windowForeground == null ||
            tableRenderer == null ||
            firstTopViewVisual == null ||
            secondTopViewVisual == null ||
            (thirdDocument != null &&
             thirdTopViewVisual == null))
        {
            Debug.LogError(
                "EncounterArrival is missing Inspector references.",
                this
            );

            enabled = false;
            return;
        }

        characterRenderers =
            character.GetComponentsInChildren<SpriteRenderer>(true);

        originalCharacterColors =
            new Color[characterRenderers.Length];

        for (int i = 0; i < characterRenderers.Length; i++)
        {
            originalCharacterColors[i] =
                characterRenderers[i].color;
        }

        characterFinalPosition = character.position;

        documentGroup.SetActive(true);

        firstFinalPosition = firstDocument.position;
        secondFinalPosition = secondDocument.position;

        firstFinalRotation = firstDocument.rotation;
        secondFinalRotation = secondDocument.rotation;

        firstDrag =
            firstDocument.GetComponent<DraggableItem>();

        secondDrag =
            secondDocument.GetComponent<DraggableItem>();

        if (thirdDocument != null)
        {
            thirdFinalPosition = thirdDocument.position;
            thirdFinalRotation = thirdDocument.rotation;

            thirdDrag =
                thirdDocument.GetComponent<DraggableItem>();
        }

        if (firstDrag != null)
            firstDrag.enabled = false;

        if (secondDrag != null)
            secondDrag.enabled = false;

        if (thirdDrag != null)
            thirdDrag.enabled = false;

        firstLock = LockDocument(firstDocument);
        secondLock = LockDocument(secondDocument);

        if (thirdDocument != null)
            thirdLock = LockDocument(thirdDocument);

        interactionsLocked = true;

        firstDocument.gameObject.SetActive(false);
        secondDocument.gameObject.SetActive(false);

        if (thirdDocument != null)
            thirdDocument.gameObject.SetActive(false);

        SetTableOrder(normalTableOrder);

        character.position =
            SnapToPixel(startPoint.position);

        ApplyDarkTone(0f);

        if (playOnStart)
            BeginArrival();
    }

    // =====================================
    // KEEP INTERACTIONS LOCKED
    // =====================================

    private void LateUpdate()
    {
        if (!interactionsLocked)
            return;

        if (firstDrag != null)
            firstDrag.enabled = false;

        if (secondDrag != null)
            secondDrag.enabled = false;

        if (thirdDrag != null)
            thirdDrag.enabled = false;

        EnforceDocumentLock(firstLock);
        EnforceDocumentLock(secondLock);
        EnforceDocumentLock(thirdLock);
    }

    // =====================================
    // BEGIN ARRIVAL
    // =====================================

    public void BeginArrival()
    {
        if (hasStarted || !enabled)
            return;

        hasStarted = true;
        IsRunning = true;

        StartCoroutine(ArrivalSequence());
    }

    // =====================================
    // ARRIVAL SEQUENCE
    // =====================================

    private IEnumerator ArrivalSequence()
    {
        Vector3 start = character.position;

        float elapsed = 0f;
        float duration =
            Mathf.Max(0.01f, arrivalDuration);

        // =================================
        // CHARACTER ARRIVAL
        // =================================

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            float eased =
                Mathf.SmoothStep(0f, 1f, t);

            character.position = SnapToPixel(
                Vector3.Lerp(
                    start,
                    characterFinalPosition,
                    eased
                )
            );

            ApplyDarkTone(t);

            yield return null;
        }

        character.position = characterFinalPosition;
        ApplyDarkTone(1f);

        // =================================
        // OPENING DIALOGUE
        // =================================

        if (dialogueManager != null &&
            openingDialogue != null &&
            openingDialogue.Length > 0)
        {
            yield return StartCoroutine(
                dialogueManager.PlayDialogue(
                    openingDialogue
                )
            );
        }
        else
        {
            Debug.LogWarning(
                "Opening dialogue is not configured.",
                this
            );
        }

        yield return new WaitForSeconds(documentDelay);

        // Raise table during handover.
        SetTableOrder(animationTableOrder);

        // =================================
        // FIRST DOCUMENT
        // =================================

        yield return StartCoroutine(
            ThrowDocument(
                firstDocument,
                firstTopViewVisual,
                firstFinalPosition,
                firstFinalRotation,
                firstArcHeight
            )
        );

        yield return new WaitForSeconds(
            secondDocumentDelay
        );

        // =================================
        // SECOND DOCUMENT
        // =================================

        yield return StartCoroutine(
            ThrowDocument(
                secondDocument,
                secondTopViewVisual,
                secondFinalPosition,
                secondFinalRotation,
                secondArcHeight
            )
        );

        // =================================
        // OPTIONAL THIRD DOCUMENT
        // =================================

        if (thirdDocument != null)
        {
            yield return new WaitForSeconds(
                thirdDocumentDelay
            );

            yield return StartCoroutine(
                ThrowDocument(
                    thirdDocument,
                    thirdTopViewVisual,
                    thirdFinalPosition,
                    thirdFinalRotation,
                    thirdArcHeight
                )
            );
        }

        // =================================
        // FINISH HANDOVER
        // =================================

        SetTableOrder(normalTableOrder);

        UnlockDocument(firstLock);
        UnlockDocument(secondLock);
        UnlockDocument(thirdLock);

        if (firstDrag != null)
            firstDrag.enabled = true;

        if (secondDrag != null)
            secondDrag.enabled = true;

        if (thirdDrag != null)
            thirdDrag.enabled = true;

        interactionsLocked = false;

        EncounterInteraction interaction =
            character.GetComponent<EncounterInteraction>();

        if (interaction != null)
            interaction.UnlockInteraction();

        IsRunning = false;

        Debug.Log(
            "EncounterArrival: All documents handed over.",
            this
        );
    }

    // =====================================
    // DARK TONE REVEAL
    // =====================================

    private void ApplyDarkTone(float arrivalProgress)
    {
        if (characterRenderers == null)
            return;

        float reveal = Mathf.InverseLerp(
            revealStartProgress,
            Mathf.Max(
                revealStartProgress + 0.01f,
                revealEndProgress
            ),
            arrivalProgress
        );

        reveal = Mathf.SmoothStep(
            0f,
            1f,
            reveal
        );

        if (arrivalProgress >= 1f)
            reveal = 1f;

        for (int i = 0; i < characterRenderers.Length; i++)
        {
            if (characterRenderers[i] == null)
                continue;

            Color original =
                originalCharacterColors[i];

            Color dark = new Color(
                original.r * startingBrightness,
                original.g * startingBrightness,
                original.b * startingBrightness,
                original.a
            );

            characterRenderers[i].color =
                Color.Lerp(dark, original, reveal);
        }
    }

    // =====================================
    // DOCUMENT THROW ANIMATION
    // =====================================

    private IEnumerator ThrowDocument(
        Transform document,
        GameObject topVisual,
        Vector3 target,
        Quaternion targetRotation,
        float arcHeight)
    {
        // REAL DOCUMENT SPRITE RENDERER.
        SpriteRenderer mainRenderer =
            document.GetComponent<SpriteRenderer>();

        // EXISTING TOP VIEW VISUAL.
        SpriteRenderer topRenderer =
            topVisual.GetComponent<SpriteRenderer>();

        if (mainRenderer == null ||
            topRenderer == null)
        {
            Debug.LogError(
                "Document SpriteRenderer is missing.",
                document
            );

            yield break;
        }

        // Save BOTH original sorting orders.
        int originalMainOrder =
            mainRenderer.sortingOrder;

        int originalTopOrder =
            topRenderer.sortingOrder;

        // =================================
        // POSITION AT CHARACTER HAND
        // =================================

        Vector3 start = handPoint.position;
        start.z = target.z;

        Quaternion startRotation =
            Quaternion.Euler(
                0f,
                0f,
                throwStartAngle
            );

        document.position = SnapToPixel(start);
        document.rotation = startRotation;

        document.gameObject.SetActive(true);

        // Existing visual behavior:
        // Main sprite becomes visible
        // once it reaches the desk.
        mainRenderer.enabled = false;

        topVisual.SetActive(true);
        topRenderer.enabled = true;

        // =================================
        // INITIAL SORTING ORDER
        // BEHIND WINDOW / TABLE
        // =================================

        int backOrder = Mathf.Min(
            windowForeground.sortingOrder,
            tableRenderer.sortingOrder
        ) - 1;

        // NEW:
        // Apply to the actual document,
        // not only its TopViewVisual.
        mainRenderer.sortingOrder = backOrder;
        topRenderer.sortingOrder = backOrder;

        float elapsed = 0f;

        float duration =
            Mathf.Max(0.01f, throwDuration);

        bool movedToFront = false;
        bool mainVisible = false;

        // =================================
        // DOCUMENT MOVEMENT
        // =================================

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            Vector3 position = Vector3.Lerp(
                start,
                target,
                t
            );

            position.y +=
                4f * arcHeight * t * (1f - t);

            document.position =
                SnapToPixel(position);

            document.rotation = Quaternion.Lerp(
                startRotation,
                targetRotation,
                t
            );

            // =================================
            // MOVE DOCUMENT TO FRONT
            // =================================

            if (!movedToFront &&
                t >= frontAtThrowProgress)
            {
                int frontOrder = Mathf.Max(
                    windowForeground.sortingOrder,
                    tableRenderer.sortingOrder
                ) + 1;

                // NEW:
                // Actual Passport/Visa/CargoDec
                // SpriteRenderer changes order too.
                mainRenderer.sortingOrder =
                    frontOrder;

                // Keep TopVisual synchronized.
                topRenderer.sortingOrder =
                    frontOrder;

                movedToFront = true;

                Debug.Log(
                    "ARRIVAL: " + document.name +
                    " moved to front. Order: " +
                    frontOrder,
                    this
                );
            }

            // =================================
            // REVEAL DOCUMENT AT DESK
            // =================================

            if (!mainVisible &&
                IsEnteringDesk(mainRenderer))
            {
                mainRenderer.enabled = true;

                mainVisible = true;
            }

            yield return null;
        }

        // =================================
        // DOCUMENT REACHES TABLE
        // =================================

        document.position = target;
        document.rotation = targetRotation;

        mainRenderer.enabled = true;

        // =================================
        // RESTORE ORIGINAL SORTING ORDER
        // =================================

        mainRenderer.sortingOrder =
            originalMainOrder;

        topRenderer.sortingOrder =
            originalTopOrder;

        // Preserve TopVisual for Sprite Mask.
        topVisual.SetActive(true);

        Debug.Log(
            "ARRIVAL: " + document.name +
            " landed. Original Sorting Order restored.",
            this
        );
    }

    // =====================================
    // DOCUMENT INTERACTION LOCK
    // =====================================

    private DocumentInteractionState LockDocument(
        Transform document)
    {
        DocumentInteractionState state =
            new DocumentInteractionState();

        state.colliders =
            document.GetComponentsInChildren<
                Collider2D>(true);

        state.colliderStates =
            new bool[state.colliders.Length];

        for (int i = 0;
             i < state.colliders.Length;
             i++)
        {
            state.colliderStates[i] =
                state.colliders[i].enabled;

            state.colliders[i].enabled = false;
        }

        state.fields =
            document.GetComponentsInChildren<
                InspectionField>(true);

        state.fieldStates =
            new bool[state.fields.Length];

        for (int i = 0;
             i < state.fields.Length;
             i++)
        {
            state.fieldStates[i] =
                state.fields[i].enabled;

            state.fields[i].enabled = false;
        }

        return state;
    }

    // =====================================
    // ENFORCE DOCUMENT LOCK
    // =====================================

    private void EnforceDocumentLock(
        DocumentInteractionState state)
    {
        if (state == null)
            return;

        foreach (Collider2D collider
            in state.colliders)
        {
            if (collider != null)
                collider.enabled = false;
        }

        foreach (InspectionField field
            in state.fields)
        {
            if (field != null)
                field.enabled = false;
        }
    }

    // =====================================
    // UNLOCK DOCUMENT
    // =====================================

    private void UnlockDocument(
        DocumentInteractionState state)
    {
        if (state == null)
            return;

        // Restore inspection fields.
        for (int i = 0;
             i < state.fields.Length;
             i++)
        {
            if (state.fields[i] != null)
            {
                state.fields[i].enabled =
                    state.fieldStates[i];
            }
        }

        // Restore collider states.
        for (int i = 0;
             i < state.colliders.Length;
             i++)
        {
            Collider2D collider =
                state.colliders[i];

            if (collider == null)
                continue;

            bool shouldEnable =
                state.colliderStates[i];

            InspectionField field =
                collider.GetComponent<InspectionField>();

            // Keep undiscovered evidence disabled.
            if (field != null &&
                field.role == FieldRole.Evidence &&
                !field.evidenceFound)
            {
                shouldEnable = false;
            }

            collider.enabled = shouldEnable;
        }
    }

    // =====================================
    // DESK POSITION CHECK
    // =====================================

    private bool IsEnteringDesk(
        SpriteRenderer renderer)
    {
        if (renderer.sprite == null)
            return true;

        Bounds bounds =
            renderer.sprite.bounds;

        Vector3 min = bounds.min;
        Vector3 max = bounds.max;

        float bottom = Mathf.Min(
            renderer.transform.TransformPoint(
                new Vector3(min.x, min.y, 0f)
            ).y,

            renderer.transform.TransformPoint(
                new Vector3(min.x, max.y, 0f)
            ).y,

            renderer.transform.TransformPoint(
                new Vector3(max.x, min.y, 0f)
            ).y,

            renderer.transform.TransformPoint(
                new Vector3(max.x, max.y, 0f)
            ).y
        );

        return bottom <= deskBoundaryY;
    }

    // =====================================
    // TABLE SORTING ORDER
    // =====================================

    private void SetTableOrder(int order)
    {
        if (tableRenderer != null)
            tableRenderer.sortingOrder = order;
    }

    // =====================================
    // PIXEL SNAP
    // =====================================

    private Vector3 SnapToPixel(
        Vector3 position)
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
    // ON DISABLE
    // =====================================

    private void OnDisable()
    {
        IsRunning = false;

        SetTableOrder(normalTableOrder);

        if (characterRenderers != null)
        {
            for (int i = 0;
                 i < characterRenderers.Length;
                 i++)
            {
                if (characterRenderers[i] != null)
                {
                    characterRenderers[i].color =
                        originalCharacterColors[i];
                }
            }
        }
    }
}
