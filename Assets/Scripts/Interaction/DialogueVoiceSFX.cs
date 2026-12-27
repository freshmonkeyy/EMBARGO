using UnityEngine;
using TMPro;

public class DialogueVoiceSFX : MonoBehaviour
{
    public static DialogueVoiceSFX Instance { get; private set; }

    [Header("Existing Dialogue System")]
    public DialogueManager dialogueManager;
    public TMP_Text dialogueText;

    [Header("Shared Audio Source")]
    public AudioSource audioSource;

    [Header("Normal Characters - Repeating Talking Sound")]
    public AudioClip talkingSound;

    [Range(0f, 1f)]
    public float talkingVolume = 0.25f;

    [Min(1)]
    public int charactersPerSound = 2;

    [Min(0f)]
    public float soundInterval = 0.06f;

    [Header("BIRD'S EYE - Once Per Dialogue Line")]
    public AudioClip birdsEyeSound;

    [Range(0f, 1f)]
    public float birdsEyeVolume = 0.2f;

    [Header("Runtime")]
    [SerializeField]
    private bool birdsEyeMode;

    private bool lineActive;
    private int previousVisibleCharacters;
    private int charactersSinceSound;
    private float nextSoundTime;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        Instance = this;

        if (dialogueManager == null)
            dialogueManager = GetComponent<DialogueManager>();

        if (dialogueText == null &&
            dialogueManager != null)
        {
            dialogueText = dialogueManager.dialogueText;
        }

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
        }
    }

    // =====================================
    // SUBSCRIBE TO DIALOGUE EVENTS
    // =====================================

    private void OnEnable()
    {
        if (dialogueManager != null)
        {
            dialogueManager.OnLineDisplayed +=
                OnDialogueLineStarted;
        }
    }

    private void OnDisable()
    {
        if (dialogueManager != null)
        {
            dialogueManager.OnLineDisplayed -=
                OnDialogueLineStarted;
        }

        if (audioSource != null)
            audioSource.Stop();

        birdsEyeMode = false;
        ResetTracking();
    }

    // =====================================
    // BIRD'S EYE MODE
    // =====================================

    public void BeginBirdsEye()
    {
        birdsEyeMode = true;

        if (audioSource != null)
            audioSource.Stop();

        ResetTracking();
    }

    public void EndBirdsEye()
    {
        birdsEyeMode = false;

        if (audioSource != null)
            audioSource.Stop();

        ResetTracking();
    }

    // =====================================
    // NEW DIALOGUE LINE
    // =====================================

    private void OnDialogueLineStarted(
        string speaker,
        string text)
    {
        ResetTracking();

        if (string.IsNullOrWhiteSpace(text))
            return;

        lineActive = true;

        if (audioSource == null)
            return;

        // BIRD'S EYE:
        // Play radio SFX ONCE for this line.
        if (birdsEyeMode)
        {
            audioSource.Stop();

            if (birdsEyeSound != null)
            {
                audioSource.PlayOneShot(
                    birdsEyeSound,
                    birdsEyeVolume
                );
            }

            return;
        }

        // NORMAL CHARACTERS:
        // Play the first sound immediately.
        // The rest plays as letters become visible.
        if (talkingSound != null)
        {
            audioSource.PlayOneShot(
                talkingSound,
                talkingVolume
            );

            nextSoundTime =
                Time.unscaledTime + soundInterval;
        }
    }

    // =====================================
    // NORMAL CHARACTER TYPEWRITER SOUND
    // =====================================

    private void LateUpdate()
    {
        if (!lineActive ||
            dialogueText == null ||
            audioSource == null ||
            birdsEyeMode)
        {
            return;
        }

        if (!dialogueText.gameObject.activeInHierarchy)
        {
            ResetTracking();
            return;
        }

        if (dialogueManager != null &&
            !dialogueManager.IsPlaying)
        {
            ResetTracking();
            return;
        }

        int totalCharacters =
            dialogueText.textInfo.characterCount;

        int visibleCharacters = Mathf.Clamp(
            dialogueText.maxVisibleCharacters,
            0,
            totalCharacters
        );

        if (visibleCharacters <
            previousVisibleCharacters)
        {
            previousVisibleCharacters = 0;
            charactersSinceSound = 0;
        }

        if (visibleCharacters <= previousVisibleCharacters)
            return;

        int newlyVisible =
            visibleCharacters - previousVisibleCharacters;

        // If player skips the typewriter,
        // don't play a large burst of sound.
        if (newlyVisible > 5)
        {
            previousVisibleCharacters = visibleCharacters;
            charactersSinceSound = 0;
            return;
        }

        // Count visible letters and numbers only.
        for (int i = previousVisibleCharacters;
             i < visibleCharacters;
             i++)
        {
            if (i >= totalCharacters)
                break;

            char character =
                dialogueText.textInfo.characterInfo[i].character;

            if (char.IsLetterOrDigit(character))
                charactersSinceSound++;
        }

        previousVisibleCharacters = visibleCharacters;

        if (charactersSinceSound < charactersPerSound)
            return;

        if (Time.unscaledTime < nextSoundTime)
            return;

        charactersSinceSound = 0;

        if (talkingSound != null)
        {
            audioSource.PlayOneShot(
                talkingSound,
                talkingVolume
            );
        }

        nextSoundTime =
            Time.unscaledTime + soundInterval;
    }

    // =====================================
    // RESET
    // =====================================

    private void ResetTracking()
    {
        lineActive = false;
        previousVisibleCharacters = 0;
        charactersSinceSound = 0;
        nextSoundTime = 0f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}