using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using UnityEngine.UI;
using TMPro;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
public class CreditsController : MonoBehaviour
{
    [Header("Video")]
    public VideoPlayer videoPlayer;

    [Header("Scene")]
    [SerializeField]
    private string menuScene = "MainMenu";

    [Header("Hold ESC")]
    [Min(0.1f)]
    public float holdDuration = 1.5f;

    [Min(0.01f)]
    public float fadeOut = 0.2f;

    [Header("Skip Indicator")]
    public TMP_FontAsset skipFont;
    public float fontSize = 13f;

    public Vector2 margin = new Vector2(14f, 10f);

    private CanvasGroup group;
    private TMP_Text label;

    private float holdStart = -1f;
    private bool returning;

    // =====================================
    // INITIALIZATION
    // =====================================

    private void Awake()
    {
        if (videoPlayer == null)
            videoPlayer = GetComponent<VideoPlayer>();

        if (videoPlayer == null)
        {
            Debug.LogError(
                "CreditsController perlu VideoPlayer.",
                this
            );

            enabled = false;
            return;
        }

        videoPlayer.isLooping = false;

        CreateIndicator();
    }

    private void OnEnable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached += OnVideoFinished;
    }

    private void Start()
    {
        // Automatically play credits.
        if (videoPlayer != null &&
            !videoPlayer.isPlaying)
        {
            videoPlayer.Play();
        }
    }

    // =====================================
    // ESC INPUT
    // =====================================

    private bool EscapeHeld()
    {
        bool held = false;

#if ENABLE_INPUT_SYSTEM
        held = Keyboard.current != null &&
               Keyboard.current.escapeKey.isPressed;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        held |= Input.GetKey(KeyCode.Escape);
#endif

        return held;
    }

    // =====================================
    // HOLD TO SKIP
    // =====================================

    private void Update()
    {
        if (returning)
            return;

        // ESC released or video not playing.
        if (!videoPlayer.isPlaying || !EscapeHeld())
        {
            holdStart = -1f;

            // Fade out when skipping is cancelled.
            group.alpha = Mathf.MoveTowards(
                group.alpha,
                0f,
                Time.unscaledDeltaTime /
                Mathf.Max(0.01f, fadeOut)
            );

            return;
        }

        // Record when ESC was first pressed.
        if (holdStart < 0f)
            holdStart = Time.unscaledTime;

        float elapsed =
            Time.unscaledTime - holdStart;

        float progress = Mathf.Clamp01(
            elapsed / Mathf.Max(0.1f, holdDuration)
        );

        // Alpha follows the entire hold duration.
        // 0 seconds   = 0%
        // 0.75 second = 50%
        // 1.5 seconds = 100%

        group.alpha = progress;

        // SKIPPING
        // SKIPPING.
        // SKIPPING..
        // SKIPPING...

        int dots = Mathf.Min(
            3,
            (int)(progress * 4f)
        );

        label.maxVisibleCharacters =
            "SKIPPING".Length + dots;

        // Skip when fully visible.
        if (progress >= 1f)
        {
            ReturnToMainMenu(true);
        }
    }

    // =====================================
    // CREATE SKIPPING TEXT AUTOMATICALLY
    // =====================================

    private void CreateIndicator()
    {
        GameObject root = new GameObject(
            "SkipCanvas",
            typeof(RectTransform)
        );

        Canvas canvas = root.AddComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder = 32000;

        CanvasScaler scaler =
            root.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(480, 270);

        scaler.matchWidthOrHeight = 1f;

        // Start completely invisible.
        group = root.AddComponent<CanvasGroup>();

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        // Create text.
        GameObject obj = new GameObject(
            "SkippingText",
            typeof(RectTransform)
        );

        RectTransform textRect =
            obj.GetComponent<RectTransform>();

        textRect.SetParent(root.transform, false);

        // Bottom right.
        textRect.anchorMin = new Vector2(1f, 0f);
        textRect.anchorMax = new Vector2(1f, 0f);
        textRect.pivot = new Vector2(1f, 0f);

        textRect.sizeDelta =
            new Vector2(150f, 24f);

        textRect.anchoredPosition =
            new Vector2(-margin.x, margin.y);

        label = obj.AddComponent<TextMeshProUGUI>();

        if (skipFont != null)
            label.font = skipFont;

        label.text = "SKIPPING...";

        label.maxVisibleCharacters =
            "SKIPPING".Length;

        label.fontSize = fontSize;

        label.alignment =
            TextAlignmentOptions.BottomRight;

        label.color = Color.white;

        label.raycastTarget = false;
    }

    // =====================================
    // VIDEO FINISHED NATURALLY
    // =====================================

    private void OnVideoFinished(VideoPlayer source)
    {
        ReturnToMainMenu(false);
    }

    // =====================================
    // RETURN TO MAIN MENU
    // =====================================

    private void ReturnToMainMenu(bool skipped)
    {
        if (returning)
            return;

        if (string.IsNullOrWhiteSpace(menuScene) ||
            !Application.CanStreamedLevelBeLoaded(menuScene))
        {
            Debug.LogError(
                "Check the build scene list for " +
                menuScene,
                this
            );

            holdStart = -1f;
            return;
        }

        returning = true;

        StartCoroutine(LoadMenu(skipped));
    }

    private IEnumerator LoadMenu(bool skipped)
    {
        if (skipped)
        {
            // Keep the last video frame visible.
            videoPlayer.Pause();

            // Allow SKIPPING... to render at 100% alpha.
            yield return null;
        }
        else
        {
            group.alpha = 0f;
        }

        SceneManager.LoadSceneAsync(
            menuScene,
            LoadSceneMode.Single
        );
    }

    // =====================================
    // CLEANUP
    // =====================================

    private void OnDisable()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
        }

        holdStart = -1f;

        if (group != null)
            group.alpha = 0f;
    }

    private void OnDestroy()
    {
        if (group != null)
            Destroy(group.gameObject);
    }
}