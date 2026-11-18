
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class EncounterEndingBranch
{
    [Header("Events Before Dialogue")]
    public UnityEvent onBeforeDialogue = new UnityEvent();

    [Header("Dialogue Before Departure")]
    public DialogueLine[] beforeDeparture;

    [Header("Departure Settings")]
    public bool moveToExit = true;
    public Transform exitPoint;

    [Header("Optional Departure Events")]
    public UnityEvent onBeforeDeparture = new UnityEvent();
    public UnityEvent onAfterDeparture = new UnityEvent();

    [Header("Dialogue After Departure")]
    public DialogueLine[] afterDeparture;
}

public class EncounterEndingSequence : MonoBehaviour
{
    [Header("Existing Systems")]
    public DialogueManager dialogueManager;
    public EncounterInteraction characterInteraction;
    public EncounterDecisionController decisionController;

    [Header("Character")]
    public Transform character;

    [Header("Optional Universal Detain Visuals")]
    public EncounterDetainVisualSequence detainVisualSequence;

    [Header("Optional Vehicle")]
    public Transform vehicleToMove;

    [Header("Departure Animation")]
    public float departureDuration = 1.5f;
    public int pixelsPerUnit = 16;
    public bool hideCharacterAtEnd = true;

    [Header("Dark Tone During Departure")]
    public bool useDarkTone = true;

    [Range(0f, 1f)]
    public float endingBrightness = 0.25f;

    [Range(0f, 1f)]
    public float darkenStartProgress = 0.15f;

    [Range(0f, 1f)]
    public float darkenEndProgress = 0.95f;

    [Header("Ending Branches")]
    public EncounterEndingBranch approved =
        new EncounterEndingBranch();

    public EncounterEndingBranch denied =
        new EncounterEndingBranch();

    public EncounterEndingBranch detained =
        new EncounterEndingBranch();

    [Header("Completion Events")]
    public UnityEvent onWarningRequired = new UnityEvent();
    public UnityEvent onEncounterFinished = new UnityEvent();

    public bool IsRunning { get; private set; }
    public bool HasFinished { get; private set; }

    private SpriteRenderer[] characterRenderers;
    private Color[] originalCharacterColors;

    private bool originalInteractionEnabled;
    private bool interactionStateSaved;

    // =====================================
    // PUBLIC ENDING METHODS
    // =====================================

    public void PlayApproved()
    {
        PlayResult(EncounterResult.Approved);
    }

    public void PlayDenied()
    {
        PlayResult(EncounterResult.Denied);
    }

    public void PlayDetained()
    {
        PlayResult(EncounterResult.Detained);
    }

    // =====================================
    // PLAY RESULT
    // =====================================

    public void PlayResult(EncounterResult result)
    {
        if (IsRunning || HasFinished)
            return;

        if (!isActiveAndEnabled)
            return;

        if (dialogueManager == null ||
            character == null)
        {
            Debug.LogError(
                "EncounterEndingSequence: Missing references.",
                this
            );

            return;
        }

        EncounterEndingBranch branch =
            GetBranch(result);

        if (branch == null)
        {
            Debug.LogWarning(
                "Invalid encounter result: " + result,
                this
            );

            return;
        }

        if (branch.moveToExit &&
            branch.exitPoint == null &&
            !(result == EncounterResult.Detained &&
              detainVisualSequence != null))
        {
            Debug.LogError(
                result + " ExitPoint is missing!",
                this
            );

            return;
        }

        IsRunning = true;

        Debug.Log(
            "Starting ending: " + result,
            this
        );

        StartCoroutine(
            RunEnding(branch, result)
        );
    }

    // =====================================
    // GET ENDING BRANCH
    // =====================================

    private EncounterEndingBranch GetBranch(
        EncounterResult result)
    {
        switch (result)
        {
            case EncounterResult.Approved:
                return approved;

            case EncounterResult.Denied:
                return denied;

            case EncounterResult.Detained:
                return detained;

            default:
                return null;
        }
    }

    // =====================================
    // MAIN ENDING SEQUENCE
    // =====================================


