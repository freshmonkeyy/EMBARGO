using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(
    typeof(Canvas),
    typeof(CanvasScaler),
    typeof(GraphicRaycaster)
)]
public class EmbargoGameOver : MonoBehaviour
{
    [Header("Game Over Video")]
    public VideoClip gameOverVideo;

    [Header("Appearance")]
    public TMP_FontAsset menuFont;

    [Header("Audio")]
    public AudioClip clickSFX;

    [Header("Scene")]
    public string retryScene = "InspectionScene";

    [Header("Result Screen")]

    [Min(0f)]
    public float revealAt = 6f;

    [Min(0f)]
    public float buttonFadeDuration = 0.35f;

    public static bool RetryRequested
    {
        get;
        set;
    }

    [SerializeField, HideInInspector]
    private RawImage screen = null;

    [SerializeField, HideInInspector]
    private CanvasGroup menu = null;

    [SerializeField, HideInInspector]
    private Button retry = null;

    [SerializeField, HideInInspector]
    private Button quit = null;

    [SerializeField, HideInInspector]
    private Image fade = null;

    [SerializeField, HideInInspector]
    private TMP_Text loading = null;

    [SerializeField, HideInInspector]
    private TMP_Text title = null;

    [SerializeField, HideInInspector]
    private TMP_Text reason = null;

    private VideoPlayer player;
    private AudioSource clicks;

    private Texture2D texture;
    private Sprite rounded;

    private bool shown;
    private bool busy;
    private bool videoEnded;

    private bool Ready =>
        screen &&
        menu &&
        retry &&
        quit &&
        fade &&
        loading &&
        title;

    // =====================================
    // INITIALIZATION
    // =====================================

    private void OnEnable()
    {
        if (Ready)
            ApplyCorners();
    }

    // =====================================
    // AUTOMATIC ROUNDED BUTTONS
    // =====================================

    private void ApplyCorners()
    {
        if (!rounded)
        {
            const int w = 428;
            const int h = 84;
            const int radius = 14;

            texture = new Texture2D(
                w,
                h,
                TextureFormat.RGBA32,
                false
            );

            texture.hideFlags =
                HideFlags.HideAndDontSave;

            texture.wrapMode =
                TextureWrapMode.Clamp;

            texture.filterMode =
                FilterMode.Bilinear;

            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(
                        0f,
                        Mathf.Abs(
                            x + 0.5f - w / 2f
                        ) - w / 2f + radius
                    );

                    float dy = Mathf.Max(
                        0f,
                        Mathf.Abs(
                            y + 0.5f - h / 2f
                        ) - h / 2f + radius
                    );

                    float alpha = Mathf.Clamp01(
                        radius + 0.5f -
                        Mathf.Sqrt(dx * dx + dy * dy)
                    );

                    pixels[y * w + x] =
                        new Color32(
                            255,
                            255,
                            255,
                            (byte)(255 * alpha)
                        );
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            rounded = Sprite.Create(
                texture,
                new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect
            );

            rounded.hideFlags =
                HideFlags.HideAndDontSave;
        }

        retry.image.overrideSprite = rounded;
        quit.image.overrideSprite = rounded;
    }

    // =====================================
    // RELIEVED OF DUTY SCREEN
    // =====================================

    private void SetupNotice()
    {
        // Upgrade existing hierarchy automatically.
        if (!reason)
        {
            reason = Label(
                menu.transform,
                "Reason",
                22
            );

            Place(
                title.rectTransform,
                128,
                660,
                80
            );

            Place(
                reason.rectTransform,
                37,
                628,
                94
            );

            Place(
                retry.image.rectTransform,
                -70,
                214,
                42
            );

            Place(
                quit.image.rectTransform,
                -128,
                214,
                42
            );
        }

        // =================================
        // TITLE
        // =================================

        title.gameObject.SetActive(true);

        title.text = "RELIEVED OF DUTY";

        title.color = new Color32(
            213,
            54,
            54,
            255
        );

        title.enableAutoSizing = true;
        title.fontSizeMin = 22;
        title.fontSizeMax = 46;

        // =================================
        // DISMISSAL DESCRIPTION
        // =================================

        reason.text =
            "Your repeated violations of border regulations\n" +
            "have resulted in your immediate dismissal.";

        reason.enableAutoSizing = true;
        reason.fontSizeMin = 12;
        reason.fontSizeMax = 22;

        // =================================
        // APPLY MAIN MENU FONT
        // =================================

        if (!menuFont)
            return;

        foreach (
            TMP_Text text in
            menu.GetComponentsInChildren<TMP_Text>(true)
        )
        {
            text.font = menuFont;
        }

        loading.font = menuFont;
    }

    // =====================================
    // PLACE UI ELEMENT
    // =====================================

    private void Place(
        RectTransform rect,
        float y,
        float w,
        float h)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = rect.anchorMin;

        rect.sizeDelta =
            new Vector2(w, h);

        rect.anchoredPosition =
            new Vector2(0, y);
    }

