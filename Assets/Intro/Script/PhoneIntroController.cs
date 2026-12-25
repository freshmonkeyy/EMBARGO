using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PhoneIntroController : MonoBehaviour
{
    [Header("Opening Quote")]
    public CanvasGroup quoteScreen;

    public float quoteFadeDuration = 7f;

    [Header("Phone Animation")]
    public Image phoneScreen;
    public Sprite[] introFrames;
    public Sprite finalFrame;

    [Header("Message Timing")]
    public float messageDuration = 2.5f;
    public int sentMessageFrameIndex = 1;
    public bool playReceivedOnFinalFrame = true;

    [Header("Choices")]
    public GameObject choicePanel;

    [Header("Title")]
    public GameObject titleScreen;

    [Min(0f)]
    public float titleAppearDelay = 0.5f;

    [Min(0f)]
    public float titleDuration = 5f;

    [Min(0f)]
    public float titleFadeDuration = 1f;

    public bool waitForFullTitleSound = false;

    [Header("Fade Overlay")]
    public CanvasGroup fadeOverlay;

    [Header("Audio Sources")]
    public AudioSource quoteAudioSource;
    public AudioSource sfxAudioSource;
    public AudioSource roomAudioSource;

    [Header("Audio Clips")]
    public AudioClip quoteClip;
    public AudioClip receivedClip;
    public AudioClip sendClip;
    public AudioClip titleCardClip;
    public AudioClip roomAmbienceClip;

    [Header("Audio Volume")]
    [Range(0f, 1f)]
    public float quoteMaxVolume = 0.8f;

    [Range(0f, 1f)]
    public float roomVolume = 0.35f;

    private bool canChoose;
    private bool hasChosen;

    // =====================================
    // INITIALIZATION
    // =====================================

    private void Awake()
    {
        // Prepare opening quote.
        quoteScreen.gameObject.SetActive(true);

        quoteScreen.alpha = 0f;
        quoteScreen.blocksRaycasts = false;

        // Hide phone and choices.
        phoneScreen.gameObject.SetActive(false);
        choicePanel.SetActive(false);
        titleScreen.SetActive(false);

        // Prepare fade overlay.
        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }

        // Prepare quote audio.
        if (quoteAudioSource != null)
        {
            quoteAudioSource.playOnAwake = false;
            quoteAudioSource.loop = false;
            quoteAudioSource.volume = 0f;
        }

        // Prepare SFX audio.
        if (sfxAudioSource != null)
        {
            sfxAudioSource.playOnAwake = false;
            sfxAudioSource.loop = false;
        }

        // Prepare room ambience.
        if (roomAudioSource != null)
        {
            roomAudioSource.playOnAwake = false;
            roomAudioSource.loop = true;
            roomAudioSource.volume = roomVolume;
            roomAudioSource.clip = roomAmbienceClip;
        }
    }

    // =====================================
    // START
    // =====================================

    private void Start()
    {
        StartCoroutine(OpeningSequence());
    }

    // =====================================
    // OPENING QUOTE
    // =====================================

    private IEnumerator OpeningSequence()
    {
        // Start quote audio quietly.
        if (quoteAudioSource != null &&
            quoteClip != null)
        {
            quoteAudioSource.clip = quoteClip;
            quoteAudioSource.Play();
        }

        float elapsed = 0f;

        float duration = Mathf.Max(
            0.01f,
            quoteFadeDuration
        );

        // Gradually reveal quote and audio.
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / duration
            );

            quoteScreen.alpha = progress;

            if (quoteAudioSource != null)
            {
                quoteAudioSource.volume =
                    progress * quoteMaxVolume;
            }

            yield return null;
        }

        quoteScreen.alpha = 1f;

        // Immediately stop quote audio.
        if (quoteAudioSource != null)
            quoteAudioSource.Stop();

        // Display first phone frame.
        if (introFrames != null &&
            introFrames.Length > 0)
        {
            phoneScreen.sprite = introFrames[0];
        }

        phoneScreen.gameObject.SetActive(true);

        quoteScreen.gameObject.SetActive(false);

        // Start room ambience.
        if (roomAudioSource != null &&
            roomAmbienceClip != null)
        {
            roomAudioSource.Play();
        }

        // Begin conversation.
        yield return PlayIntro();
    }

    // =====================================
    // PHONE CONVERSATION
    // =====================================

    private IEnumerator PlayIntro()
    {
        canChoose = false;

        if (introFrames != null)
        {
            for (int i = 0; i < introFrames.Length; i++)
            {
                if (introFrames[i] == null)
                    continue;

                phoneScreen.sprite = introFrames[i];

                // Player sends a message.
                if (i == sentMessageFrameIndex)
                {
                    PlaySound(sendClip);
                }
                else
                {
                    // Player receives a message.
                    PlaySound(receivedClip);
                }

                yield return new WaitForSeconds(
                    messageDuration
                );
            }
        }

        // Display final conversation frame.
        if (finalFrame != null)
            phoneScreen.sprite = finalFrame;

        if (playReceivedOnFinalFrame)
            PlaySound(receivedClip);

        // Enable YES and NO.
        choicePanel.SetActive(true);

        canChoose = true;
    }

    // =====================================
    // CONFIRM CHOICE
    // =====================================

    private bool ConfirmChoice()
    {
        if (!canChoose || hasChosen)
            return false;

        hasChosen = true;
        canChoose = false;

        // Hide choice buttons immediately.
        choicePanel.SetActive(false);

        // Stop room ambience.
        if (roomAudioSource != null)
            roomAudioSource.Stop();

        // Stop remaining notification sounds.
        if (sfxAudioSource != null)
            sfxAudioSource.Stop();

        return true;
    }

    // =====================================
    // PLAYER CHOOSES YES
    // =====================================

    public void ChooseYes()
    {
        if (ConfirmChoice())
        {
            StartCoroutine(LoadInspection());
        }
    }

    // =====================================
    // PLAYER CHOOSES NO
    // =====================================

    public void ChooseNo()
    {
        if (ConfirmChoice())
        {
            SceneManager.LoadScene("Credits");
        }
    }

    // =====================================
    // TITLE CARD SEQUENCE
    // =====================================

    private IEnumerator LoadInspection()
    {
        // =================================
        // 01. PLAY TITLE SOUND IMMEDIATELY
        // =================================

        bool hasSound =
            sfxAudioSource != null &&
            titleCardClip != null;

        if (hasSound)
        {
            sfxAudioSource.clip = titleCardClip;
            sfxAudioSource.Play();
        }

        // =================================
        // 02. WAIT 0.5 SECONDS
        // =================================

        // Keep the final phone message visible
        // while the title sound begins.

        if (titleAppearDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(
                titleAppearDelay
            );
        }

        // =================================
        // 03. INSTANT TITLE REVEAL
        // =================================

        phoneScreen.enabled = false;

        titleScreen.SetActive(true);

        // =================================
        // 04. HOLD TITLE SCREEN
        // =================================

        if (waitForFullTitleSound && hasSound)
        {
            // Wait until the remaining
            // title audio finishes.

            while (sfxAudioSource.isPlaying)
            {
                yield return null;
            }
        }
        else if (titleDuration > 0f)
        {
            // Use custom title duration.
            yield return new WaitForSecondsRealtime(
                titleDuration
            );
        }

        // =================================
        // 05. FADE TITLE TO BLACK
        // =================================

        yield return FadeToBlack();

        // =================================
        // 06. LOAD INSPECTION SCENE
        // =================================

        SceneManager.LoadScene("InspectionScene");
    }

    // =====================================
    // CINEMATIC FADE TO BLACK
    // =====================================

    private IEnumerator FadeToBlack()
    {
        // Automatically create a black overlay
        // if none is assigned.

        if (fadeOverlay == null)
        {
            GameObject obj = new GameObject(
                "TitleFade",
                typeof(RectTransform)
            );

            RectTransform rect =
                obj.GetComponent<RectTransform>();

            rect.SetParent(
                titleScreen.transform.parent,
                false
            );

            // Stretch fullscreen.
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;

            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image blackImage =
                obj.AddComponent<Image>();

            blackImage.color = Color.black;

            fadeOverlay =
                obj.AddComponent<CanvasGroup>();
        }

        // Prepare overlay.
        fadeOverlay.alpha = 0f;

        fadeOverlay.transform.SetAsLastSibling();

        fadeOverlay.gameObject.SetActive(true);

        fadeOverlay.blocksRaycasts = true;

        float duration = titleFadeDuration;

        // Smooth cinematic fade.
        for (
            float t = 0f;
            t < duration;
            t += Time.unscaledDeltaTime
        )
        {
            fadeOverlay.alpha = Mathf.SmoothStep(
                0f,
                1f,
                t / duration
            );

            yield return null;
        }

        fadeOverlay.alpha = 1f;

        // Render one fully black frame
        // before changing scenes.
        yield return null;
    }

    // =====================================
    // PLAY NOTIFICATION SOUND
    // =====================================

    private void PlaySound(AudioClip clip)
    {
        if (sfxAudioSource == null ||
            clip == null)
        {
            return;
        }

        sfxAudioSource.PlayOneShot(clip);
    }
}