    private IEnumerator RunEnding(
        EncounterEndingBranch branch,
        EncounterResult result)
    {
        // Lock character interaction.
        if (characterInteraction != null)
        {
            originalInteractionEnabled =
                characterInteraction.enabled;

            interactionStateSaved = true;
            characterInteraction.enabled = false;
        }

        // Trigger facial animation / optional events.
        branch.onBeforeDialogue?.Invoke();

        // =================================
        // DETAIN ANIMATION
        // =================================

        if (result == EncounterResult.Detained &&
            detainVisualSequence != null)
        {
            detainVisualSequence.BeginDetainAnimations();
        }

        // =================================
        // 1. CHARACTER DIALOGUE
        // NORMAL TALKING SFX PER LETTER
        // =================================

        yield return StartCoroutine(
            PlayLines(branch.beforeDeparture)
        );

        // =================================
        // 2. BEFORE DEPARTURE EVENTS
        // =================================

        branch.onBeforeDeparture?.Invoke();

        // =================================
        // 3. MOVE CHARACTER / DETAIN
        // =================================

        if (result == EncounterResult.Detained &&
            detainVisualSequence != null)
        {
            yield return StartCoroutine(
                detainVisualSequence.FadeOutHideAndRestore()
            );
        }
        else if (branch.moveToExit)
        {
            yield return StartCoroutine(
                MoveToExit(branch.exitPoint)
            );
        }

        // =================================
        // 4. AFTER DEPARTURE EVENTS
        // =================================

        branch.onAfterDeparture?.Invoke();

        if (branch.moveToExit &&
            hideCharacterAtEnd &&
            !(result == EncounterResult.Detained &&
              detainVisualSequence != null))
        {
            character.gameObject.SetActive(false);
        }

        // =================================
        // 5. BIRD'S EYE DIALOGUE
        // RADIO SFX ONCE PER DIALOGUE BOX
        // =================================

        if (branch.afterDeparture != null &&
            branch.afterDeparture.Length > 0)
        {
            // NEW: Enable Bird's Eye audio.
            DialogueVoiceSFX.Instance?.BeginBirdsEye();

            yield return StartCoroutine(
                PlayLines(branch.afterDeparture)
            );

            // NEW: Restore normal character audio.
            DialogueVoiceSFX.Instance?.EndBirdsEye();
        }

        // =================================
        // 6. WARNING SYSTEM
        // =================================

        if (decisionController != null &&
            decisionController.WarningPending)
        {
            onWarningRequired?.Invoke();
        }

        // =================================
        // 7. FINISH ENCOUNTER
        // =================================

        IsRunning = false;
        HasFinished = true;

        Debug.Log(
            "Ending finished: " + result,
            this
        );

        onEncounterFinished?.Invoke();
    }


    // =====================================
    // DIALOGUE SYSTEM
    // =====================================

    private IEnumerator PlayLines(
        DialogueLine[] lines)
    {
        if (lines == null ||
            lines.Length == 0)
        {
            yield break;
        }

        yield return StartCoroutine(
            dialogueManager.PlayDialogue(lines)
        );
    }

    // =====================================
    // DEPARTURE MOVEMENT
    // =====================================

    private IEnumerator MoveToExit(
        Transform destinationPoint)
    {
        Vector3 startPosition =
            character.position;

        Vector3 endPosition =
            destinationPoint.position;

        endPosition.z = startPosition.z;

        // Store original vehicle position.
        Vector3 vehicleStart =
            vehicleToMove != null
                ? vehicleToMove.position
                : Vector3.zero;

        // Avoid duplicate movement if
        // vehicle is already a child of character.
        bool moveVehicleSeparately =
            vehicleToMove != null &&
            vehicleToMove != character &&
            !vehicleToMove.IsChildOf(character);

        // =================================
        // SAVE CHARACTER COLORS
        // =================================

        if (useDarkTone)
        {
            CacheCharacterColors();
            ApplyDarkTone(0f);
        }

        // =================================
        // ANIMATE MOVEMENT
        // =================================

        float elapsed = 0f;

        float duration = Mathf.Max(
            0.01f,
            departureDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            float eased = Mathf.SmoothStep(
                0f,
                1f,
                t
            );

            Vector3 position = Vector3.Lerp(
                startPosition,
                endPosition,
                eased
            );

            // Apply same movement to Sedan.
            Vector3 offset =
                position - startPosition;

            if (moveVehicleSeparately)
            {
                vehicleToMove.position =
                    SnapToPixel(
                        vehicleStart + offset
                    );
            }

            // Character moves to ExitPoint.
            character.position =
                SnapToPixel(position);

            // Apply darkening.
            if (useDarkTone)
            {
                ApplyDarkTone(t);
            }

            yield return null;
        }

        // =================================
        // FINAL POSITIONS
        // =================================

        Vector3 finalOffset =
            endPosition - startPosition;

        if (moveVehicleSeparately)
        {
            vehicleToMove.position =
                SnapToPixel(
                    vehicleStart + finalOffset
                );
        }

        character.position =
            SnapToPixel(endPosition);

        if (useDarkTone)
        {
            ApplyDarkTone(1f);
        }

        Debug.Log(
            character.name + " reached " +
            destinationPoint.name,
            this
        );
    }

