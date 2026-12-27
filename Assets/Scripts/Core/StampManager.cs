using System.Collections;
using UnityEngine;

public class StampManager : MonoBehaviour
{
    [Header("Stamp Sound")]
    [Tooltip("Created automatically if empty.")]
    public AudioSource audioSource;
    public AudioClip stampSound;

    [Range(0f, 1f)]
    public float stampVolume = 1f;

    [Tooltip("Stop the sound when the animation ends.")]
    public bool stopWithAnimation = true;

    [Header("Current Passport Decision")]
    [SerializeField]
    private StampTarget currentPassport;

    [SerializeField]
    private StampDecision currentDecision =
        StampDecision.None;

    public StampTarget CurrentPassport =>
        currentPassport;

    public StampDecision CurrentDecision =>
        currentDecision;

    public bool HasDecision =>
        currentDecision != StampDecision.None;

    private Coroutine soundRoutine;
    private float normalVolume = 1f;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;

        normalVolume = audioSource.volume;
    }

    // =====================================
    // REGISTER STAMP
    // =====================================

    public void RegisterStamp(StampTarget target)
    {
        if (target == null)
            return;

        if (target.Decision == StampDecision.None)
            return;

        currentPassport = target;
        currentDecision = target.Decision;

        PlayStampSound();

        Debug.Log(
            "StampManager: " +
            currentDecision +
            " registered.",
            this
        );
    }

    // =====================================
    // STAMP SOUND
    // =====================================

    private void PlayStampSound()
    {
        if (stampSound == null)
            return;

        // Cut the previous stamp sound.
        if (soundRoutine != null)
        {
            StopCoroutine(soundRoutine);
            soundRoutine = null;
        }

        audioSource.Stop();
        audioSource.volume = normalVolume;

        // Starts together with the animation.
        audioSource.PlayOneShot(
            stampSound,
            stampVolume
        );

        if (stopWithAnimation)
        {
            soundRoutine = StartCoroutine(
                StopWhenAnimationEnds(
                    GetAnimationLength()
                )
            );
        }
    }

    // Reads the timing from the stamp being used.
    private float GetAnimationLength()
    {
        foreach (StampTool tool in
            FindObjectsByType<StampTool>(
                FindObjectsSortMode.None))
        {
            if (tool.stampDecision == currentDecision)
            {
                return tool.pressDownTime +
                       tool.pressHoldTime +
                       tool.pressUpTime;
            }
        }

        return 0.2f;
    }

    private IEnumerator StopWhenAnimationEnds(
        float animationLength)
    {
        yield return new WaitForSeconds(animationLength);

        // Very short fade, so it doesn't click.
        const float fade = 0.04f;
        float elapsed = 0f;

        while (elapsed < fade)
        {
            elapsed += Time.deltaTime;

            audioSource.volume = Mathf.Lerp(
                normalVolume,
                0f,
                elapsed / fade
            );

            yield return null;
        }

        audioSource.Stop();
        audioSource.volume = normalVolume;

        soundRoutine = null;
    }

    // =====================================
    // CLEAR
    // =====================================

    public void ClearCurrentDecision()
    {
        currentPassport = null;
        currentDecision = StampDecision.None;
    }
}