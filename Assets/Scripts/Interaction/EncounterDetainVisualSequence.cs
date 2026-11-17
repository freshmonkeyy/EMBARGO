
using System.Collections;
using UnityEngine;

// Plays detention animations, fades to black,
// hides traveler, restores guard, then fades back.

public class EncounterDetainVisualSequence : MonoBehaviour
{
    [Header("Black Overlay - CanvasGroup on Fullscreen Image")]
    public CanvasGroup blackOverlay;

    [Min(0f)]
    public float fadeToBlackDuration = 0.6f;

    [Min(0f)]
    public float blackHoldDuration = 0.35f;

    [Min(0f)]
    public float fadeBackDuration = 0.6f;

    [Header("Traveler")]
    public Animator travelerAnimator;
    public string travelerDetainedState = "FrancoScared";
    public string travelerDefaultState = "FrancoDefault";

    [Tooltip("Traveler visual root. Never deactivated by this script.")]
    public Transform travelerVisualRoot;

    public SpriteRenderer[] additionalTravelerSprites;

    [Header("Guard")]
    public Animator guardAnimator;
    public string guardDetainState = "GuardDetain";
    public string guardDefaultState = "GuardDefault";

    [Min(0f)]
    public float minimumDetainAnimationTime = 0.8f;

    // =====================================
    // NEW - HANDCUFFS SOUND EFFECT
    // =====================================

    [Header("Handcuffs SFX")]
    public AudioSource handcuffAudioSource;
    public AudioClip handcuffSound;

    [Range(0f, 1f)]
    public float handcuffVolume = 1f;

    // =====================================
    // EXISTING VARIABLES
    // =====================================

    private SpriteRenderer[] cachedTravelerSprites;
    private bool[] cachedSpriteEnabled;

    private Collider2D[] cachedTravelerColliders;
    private bool[] cachedColliderEnabled;

    private bool started;
    private float startedAt;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        // NEW - Find AudioSource automatically.
        if (handcuffAudioSource == null)
        {
            handcuffAudioSource =
                GetComponent<AudioSource>();
        }

