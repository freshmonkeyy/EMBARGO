
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PhoneIntroController : MonoBehaviour
{
    [Header("Quote")]
    public CanvasGroup quoteScreen;
    public float quoteFadeDuration = 7f;

    [Header("Cutscene")]
    public Image phoneScreen;
    public Sprite[] introFrames;
    public Sprite finalFrame;

    [Header("Timing")]
    public float messageDuration = 2.5f;

    [Header("Message Sounds")]
    public int sentMessageFrameIndex = 1;
    public bool playReceivedOnFinalFrame = true;

    [Header("Choices")]
    public GameObject choicePanel;

    [Header("Trans")]
    public CanvasGroup fadeOverlay;
    public GameObject titleScreen;
    public float fadeDuration = 0.7f;
    public float titleDuration = 2f;
    public bool waitForFullTitleSound = false;

    [Header("Audio")]
    public AudioSource quoteAudioSource;
    public AudioSource sfxAudioSource;

    [Header("Audio Clips")]
    public AudioClip quoteClip;
    public AudioClip receivedClip;
    public AudioClip sendClip;
    public AudioClip titleCardClip;

    [Header("Audio Settings")]
    [Range(0f, 1f)]
    public float quoteMaxVolume = 0.8f;

    private bool canChoose;
    private bool hasChosen;

    void Awake()
    {
        // prepare the opening quote
        quoteScreen.gameObject.SetActive(true);
        quoteScreen.alpha = 0f;
        quoteScreen.blocksRaycasts = false;

        // hide the phone and choices
        phoneScreen.gameObject.SetActive(false);
        choicePanel.SetActive(false);

        // hide the title screen
        titleScreen.SetActive(false);

        // prepare the fade overlay
        fadeOverlay.alpha = 0f;
        fadeOverlay.blocksRaycasts = false;

        // prepare the quote audio
        if (quoteAudioSource != null)
        {
            quoteAudioSource.playOnAwake = false;
            quoteAudioSource.loop = false;
            quoteAudioSource.volume = 0f;
        }

        canChoose = false;
        hasChosen = false;
    }

    void Start()
    {
        StartCoroutine(OpeningSequence());
    }

    private IEnumerator OpeningSequence()
    {
        // start the quote music quietly
        if (quoteAudioSource != null && quoteClip != null)
        {
            quoteAudioSource.clip = quoteClip;
            quoteAudioSource.volume = 0f;
            quoteAudioSource.Play();
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, quoteFadeDuration);

        // fade in the quote image and music together
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);

            quoteScreen.alpha = progress;

            if (quoteAudioSource != null)
            {
                quoteAudioSource.volume =
                    progress * quoteMaxVolume;
            }

            yield return null;
        }

        quoteScreen.alpha = 1f;

        // stop the quote music before the first message
        if (quoteAudioSource != null)
        {
            quoteAudioSource.Stop();
        }

        // instantly reveal the phone
        if (introFrames != null &&
            introFrames.Length > 0 &&
            introFrames[0] != null)
        {
            phoneScreen.sprite = introFrames[0];
        }

        phoneScreen.gameObject.SetActive(true);
        quoteScreen.gameObject.SetActive(false);

        // begin the chat and notification sounds
        yield return StartCoroutine(PlayIntro());
    }

    private IEnumerator PlayIntro()
    {
        canChoose = false;

        // play every conversation frame
        for (int i = 0; i < introFrames.Length; i++)
        {
            if (introFrames[i] == null)
                continue;

            phoneScreen.sprite = introFrames[i];

            // use send for the player's reply
            if (i == sentMessageFrameIndex)
            {
                PlaySound(sendClip);
            }
            else
            {
                PlaySound(receivedClip);
            }

            yield return new WaitForSeconds(messageDuration);
        }

        // display the final message
        if (finalFrame != null)
        {
            phoneScreen.sprite = finalFrame;

            if (playReceivedOnFinalFrame)
                PlaySound(receivedClip);
        }

        // enable the yes and no choices
        choicePanel.SetActive(true);

        canChoose = true;
    }

    public void ChooseYes()
    {
        if (!canChoose || hasChosen)
            return;

        hasChosen = true;
        StartCoroutine(YesSequence());
    }

    public void ChooseNo()
    {
        if (!canChoose || hasChosen)
            return;

        hasChosen = true;
        SceneManager.LoadScene("CreditsScene");
    }

    private IEnumerator YesSequence()
    {
        canChoose = false;
        choicePanel.SetActive(false);

        // instantly show the title without fading
        titleScreen.SetActive(true);

        // play the title card sound
        PlaySound(titleCardClip);

        float duration = titleDuration;

        if (waitForFullTitleSound && titleCardClip != null)
            duration = titleCardClip.length;

        yield return new WaitForSeconds(duration);

        SceneManager.LoadScene("InspectionScene");
    }

    private IEnumerator NoSequence()
    {
        canChoose = false;
        choicePanel.SetActive(false);

        // fade the phone to black
        yield return StartCoroutine(FadeToBlack());

        // go directly to the credits
        SceneManager.LoadScene("Credits");
    }

    private IEnumerator FadeToBlack()
    {
        fadeOverlay.blocksRaycasts = true;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            fadeOverlay.alpha = Mathf.Clamp01(
                elapsed / duration
            );

            yield return null;
        }

        fadeOverlay.alpha = 1f;
    }

    private void PlaySound(AudioClip clip)
    {
        if (sfxAudioSource == null || clip == null)
            return;

        sfxAudioSource.PlayOneShot(clip);
    }
}