    // =====================================
    // CACHE CHARACTER COLORS
    // =====================================

    private void CacheCharacterColors()
    {
        if (character == null)
            return;

        SpriteRenderer[] allRenderers =
            character.GetComponentsInChildren<
                SpriteRenderer
            >(true);

        List<SpriteRenderer> validRenderers =
            new List<SpriteRenderer>();

        foreach (SpriteRenderer renderer
            in allRenderers)
        {
            if (renderer == null)
                continue;

            // Exclude hover glow sprites.
            if (renderer.gameObject.name ==
                    "Inner Hover Glow" ||
                renderer.gameObject.name ==
                    "Outer Hover Glow")
            {
                continue;
            }

            validRenderers.Add(renderer);
        }

        characterRenderers =
            validRenderers.ToArray();

        originalCharacterColors =
            new Color[characterRenderers.Length];

        for (int i = 0;
             i < characterRenderers.Length;
             i++)
        {
            originalCharacterColors[i] =
                characterRenderers[i].color;
        }
    }

    // =====================================
    // APPLY DARK TONE
    // =====================================

    private void ApplyDarkTone(
        float departureProgress)
    {
        if (characterRenderers == null ||
            originalCharacterColors == null)
        {
            return;
        }

        float fade = Mathf.InverseLerp(
            darkenStartProgress,
            Mathf.Max(
                darkenStartProgress + 0.01f,
                darkenEndProgress
            ),
            departureProgress
        );

        fade = Mathf.SmoothStep(
            0f,
            1f,
            fade
        );

        if (departureProgress >= 1f)
        {
            fade = 1f;
        }

        for (int i = 0;
             i < characterRenderers.Length;
             i++)
        {
            SpriteRenderer renderer =
                characterRenderers[i];

            if (renderer == null)
                continue;

            Color original =
                originalCharacterColors[i];

            Color dark = new Color(
                original.r * endingBrightness,
                original.g * endingBrightness,
                original.b * endingBrightness,
                original.a
            );

            renderer.color = Color.Lerp(
                original,
                dark,
                fade
            );
        }
    }

    // =====================================
    // RESTORE COLORS
    // =====================================

    private void RestoreCharacterColors()
    {
        if (characterRenderers == null ||
            originalCharacterColors == null)
        {
            return;
        }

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

        characterRenderers = null;
        originalCharacterColors = null;
    }

    // =====================================
    // PIXEL SNAP
    // =====================================

    private Vector3 SnapToPixel(
        Vector3 point)
    {
        float ppu = Mathf.Max(
            1,
            pixelsPerUnit
        );

        point.x =
            Mathf.Round(point.x * ppu) / ppu;

        point.y =
            Mathf.Round(point.y * ppu) / ppu;

        return point;
    }

    // =====================================
    // RESET ENDING
    // =====================================

    public void ResetEnding()
    {
        StopAllCoroutines();

        RestoreCharacterColors();

        if (detainVisualSequence != null)
            detainVisualSequence.ResetVisuals();

        if (characterInteraction != null &&
            interactionStateSaved)
        {
            characterInteraction.enabled =
                originalInteractionEnabled;
        }

        interactionStateSaved = false;

        IsRunning = false;
        HasFinished = false;
    }
}