#if UNITY_EDITOR

    // =====================================
    // BUILD GAME OVER
    // =====================================

    [ContextMenu("Build EMBARGO Game Over")]
    private void BuildMenu()
    {
        if (Application.isPlaying)
            return;

        if (!Ready &&
            transform.Find("GameOverRoot"))
        {
            Debug.LogWarning(
                "Check the existing GameOverRoot " +
                "before rebuilding.",
                this
            );

            return;
        }

        const string action =
            "Build EMBARGO Game Over";

        UnityEditor.Undo
            .RegisterFullObjectHierarchyUndo(
                gameObject,
                action
            );

        Canvas canvas =
            GetComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler =
            GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(720, 540);

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.Expand;

        if (!Ready)
        {
            RectTransform root = Box(
                transform,
                "GameOverRoot"
            );

            // Black background.
            Panel(root, "Background");

            // Video display.
            screen = Box(
                root,
                "Video",
                720,
                540
            ).gameObject.AddComponent<RawImage>();

            screen.enabled = false;
            screen.raycastTarget = false;

            // Result screen group.
            menu = Box(
                root,
                "Buttons",
                720,
                540
            ).gameObject.AddComponent<CanvasGroup>();

            // Title.
            title = Label(
                menu.transform,
                "Title",
                46
            );

            // Buttons.
            retry = MakeButton(
                "RETRY",
                -70f
            );

            quit = MakeButton(
                "QUIT",
                -128f
            );

            // Fade overlay.
            fade = Panel(
                root,
                "FadeOverlay"
            );

            // Loading indicator.
            loading = Label(
                fade.transform,
                "LOADING...",
                26
            );

            loading.alignment =
                TextAlignmentOptions.BottomRight;

            loading.rectTransform.offsetMin =
                new Vector2(28, 20);

            loading.rectTransform.offsetMax =
                new Vector2(-28, -20);

            fade.gameObject.SetActive(false);

            UnityEditor.Undo
                .RegisterCreatedObjectUndo(
                    root.gameObject,
                    action
                );
        }

        SetupNotice();
        ApplyCorners();

        UnityEditor.EditorUtility.SetDirty(this);
    }

    // =====================================
    // CREATE BUTTON
    // =====================================

    private Button MakeButton(
        string caption,
        float y)
    {
        RectTransform rect = Box(
            menu.transform,
            caption,
            214,
            42
        );

        rect.anchoredPosition =
            new Vector2(0, y);

        Image background =
            rect.gameObject.AddComponent<Image>();

        Button button =
            rect.gameObject.AddComponent<Button>();

        button.targetGraphic = background;

        ColorBlock colors = button.colors;

        colors.normalColor =
            new Color32(32, 32, 32, 255);

        colors.highlightedColor =
            new Color32(55, 55, 55, 255);

        colors.selectedColor =
            colors.highlightedColor;

        colors.pressedColor =
            new Color32(19, 19, 19, 255);

        colors.disabledColor =
            colors.normalColor;

        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;

        button.colors = colors;

        background.canvasRenderer.SetColor(
            colors.normalColor
        );

        Label(rect, caption, 28);

        return button;
    }

    // =====================================
    // CREATE BLACK PANEL
    // =====================================

    private Image Panel(
        Transform parent,
        string id)
    {
        Image image = Box(
            parent,
            id
        ).gameObject.AddComponent<Image>();

        image.color = Color.black;
        image.raycastTarget = false;

        return image;
    }

