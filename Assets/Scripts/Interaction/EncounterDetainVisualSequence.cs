using System.Collections;
using UnityEngine;

// Plays a detention visual sequence, then fades to black, hides the
// traveler's sprites/colliders, restores guard idle and fades back in.
// Keep this component active on a separate GameObject under GameSystems.
public class EncounterDetainVisualSequence : MonoBehaviour
{
    [Header("Black Overlay - CanvasGroup on a fullscreen Image")]
    public CanvasGroup blackOverlay;
    [Min(0f)] public float fadeToBlackDuration = 0.6f;
    [Min(0f)] public float blackHoldDuration = 0.35f;
    [Min(0f)] public float fadeBackDuration = 0.6f;

    [Header("Traveler")]
    public Animator travelerAnimator;
    public string travelerDetainedState = "FrancoScared";
    public string travelerDefaultState = "FrancoDefault";
    [Tooltip("Traveler visual root, e.g. BoothEnv/Char/Franco. Never deactivated by this script.")]
    public Transform travelerVisualRoot;
    [Tooltip("Optional extra renderers, e.g. a vehicle that isn't a child of Franco.")]
    public SpriteRenderer[] additionalTravelerSprites;

    [Header("Guard")]
    public Animator guardAnimator;
    public string guardDetainState = "GuardDetain";
    public string guardDefaultState = "GuardDefault";
    [Min(0f)] public float minimumDetainAnimationTime = 0.8f;

    private SpriteRenderer[] cachedTravelerSprites;
    private bool[] cachedSpriteEnabled;
    private Collider2D[] cachedTravelerColliders;
    private bool[] cachedColliderEnabled;
    private bool started;
    private float startedAt;

    private void Awake()
    {
        ResetOverlay();
    }

    private void ResetOverlay()
    {
        if (blackOverlay == null) return;
        blackOverlay.alpha = 0f;
        blackOverlay.blocksRaycasts = false;
        blackOverlay.interactable = false;
    }

    private void CaptureTravelerVisuals()
    {
        SpriteRenderer[] fromRoot = travelerVisualRoot != null
            ? travelerVisualRoot.GetComponentsInChildren<SpriteRenderer>(true)
            : new SpriteRenderer[0];

        int extras = additionalTravelerSprites != null
            ? additionalTravelerSprites.Length : 0;

        cachedTravelerSprites = new SpriteRenderer[fromRoot.Length + extras];
        cachedSpriteEnabled = new bool[cachedTravelerSprites.Length];

        for (int i = 0; i < fromRoot.Length; i++)
            cachedTravelerSprites[i] = fromRoot[i];
        for (int i = 0; i < extras; i++)
            cachedTravelerSprites[fromRoot.Length + i] = additionalTravelerSprites[i];

        for (int i = 0; i < cachedTravelerSprites.Length; i++)
            if (cachedTravelerSprites[i] != null)
                cachedSpriteEnabled[i] = cachedTravelerSprites[i].enabled;

        cachedTravelerColliders = travelerVisualRoot != null
            ? travelerVisualRoot.GetComponentsInChildren<Collider2D>(true)
            : new Collider2D[0];
        cachedColliderEnabled = new bool[cachedTravelerColliders.Length];
        for (int i = 0; i < cachedTravelerColliders.Length; i++)
            if (cachedTravelerColliders[i] != null)
                cachedColliderEnabled[i] = cachedTravelerColliders[i].enabled;
    }

    public void BeginDetainAnimations()
    {
        if (started) return;
        started = true;
        startedAt = Time.time;
        CaptureTravelerVisuals();
        PlayState(travelerAnimator, travelerDetainedState);
        PlayState(guardAnimator, guardDetainState);
    }

    // Called with yield return StartCoroutine(...) from EncounterEndingSequence.
    public IEnumerator FadeOutHideAndRestore()
    {
        if (blackOverlay == null)
        {
            Debug.LogError("DETAIN: BlackOverlay CanvasGroup is not assigned!", this);
            yield break;
        }

        if (!started) BeginDetainAnimations();

        float remaining = Mathf.Max(0f,
            minimumDetainAnimationTime - (Time.time - startedAt));
        if (remaining > 0f)
            yield return new WaitForSeconds(remaining);

        blackOverlay.blocksRaycasts = true;
        yield return FadeTo(1f, fadeToBlackDuration);

        // Only when fully black: remove traveler visually and reset guard.
        HideTravelerVisuals();
        PlayState(guardAnimator, guardDefaultState);

        if (blackHoldDuration > 0f)
            yield return new WaitForSeconds(blackHoldDuration);

        yield return FadeTo(0f, fadeBackDuration);
        blackOverlay.blocksRaycasts = false;
        started = false;

        Debug.Log("DETAIN: Fade complete. Traveler hidden, guard idle.", this);
    }

    private IEnumerator FadeTo(float target, float duration)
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
            float t = Mathf.SmoothStep(0f, 1f,
                Mathf.Clamp01(elapsed / duration));
            blackOverlay.alpha = Mathf.Lerp(from, target, t);
            yield return null;
        }
        blackOverlay.alpha = target;
    }

    private void HideTravelerVisuals()
    {
        if (cachedTravelerSprites != null)
            foreach (SpriteRenderer sprite in cachedTravelerSprites)
                if (sprite != null) sprite.enabled = false;

        if (cachedTravelerColliders != null)
            foreach (Collider2D collider in cachedTravelerColliders)
                if (collider != null) collider.enabled = false;
    }

    private void PlayState(Animator animator, string stateName)
    {
        if (animator == null || string.IsNullOrWhiteSpace(stateName))
            return;

        // The user's states are in Base Layer; accept either state name or full path.
        string fullName = stateName.Contains(".")
            ? stateName : "Base Layer." + stateName;
        int fullHash = Animator.StringToHash(fullName);
        int shortHash = Animator.StringToHash(stateName);

        if (animator.HasState(0, fullHash))
            animator.Play(fullHash, 0, 0f);
        else if (animator.HasState(0, shortHash))
            animator.Play(shortHash, 0, 0f);
        else
            Debug.LogWarning(
                "DETAIN: Can't find Animator state '" + stateName +
                "'. Check the state NAME (not .anim filename) and Base Layer.",
                animator
            );
    }

    // Called by EncounterEndingSequence.ResetEnding when replaying.
    public void ResetVisuals()
    {
        ResetOverlay();

        if (cachedTravelerSprites != null && cachedSpriteEnabled != null)
            for (int i = 0; i < cachedTravelerSprites.Length; i++)
                if (cachedTravelerSprites[i] != null)
                    cachedTravelerSprites[i].enabled = cachedSpriteEnabled[i];

        if (cachedTravelerColliders != null && cachedColliderEnabled != null)
            for (int i = 0; i < cachedTravelerColliders.Length; i++)
                if (cachedTravelerColliders[i] != null)
                    cachedTravelerColliders[i].enabled = cachedColliderEnabled[i];

        PlayState(travelerAnimator, travelerDefaultState);
        PlayState(guardAnimator, guardDefaultState);
        started = false;
    }
}