        ResetOverlay();
    }

    // =====================================
    // RESET OVERLAY
    // =====================================

    private void ResetOverlay()
    {
        if (blackOverlay == null)
            return;

        blackOverlay.alpha = 0f;
        blackOverlay.blocksRaycasts = false;
        blackOverlay.interactable = false;
    }

    // =====================================
    // CAPTURE TRAVELER VISUALS
    // =====================================

    private void CaptureTravelerVisuals()
    {
        SpriteRenderer[] fromRoot =
            travelerVisualRoot != null
                ? travelerVisualRoot
                    .GetComponentsInChildren<SpriteRenderer>(true)
                : new SpriteRenderer[0];

        int extras =
            additionalTravelerSprites != null
                ? additionalTravelerSprites.Length
                : 0;

        cachedTravelerSprites =
            new SpriteRenderer[fromRoot.Length + extras];

        cachedSpriteEnabled =
            new bool[cachedTravelerSprites.Length];

        for (int i = 0; i < fromRoot.Length; i++)
        {
            cachedTravelerSprites[i] = fromRoot[i];
        }

        for (int i = 0; i < extras; i++)
        {
            cachedTravelerSprites[fromRoot.Length + i] =
                additionalTravelerSprites[i];
        }

        for (int i = 0; i < cachedTravelerSprites.Length; i++)
        {
            if (cachedTravelerSprites[i] != null)
            {
                cachedSpriteEnabled[i] =
                    cachedTravelerSprites[i].enabled;
            }
        }

        cachedTravelerColliders =
            travelerVisualRoot != null
                ? travelerVisualRoot
                    .GetComponentsInChildren<Collider2D>(true)
                : new Collider2D[0];

        cachedColliderEnabled =
            new bool[cachedTravelerColliders.Length];

        for (int i = 0; i < cachedTravelerColliders.Length; i++)
        {
            if (cachedTravelerColliders[i] != null)
            {
                cachedColliderEnabled[i] =
                    cachedTravelerColliders[i].enabled;
            }
        }
    }

    // =====================================
    // BEGIN DETAIN ANIMATIONS
    // =====================================

    public void BeginDetainAnimations()
    {
        if (started)
            return;

        started = true;
        startedAt = Time.time;

        CaptureTravelerVisuals();

        PlayState(
            travelerAnimator,
            travelerDetainedState
        );

        PlayState(
            guardAnimator,
            guardDetainState
        );
    }

    // =====================================
    // FADE TO BLACK + HANDCUFFS SFX
    // =====================================

    public IEnumerator FadeOutHideAndRestore()
    {
        if (blackOverlay == null)
        {
            Debug.LogError(
                "DETAIN: BlackOverlay CanvasGroup is not assigned!",
                this
            );

            yield break;
        }

        if (!started)
            BeginDetainAnimations();

        float remaining = Mathf.Max(
            0f,
            minimumDetainAnimationTime -
            (Time.time - startedAt)
        );

        if (remaining > 0f)
        {
            yield return new WaitForSeconds(remaining);
        }

        // =================================
        // NEW - PLAY HANDCUFFS SFX
        // RIGHT WHEN FADE BEGINS
        // =================================

        if (handcuffAudioSource != null &&
            handcuffSound != null)
        {
            handcuffAudioSource.PlayOneShot(
                handcuffSound,
                handcuffVolume
            );
        }

        // =================================
        // ORIGINAL FADE SEQUENCE
        // =================================

        blackOverlay.blocksRaycasts = true;

        yield return FadeTo(
            1f,
            fadeToBlackDuration
        );

        // Fully black: hide traveler and reset guard.
        HideTravelerVisuals();

        PlayState(
            guardAnimator,
            guardDefaultState
        );

        if (blackHoldDuration > 0f)
        {
            yield return new WaitForSeconds(
                blackHoldDuration
            );
        }

        yield return FadeTo(
            0f,
            fadeBackDuration
        );

        blackOverlay.blocksRaycasts = false;

        started = false;

        Debug.Log(
            "DETAIN: Fade complete. Traveler hidden, guard idle.",
            this
        );
    }

    // =====================================
    // FADE ANIMATION
    // =====================================

    private IEnumerator FadeTo(
        float target,
        float duration)
    {
        float from = blackOverlay.alpha;

        if (duration <= 0f)
        {
            blackOverlay.alpha = target;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            blackOverlay.alpha =
                Mathf.Lerp(from, target, t);

            yield return null;
        }

        blackOverlay.alpha = target;
    }

    // =====================================
    // HIDE TRAVELER VISUALS
    // =====================================

    private void HideTravelerVisuals()
    {
        if (cachedTravelerSprites != null)
        {
            foreach (SpriteRenderer sprite in cachedTravelerSprites)
            {
                if (sprite != null)
                    sprite.enabled = false;
            }
        }

        if (cachedTravelerColliders != null)
        {
            foreach (Collider2D collider in cachedTravelerColliders)
            {
                if (collider != null)
                    collider.enabled = false;
            }
        }
    }

    // =====================================
    // PLAY ANIMATOR STATE
    // =====================================

    private void PlayState(
        Animator animator,
        string stateName)
    {
        if (animator == null ||
            string.IsNullOrWhiteSpace(stateName))
            return;

        string fullName = stateName.Contains(".")
            ? stateName
            : "Base Layer." + stateName;

        int fullHash =
            Animator.StringToHash(fullName);

        int shortHash =
            Animator.StringToHash(stateName);

        if (animator.HasState(0, fullHash))
        {
            animator.Play(fullHash, 0, 0f);
        }
        else if (animator.HasState(0, shortHash))
        {
            animator.Play(shortHash, 0, 0f);
        }
        else
        {
            Debug.LogWarning(
                "DETAIN: Can't find Animator state '" +
                stateName +
                "'. Check the state NAME and Base Layer.",
                animator
            );
        }
    }

    // =====================================
    // RESET VISUALS
    // =====================================

    public void ResetVisuals()
    {
        ResetOverlay();

        if (cachedTravelerSprites != null &&
            cachedSpriteEnabled != null)
        {
            for (int i = 0; i < cachedTravelerSprites.Length; i++)
            {
                if (cachedTravelerSprites[i] != null)
                {
                    cachedTravelerSprites[i].enabled =
                        cachedSpriteEnabled[i];
                }
            }
        }

        if (cachedTravelerColliders != null &&
            cachedColliderEnabled != null)
        {
            for (int i = 0; i < cachedTravelerColliders.Length; i++)
            {
                if (cachedTravelerColliders[i] != null)
                {
                    cachedTravelerColliders[i].enabled =
                        cachedColliderEnabled[i];
                }
            }
        }

        PlayState(
            travelerAnimator,
            travelerDefaultState
        );

        PlayState(
            guardAnimator,
            guardDefaultState
        );

        started = false;
    }
}