#endif

    // =====================================
    // CREATE TEXT
    // =====================================

    private TMP_Text Label(
        Transform parent,
        string value,
        int size)
    {
        TMP_Text text = Box(
            parent,
            value + " Text"
        ).gameObject.AddComponent<TextMeshProUGUI>();

        text.text = value;
        text.fontSize = size;

        text.alignment =
            TextAlignmentOptions.Center;

        text.color = Color.white;
        text.raycastTarget = false;

        return text;
    }

    // =====================================
    // CREATE RECT TRANSFORM
    // =====================================

    private RectTransform Box(
        Transform parent,
        string id,
        float w = 0,
        float h = 0)
    {
        RectTransform rect = new GameObject(
            id,
            typeof(RectTransform)
        ).GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        if (w > 0)
        {
            Place(rect, 0, w, h);
        }
        else
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;

            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        return rect;
    }

    // =====================================
    // START GAME OVER
    // =====================================

    private void Start()
    {
        if (!Application.IsPlaying(gameObject))
            return;

        if (!Ready)
        {
            Debug.LogError(
                "Run Build EMBARGO Game Over first.",
                this
            );

            return;
        }

        RetryRequested = false;

        Time.timeScale = 1f;

        // Hide the result screen.
        menu.gameObject.SetActive(false);

        SetupNotice();

        menu.alpha = 0f;
        menu.interactable = false;
        menu.blocksRaycasts = false;

        fade.gameObject.SetActive(false);
        loading.gameObject.SetActive(false);

        screen.enabled = false;

        // Audio source for button clicks.
        clicks = gameObject.AddComponent<AudioSource>();

        // Assign button functions.
        retry.onClick.AddListener(
            () => StartCoroutine(Leave(false))
        );

        quit.onClick.AddListener(
            () => StartCoroutine(Leave(true))
        );

        // Missing video fallback.
        if (!gameOverVideo)
        {
            Debug.LogError(
                "Assign Game Over Video.",
                this
            );

            videoEnded = true;

            ShowMenu();

            return;
        }

        // Create video player.
        player = gameObject.AddComponent<VideoPlayer>();

        player.playOnAwake = false;
        player.isLooping = false;

        player.renderMode =
            VideoRenderMode.APIOnly;

        player.audioOutputMode =
            VideoAudioOutputMode.Direct;

        player.clip = gameOverVideo;

        player.loopPointReached += OnFinished;
        player.errorReceived += OnError;

        player.Play();
    }

    // =====================================
    // VIDEO PLAYBACK
    // =====================================

    private void Update()
    {
        if (shown || !player)
            return;

        // Reveal result screen at 6 seconds.
        // The video audio continues playing.

        if (player.time >= revealAt)
        {
            ShowMenu();

            return;
        }

        if (!player.texture)
            return;

        screen.texture = player.texture;
        screen.enabled = true;
    }

    // =====================================
    // VIDEO FINISHED NATURALLY
    // =====================================

    private void OnFinished(VideoPlayer source)
    {
        videoEnded = true;

        // Fallback for shorter videos.
        ShowMenu();
    }

    // =====================================
    // VIDEO ERROR
    // =====================================

    private void OnError(
        VideoPlayer source,
        string message)
    {
        Debug.LogError(message, this);

        OnFinished(source);
    }

    // =====================================
    // SHOW RESULT SCREEN
    // =====================================

    private void ShowMenu()
    {
        if (shown)
            return;

        shown = true;

        // Hide only the video image.
        // Do not stop or pause the video.
        // Audio continues naturally.

        screen.enabled = false;
        screen.texture = null;

        menu.gameObject.SetActive(true);

        StartCoroutine(Reveal());
    }

    // =====================================
    // RESULT SCREEN FADE IN
    // =====================================

    private IEnumerator Reveal()
    {
        float duration = buttonFadeDuration;

        for (
            float t = 0f;
            t < duration;
            t += Time.unscaledDeltaTime
        )
        {
            menu.alpha = Mathf.SmoothStep(
                0f,
                1f,
                t / duration
            );

            yield return null;
        }

        menu.alpha = 1f;

        menu.interactable = true;
        menu.blocksRaycasts = true;
    }

    // =====================================
    // RETRY AND QUIT
    // =====================================

    private IEnumerator Leave(bool quitting)
    {
        if (busy || !menu.interactable)
            yield break;

        if (!quitting &&
            !Application.CanStreamedLevelBeLoaded(
                retryScene
            ))
        {
            Debug.LogError(
                "Check Scene List: " + retryScene,
                this
            );

            yield break;
        }

        busy = true;

        menu.interactable = false;
        menu.blocksRaycasts = false;

        if (clickSFX)
            clicks.PlayOneShot(clickSFX);

        fade.gameObject.SetActive(true);

        // =================================
        // FADE TO BLACK
        // =================================

        for (
            float t = 0f;
            t < 0.5f;
            t += Time.unscaledDeltaTime
        )
        {
            fade.color = new Color(
                0f,
                0f,
                0f,
                t / 0.5f
            );

            yield return null;
        }

        fade.color = Color.black;

        // =================================
        // QUIT
        // =================================

        if (quitting)
        {
            // Allow remaining video audio
            // to finish before quitting.

            while (!videoEnded)
                yield return null;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif

            yield break;
        }

        // =================================
        // RETRY
        // =================================

        loading.gameObject.SetActive(true);

        loading.maxVisibleCharacters = 7;

        yield return null;

        AsyncOperation op =
            SceneManager.LoadSceneAsync(
                retryScene
            );

        if (op == null)
        {
            loading.gameObject.SetActive(false);

            fade.gameObject.SetActive(false);

            menu.interactable = true;
            menu.blocksRaycasts = true;

            busy = false;

            yield break;
        }

        op.allowSceneActivation = false;

        float elapsed = 0f;

        // =================================
        // ANIMATED LOADING DOTS
        // =================================

        while (!videoEnded ||
               elapsed < 1f ||
               op.progress < 0.9f)
        {
            loading.maxVisibleCharacters =
                7 + (int)(elapsed / 0.25f) % 4;

            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        RetryRequested = true;

        op.allowSceneActivation = true;
    }

    // =====================================
    // CLEANUP ROUNDED BUTTONS
    // =====================================

    private void OnDisable()
    {
        if (retry && retry.image)
            retry.image.overrideSprite = null;

        if (quit && quit.image)
            quit.image.overrideSprite = null;

        if (rounded)
            Free(rounded);

        if (texture)
            Free(texture);

        rounded = null;
        texture = null;
    }

    private void Free(UnityEngine.Object obj)
    {
        if (Application.IsPlaying(gameObject))
            Destroy(obj);
        else
            DestroyImmediate(obj);
    }

    // =====================================
    // CLEANUP VIDEO
    // =====================================

    private void OnDestroy()
    {
        if (player)
        {
            player.loopPointReached -= OnFinished;
            player.errorReceived -= OnError;
        }
    }
}