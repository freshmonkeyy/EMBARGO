
using UnityEngine;
using UnityEngine.Video;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CreditsController : MonoBehaviour
{
    [Header("Video")]
    public VideoPlayer videoPlayer;

    void Awake()
    {
        // find the video player on this object
        if (videoPlayer == null)
            videoPlayer = GetComponent<VideoPlayer>();
    }

    void OnEnable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached += OnVideoFinished;
    }

    void Start()
    {
        // play the credits once
        if (videoPlayer != null)
        {
            videoPlayer.isLooping = false;
            videoPlayer.Play();
        }
    }

    void Update()
    {
        bool escapePressed = false;

#if ENABLE_INPUT_SYSTEM
        // check escape with the new input system
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            escapePressed = true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        // support the old input manager too
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            escapePressed = true;
        }
#endif

        if (escapePressed)
        {
            Debug.Log("escape pressed, quitting game");
            QuitGame();
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        // quit when the video ends
        QuitGame();
    }

    private void QuitGame()
    {
        if (videoPlayer != null)
            videoPlayer.Stop();

        Application.Quit();

#if UNITY_EDITOR
        // exit play mode inside unity
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void OnDisable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }
}
