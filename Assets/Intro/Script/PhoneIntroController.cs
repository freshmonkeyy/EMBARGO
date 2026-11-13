
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PhoneIntroController : MonoBehaviour
{
    [Header("opening quote")]
    public CanvasGroup quoteScreen;
    public float quoteFadeDuration = 7f;

    [Header("phone animation")]
    public Image phoneScreen;
    public Sprite[] introFrames;
    public Sprite finalFrame;

    [Header("message timing")]
    public float messageDuration = 2.5f;
    public int sentMessageFrameIndex = 1;
    public bool playReceivedOnFinalFrame = true;

    [Header("choices")]
    public GameObject choicePanel;

    [Header("title")]
    public GameObject titleScreen;
    public float titleDuration = 5f;
    public bool waitForFullTitleSound = false;

    [Header("fade overlay")]
    public CanvasGroup fadeOverlay;

    [Header("audio sources")]
    public AudioSource quoteAudioSource;
    public AudioSource sfxAudioSource;
    public AudioSource roomAudioSource;

    [Header("audio clips")]
    public AudioClip quoteClip;
    public AudioClip receivedClip;
    public AudioClip sendClip;
    public AudioClip titleCardClip;
    public AudioClip roomAmbienceClip;

    [Header("audio volume")]
    [Range(0f, 1f)]
    public float quoteMaxVolume = 0.8f;

    [Range(0f, 1f)]
    public float roomVolume = 0.35f;

    private bool canChoose;
    private bool hasChosen;

    void Awake()
    {
        // prepare the opening quote
        quoteScreen.gameObject.SetActive(true);
        quoteScreen.alpha = 0f;
        quoteScreen.blocksRaycasts = false;

        // hide the chat and choices
        phoneScreen.gameObject.SetActive(false);
        choicePanel.SetActive(false);
        titleScreen.SetActive(false);

        // keep the fade overlay invisible
        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }

        // prepare quote audio
        if (quoteAudioSource != null)
        {
            quoteAudioSource.playOnAwake = false;
            quoteAudioSource.loop = false;
            quoteAudioSource.volume = 0f;
        }

        // prepare room ambience
        if (roomAudioSource != null)
        {
            roomAudioSource.playOnAwake = false;
            roomAudioSource.loop = true;
            roomAudioSource.volume = roomVolume;
            roomAudioSource.clip = roomAmbienceClip;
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
        // start the quote audio quietly
        if (quoteAudioSource != null && quoteClip != null)
        {
            quoteAudioSource.clip = quoteClip;
            quoteAudioSource.volume = 0f;
            quoteAudioSource.Play();
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, quoteFadeDuration);

        // gradually reveal the quote and increase its volume
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);

            quoteScreen.alpha = progress;

            if (quoteAudioSource != null)
                quoteAudioSource.volume = progress * quoteMaxVolume;

            yield return null;
        }

        quoteScreen.alpha = 1f;

        // stop quote audio immediately
        if (quoteAudioSource != null)
            quoteAudioSource.Stop();

        // snap to the first phone frame
        if (introFrames != null && introFrames.Length > 0)
            phoneScreen.sprite = introFrames[0];

        phoneScreen.gameObject.SetActive(true);
        quoteScreen.gameObject.SetActive(false);

        // begin the room ambience
        StartRoomAmbience();

        // begin the conversation
        yield return StartCoroutine(PlayIntro());
    }

    private IEnumerator PlayIntro()
    {
        canChoose = false;

        if (introFrames == null)
            yield break;

        // display each chat frame with its sound
        for (int i = 0; i < introFrames.Length; i++)
        {
            if (introFrames[i] == null)
                continue;

            phoneScreen.sprite = introFrames[i];

            if (i == sentMessageFrameIndex)
                PlaySound(sendClip);
            else
                PlaySound(receivedClip);

            yield return new WaitForSeconds(messageDuration);
        }

        // display the final message
        if (finalFrame != null)
            phoneScreen.sprite = finalFrame;

        if (playReceivedOnFinalFrame)
            PlaySound(receivedClip);

        // enable yes and no immediately
        choicePanel.SetActive(true);
        canChoose = true;
    }

    private void StartRoomAmbience()
    {
        if (roomAudioSource == null || roomAmbienceClip == null)
            return;

        // loop the ambience while the chat is active
        roomAudioSource.clip = roomAmbienceClip;
        roomAudioSource.volume = roomVolume;
        roomAudioSource.loop = true;
        roomAudioSource.Play();
    }

    private void StopRoomAmbience()
    {
        if (roomAudioSource != null)
            roomAudioSource.Stop();
    }

    public void ChooseYes()
    {
        if (!canChoose || hasChosen)
            return;

        hasChosen = true;
        canChoose = false;

        // stop ambience without a fade
        StopRoomAmbience();

        // instantly reveal the title
        choicePanel.SetActive(false);
        titleScreen.SetActive(true);

        // clear any remaining notification sound
        if (sfxAudioSource != null)
            sfxAudioSource.Stop();

        PlaySound(titleCardClip);

        StartCoroutine(LoadInspection());
    }

    public void ChooseNo()
    {
        if (!canChoose || hasChosen)
            return;

        hasChosen = true;
        canChoose = false;

        // stop ambience immediately
        StopRoomAmbience();

        // stop any remaining notification sound
        if (sfxAudioSource != null)
            sfxAudioSource.Stop();

        // instantly load the credits
        SceneManager.LoadScene("Credits");
    }

    private IEnumerator LoadInspection()
    {
        float duration = titleDuration;

        if (waitForFullTitleSound && titleCardClip != null)
            duration = titleCardClip.length;

        yield return new WaitForSeconds(duration);

        SceneManager.LoadScene("InspectionScene");
    }

    private void PlaySound(AudioClip clip)
    {
        if (sfxAudioSource == null || clip == null)
            return;

        sfxAudioSource.PlayOneShot(clip);
    }
}
