
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.Events;

public enum EncounterAnimationParameterType
{
    Bool,
    Trigger
}

[Serializable]
public class EncounterInteractionStep
{
    [Header("Dialogue Before Event")]
    public DialogueLine[] dialogue;

    [Header("Optional Events")]
    [FormerlySerializedAs("smileOnStart")]
    public bool playAnimationOnStart;

    public bool handOverObject;

    [Header("Optional Animation Settings")]
    [Tooltip("Leave empty to use the character's default Animation Parameter.")]
    public string animationParameterOverride = "";

    public EncounterAnimationParameterType animationParameterType =
        EncounterAnimationParameterType.Bool;

    public bool animationBoolValue = true;

    [Header("Dialogue After Handover")]
    public DialogueLine[] afterHandoverDialogue;
}

[RequireComponent(typeof(BoxCollider2D))]
public class EncounterInteraction : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    [Header("Existing Systems")]
    public DialogueManager dialogueManager;
    public ViewSwitcher viewSwitcher;

    [Header("Character Visuals")]
    public SpriteRenderer characterRenderer;
    public Animator characterAnimator;

    [FormerlySerializedAs("smileBoolParameter")]
    public string animationParameter = "IsSmiling";

    [Header("Hover Glow")]
    public Color glowColor =
        new Color(1f, 0.9f, 0.55f, 0.45f);

    [Range(1.01f, 1.3f)]
    public float innerGlowScale = 1.04f;

    [Range(1.01f, 1.4f)]
    public float outerGlowScale = 1.09f;

    [Header("Question Mark Near Mouse")]
    public Canvas pointerCanvas;
    public RectTransform questionMark;
    public Vector2 pointerOffset = new Vector2(18f, 18f);

    [Header("Discrepancy Questioning")]
    public Sprite exclamationMarkSprite;
    public DialogueLine[] discrepancyDialogue;

    [Header("Discrepancy Completion Event")]
    public UnityEvent onDiscrepancyDialogueFinished = new UnityEvent();

    [Header("Interaction Lock")]
    public bool startLocked = false;

    [Header("Dialogue Lock After Decision")]
    public StampTarget passportStampTarget;
    public bool lockDialogueAfterStamp = true;

    [Header("Click Conversations - One Entry Per Click")]
    public EncounterInteractionStep[] conversationSteps;

    [Header("Optional Handover Object")]
    public GameObject handoverObject;
    public Transform handoverStartPoint;
    public Transform handoverLandingPoint;

    public float throwDuration = 0.6f;
    public float throwArcHeight = 0.5f;
    public int pixelsPerUnit = 16;
    public int throwSortingOrder = 31;

    public int ClickCount { get; private set; }
    public bool ObjectGiven { get; private set; }

    private SpriteRenderer innerGlow;
    private SpriteRenderer outerGlow;

    private bool isHovering;
    private bool isTalking;
    private bool unlocked;

    private bool discrepancyReady;
    private bool discrepancyAsked;

    private Image pointerIcon;
    private Sprite originalPointerSprite;

    private readonly HashSet<string> activeBoolParameters =
        new HashSet<string>();

    private static EncounterInteraction activeSpeaker;

    private void Awake()
    {
        if (characterRenderer == null)
            characterRenderer =
                GetComponentInChildren<SpriteRenderer>();

        if (characterAnimator == null)
            characterAnimator =
                GetComponentInChildren<Animator>();

        if (characterRenderer != null)
        {
            innerGlow = CreateGlow(
                "Inner Hover Glow",
                innerGlowScale
            );

            outerGlow = CreateGlow(
                "Outer Hover Glow",
                outerGlowScale
            );
        }
        else
        {
            Debug.LogWarning(
                "EncounterInteraction: Character SpriteRenderer is missing.",
                this
            );
        }

        if (questionMark != null)
        {
            pointerIcon = questionMark.GetComponent<Image>();

            if (pointerIcon != null)
            {
                originalPointerSprite = pointerIcon.sprite;
                pointerIcon.raycastTarget = false;
            }

            questionMark.gameObject.SetActive(false);
        }

        if (handoverObject != null)
            handoverObject.SetActive(false);

        SetGlow(false);
    }

    private void OnEnable()
    {
        ClickCount = 0;
        ObjectGiven = false;

        isHovering = false;
        isTalking = false;
        unlocked = !startLocked;

        discrepancyReady = false;
        discrepancyAsked = false;

        // Reset Bool parameters activated in the previous encounter.
        if (characterAnimator != null)
        {
            foreach (string parameter in activeBoolParameters)
            {
                if (HasAnimatorParameter(
                    parameter,
                    AnimatorControllerParameterType.Bool))
                {
                    characterAnimator.SetBool(parameter, false);
                }
            }
        }

        activeBoolParameters.Clear();

        if (handoverObject != null)
            handoverObject.SetActive(false);

        if (questionMark != null)
            questionMark.gameObject.SetActive(false);

        SetGlow(false);
    }

    public void UnlockInteraction()
    {
        unlocked = true;
    }

    // =====================================
    // HEAD ONLY INTERACTION
    // =====================================

    private bool IsPointerOnHead(Vector2 screenPosition)
    {
        Camera cam = Camera.main;

        BoxCollider2D headCollider =
            GetComponent<BoxCollider2D>();

        if (cam == null ||
            headCollider == null ||
            !headCollider.enabled)
        {
            return false;
        }

        Vector3 mouseWorld = cam.ScreenToWorldPoint(
            new Vector3(
                screenPosition.x,
                screenPosition.y,
                Mathf.Abs(
                    transform.position.z -
                    cam.transform.position.z
                )
            )
        );

        return headCollider.OverlapPoint(mouseWorld);
    }

    // =====================================
    // INTERACTION CONDITIONS
    // =====================================

    private bool CanInteract()
    {
        if (!unlocked ||
            isTalking ||
            dialogueManager == null)
        {
            return false;
        }

        // Prevent accidental dialogue when returning
        // documents after the passport is stamped.
        if (lockDialogueAfterStamp &&
            passportStampTarget != null &&
            passportStampTarget.Decision != StampDecision.None)
        {
            return false;
        }

        if (!discrepancyReady &&
            (conversationSteps == null ||
             ClickCount >= conversationSteps.Length))
        {
            return false;
        }

        if (activeSpeaker != null &&
            activeSpeaker != this)
        {
            return false;
        }

        if (viewSwitcher != null &&
            (viewSwitcher.IsMoving || viewSwitcher.IsCargo))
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

    // =====================================
    // POINTER EVENTS
    // =====================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        RefreshHover();
        MoveQuestionMark(eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        RefreshHover();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (!IsPointerOnHead(eventData.position))
            return;

        if (!CanInteract())
            return;

        // Discrepancy interrogation takes priority.
        if (discrepancyReady)
        {
            discrepancyReady = false;
            discrepancyAsked = true;

            isTalking = true;
            activeSpeaker = this;

            RefreshHover();

            StartCoroutine(PlayDiscrepancyDialogue());
            return;
        }

        // Normal conversation steps.
        EncounterInteractionStep step =
            conversationSteps[ClickCount];

        ClickCount++;

        isTalking = true;
        activeSpeaker = this;

        RefreshHover();

        StartCoroutine(PlayStep(step));
    }

    // =====================================
    // DISCREPANCY QUESTIONING
    // =====================================

    public void UnlockDiscrepancyDialogue()
    {
        if (discrepancyAsked || discrepancyReady)
            return;

        if (discrepancyDialogue == null ||
            discrepancyDialogue.Length == 0)
        {
            Debug.LogWarning(
                "No discrepancy dialogue configured for " +
                gameObject.name,
                this
            );

            return;
        }

        discrepancyReady = true;
        RefreshHover();
    }

    private IEnumerator PlayDiscrepancyDialogue()
    {
        yield return PlayLines(discrepancyDialogue);

        isTalking = false;

        if (activeSpeaker == this)
            activeSpeaker = null;

        RefreshHover();

        // This fires only after the ! dialogue is finished.
        onDiscrepancyDialogueFinished?.Invoke();
    }

    // =====================================
    // ORIGINAL CONVERSATION SYSTEM
    // =====================================

    private IEnumerator PlayStep(EncounterInteractionStep step)
    {
        if (step != null)
        {
            // Universal animation per conversation step.
            if (step.playAnimationOnStart)
                PlayStepAnimation(step);

            yield return PlayLines(step.dialogue);

            if (step.handOverObject)
            {
                yield return StartCoroutine(
                    ThrowHandoverObject()
                );
            }

            yield return PlayLines(
                step.afterHandoverDialogue
            );

            if (step.handOverObject &&
                handoverObject != null)
            {
                DraggableItem drag =
                    handoverObject.GetComponent<DraggableItem>();

                if (drag != null)
                    drag.enabled = true;
            }
        }

        isTalking = false;

        if (activeSpeaker == this)
            activeSpeaker = null;

        RefreshHover();
    }

    private IEnumerator PlayLines(DialogueLine[] lines)
    {
        if (dialogueManager != null &&
            lines != null &&
            lines.Length > 0)
        {
            yield return StartCoroutine(
                dialogueManager.PlayDialogue(lines)
            );
        }
    }

    // =====================================
    // UNIVERSAL ANIMATION SYSTEM
    // =====================================

    private void PlayStepAnimation(EncounterInteractionStep step)
    {
        if (characterAnimator == null || step == null)
            return;

        string parameter =
            !string.IsNullOrWhiteSpace(
                step.animationParameterOverride)
                ? step.animationParameterOverride.Trim()
                : animationParameter;

        if (string.IsNullOrWhiteSpace(parameter))
            return;

        AnimatorControllerParameterType expectedType =
            step.animationParameterType ==
            EncounterAnimationParameterType.Trigger
                ? AnimatorControllerParameterType.Trigger
                : AnimatorControllerParameterType.Bool;

        if (!HasAnimatorParameter(parameter, expectedType))
        {
            Debug.LogWarning(
                "Animation parameter '" + parameter +
                "' is missing or has the wrong type on " +
                gameObject.name,
                this
            );

            return;
        }

        if (step.animationParameterType ==
            EncounterAnimationParameterType.Trigger)
        {
            characterAnimator.SetTrigger(parameter);
        }
        else
        {
            characterAnimator.SetBool(
                parameter,
                step.animationBoolValue
            );

            activeBoolParameters.Add(parameter);
        }
    }

    private bool HasAnimatorParameter(
        string parameterName,
        AnimatorControllerParameterType parameterType)
    {
        if (characterAnimator == null)
            return false;

        foreach (AnimatorControllerParameter parameter
                 in characterAnimator.parameters)
        {
            if (parameter.name == parameterName &&
                parameter.type == parameterType)
            {
                return true;
            }
        }

        return false;
    }

    // =====================================
    // ORIGINAL HANDOVER SYSTEM
    // =====================================

    private IEnumerator ThrowHandoverObject()
    {
        if (ObjectGiven)
            yield break;

        if (handoverObject == null)
        {
            Debug.LogWarning(
                "EncounterInteraction: Handover Object is not assigned.",
                this
            );

            yield break;
        }

        ObjectGiven = true;

        Transform item = handoverObject.transform;

        SpriteRenderer renderer =
            handoverObject.GetComponent<SpriteRenderer>();

        DraggableItem drag =
            handoverObject.GetComponent<DraggableItem>();

        if (drag != null)
            drag.enabled = false;

        Vector3 destination =
            handoverLandingPoint != null
                ? handoverLandingPoint.position
                : item.position;

        Vector3 origin =
            handoverStartPoint != null
                ? handoverStartPoint.position
                : destination;

        origin.z = destination.z;
        item.position = origin;
        handoverObject.SetActive(true);

        int originalOrder = 0;

        if (renderer != null)
        {
            originalOrder = renderer.sortingOrder;

            renderer.sortingOrder = Mathf.Max(
                originalOrder,
                throwSortingOrder
            );
        }

        if (handoverStartPoint != null &&
            handoverLandingPoint != null)
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, throwDuration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / duration);

                Vector3 position =
                    Vector3.Lerp(origin, destination, t);

                position.y +=
                    4f * throwArcHeight * t * (1f - t);

                item.position = SnapToPixel(position);

                yield return null;
            }
        }

        item.position = destination;

        if (renderer != null)
            renderer.sortingOrder = originalOrder;

        InspectionField[] fields =
            handoverObject.GetComponentsInChildren
                <InspectionField>(true);

        foreach (InspectionField field in fields)
        {
            if (field.role == FieldRole.Evidence)
                field.RevealEvidence();
        }
    }

    private Vector3 SnapToPixel(Vector3 point)
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);

        point.x = Mathf.Round(point.x * ppu) / ppu;
        point.y = Mathf.Round(point.y * ppu) / ppu;

        return point;
    }

    // =====================================
    // ORIGINAL GLOW SYSTEM
    // =====================================

    private SpriteRenderer CreateGlow(
        string objectName,
        float scale)
    {
        GameObject obj = new GameObject(objectName);

        obj.transform.SetParent(
            characterRenderer.transform,
            false
        );

        obj.transform.localPosition = Vector3.zero;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one * scale;

        SpriteRenderer glow =
            obj.AddComponent<SpriteRenderer>();

        glow.enabled = false;

        return glow;
    }

    private void LateUpdate()
    {
        if (characterRenderer != null)
        {
            SyncGlow(innerGlow, 1, 1f);
            SyncGlow(outerGlow, 2, 0.5f);
        }

        if (isHovering)
        {
            RefreshHover();

            if (CanInteract() &&
                IsPointerOnHead(Input.mousePosition))
            {
                MoveQuestionMark(Input.mousePosition);
            }
        }
    }

    private void SyncGlow(
        SpriteRenderer glow,
        int orderBehind,
        float alphaFactor)
    {
        if (glow == null)
            return;

        glow.sprite = characterRenderer.sprite;
        glow.flipX = characterRenderer.flipX;
        glow.flipY = characterRenderer.flipY;

        glow.sortingLayerID =
            characterRenderer.sortingLayerID;

        glow.sortingOrder =
            characterRenderer.sortingOrder - orderBehind;

        glow.maskInteraction =
            characterRenderer.maskInteraction;

        Color tint = glowColor;
        tint.a *= alphaFactor;
        glow.color = tint;
    }

    // =====================================
    // HEAD-ONLY HOVER AND ICONS
    // =====================================

    private void RefreshHover()
    {
        bool visible =
            isHovering &&
            IsPointerOnHead(Input.mousePosition) &&
            CanInteract();

        SetGlow(visible);

        if (questionMark != null)
        {
            if (pointerIcon != null)
            {
                pointerIcon.sprite =
                    discrepancyReady &&
                    exclamationMarkSprite != null
                        ? exclamationMarkSprite
                        : originalPointerSprite;
            }

            questionMark.gameObject.SetActive(visible);
        }
    }

    private void SetGlow(bool visible)
    {
        if (innerGlow != null)
            innerGlow.enabled = visible;

        if (outerGlow != null)
            outerGlow.enabled = visible;
    }

    private void MoveQuestionMark(Vector2 screenPoint)
    {
        if (questionMark == null ||
            pointerCanvas == null)
        {
            return;
        }

        RectTransform parent =
            questionMark.parent as RectTransform;

        if (parent == null)
            return;

        Camera camera =
            pointerCanvas.renderMode ==
            RenderMode.ScreenSpaceOverlay
                ? null
                : pointerCanvas.worldCamera;

        if (RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                parent,
                screenPoint,
                camera,
                out Vector2 localPoint))
        {
            questionMark.anchoredPosition =
                localPoint + pointerOffset;
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        isHovering = false;
        isTalking = false;

        if (activeSpeaker == this)
            activeSpeaker = null;

        if (questionMark != null)
            questionMark.gameObject.SetActive(false);

        SetGlow(false);
    }
}
