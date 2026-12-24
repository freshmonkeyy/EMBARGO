using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using TMPro;

[RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
public class EmbargoMainMenu : MonoBehaviour
{
    [Header("Menu")]
    public string nextScene = "InspectionScene";
    public Sprite embargoLogo;
    public TMP_FontAsset menuFont;

    [Header("Audio")]
    public AudioClip menuMusic;
    public AudioClip clickSFX;

    [Range(0f, 1f)]
    public float musicVolume = 0.45f;

    [Range(0f, 1f)]
    public float clickVolume = 0.7f;

    [Header("Transition")]
    [Min(0f)]
    public float fadeSeconds = 1f;

    [Header("Loading Screen")]
    [Min(0f)]
    public float minimumLoadingTime = 1.5f;

    [Min(0.05f)]
    public float dotInterval = 0.3f;

    [SerializeField, HideInInspector]
    private GameObject main = null;

    [SerializeField, HideInInspector]
    private Button play = null;

    [FormerlySerializedAs("showCredits")]
    [SerializeField, HideInInspector]
    private Button quit = null;

    [SerializeField, HideInInspector]
    private Image fade = null;

    [SerializeField, HideInInspector]
    private Image title = null;

    [SerializeField, HideInInspector]
    private TMP_Text titleText = null;

    private TMP_Text loadingText;

    private AudioSource music;
    private AudioSource clicks;

    private bool busy;

    private bool Ready =>
        main &&
        play &&
        quit &&
        fade &&
        title &&
        titleText;

    // =====================================
    // INITIALIZATION
    // =====================================

    private void Start()
    {
        if (!Ready)
        {
            Debug.LogError(
                "Run Build EMBARGO Menu first.",
                this
            );

            return;
        }

        ApplyMenu();

        CreateLoadingText();

        // Background music
        music = gameObject.AddComponent<AudioSource>();

        music.clip = menuMusic;
        music.loop = true;
        music.volume = musicVolume;

        if (menuMusic)
            music.Play();

        // Button sound
        clicks = gameObject.AddComponent<AudioSource>();

        clicks.volume = clickVolume;

        // Button listeners
        play.onClick.AddListener(
            () => Begin(false)
        );

        quit.onClick.AddListener(
            () => Begin(true)
        );
    }

    // =====================================
    // APPLY MENU SETTINGS
    // =====================================

    private void ApplyMenu()
    {
        // Compatibility with previous menu.
        var oldPanel = transform.Find(
            "MenuRoot/CreditsPanel"
        );

        if (oldPanel)
            oldPanel.gameObject.SetActive(false);

        quit.gameObject.name = "QUIT";

        quit.GetComponent<TMP_Text>().text = "QUIT";

        main.SetActive(true);

        fade.gameObject.SetActive(false);

        // Disable previous studio logo.
        var oldLogo = fade.transform.Find(
            "MonkeyLogo"
        );

        if (oldLogo)
            oldLogo.gameObject.SetActive(false);

        title.sprite = embargoLogo;

        title.gameObject.SetActive(
            embargoLogo != null
        );

        titleText.gameObject.SetActive(
            embargoLogo == null
        );

        if (menuFont)
        {
            foreach (var label in
                main.GetComponentsInChildren<TMP_Text>(true))
            {
                label.font = menuFont;
            }
        }
    }

    // =====================================
    // AUTOMATIC LOADING TEXT
    // =====================================

    private void CreateLoadingText()
    {
        GameObject obj = new GameObject(
            "LoadingText",
            typeof(RectTransform)
        );

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.SetParent(
            fade.transform,
            false
        );

        rect.anchorMin =
            new Vector2(0.5f, 0.5f);

        rect.anchorMax =
            new Vector2(0.5f, 0.5f);

        rect.sizeDelta =
            new Vector2(260, 36);

        rect.anchoredPosition = Vector2.zero;

        loadingText =
            obj.AddComponent<TextMeshProUGUI>();

        if (menuFont)
            loadingText.font = menuFont;

        loadingText.text = "LOADING...";

        loadingText.fontSize = 16;

        loadingText.alignment =
            TextAlignmentOptions.Center;

        loadingText.color = Color.white;

        loadingText.raycastTarget = false;

        obj.SetActive(false);
    }

    // =====================================
    // PLAY AND QUIT BUTTONS
    // =====================================

    private void Begin(bool quitting)
    {
        if (busy)
            return;

        if (!quitting &&
            (string.IsNullOrWhiteSpace(nextScene) ||
             !Application.CanStreamedLevelBeLoaded(nextScene)))
        {
            Debug.LogError(
                "Check the build scene list for " +
                nextScene,
                this
            );

            return;
        }

        busy = true;

        // Prevent duplicate clicks.
        play.interactable = false;
        quit.interactable = false;

        if (clickSFX)
            clicks.PlayOneShot(clickSFX);

        StartCoroutine(
            Transition(quitting)
        );
    }

    // =====================================
    // FADE TRANSITION
    // =====================================

    private IEnumerator Transition(bool quitting)
    {
        fade.gameObject.SetActive(true);

        float volume = music.volume;

        // Fade screen and music together.
        for (
            float t = 0f;
            t < fadeSeconds;
            t += Time.unscaledDeltaTime
        )
        {
            float alpha = Mathf.SmoothStep(
                0f,
                1f,
                t / fadeSeconds
            );

            fade.color = new Color(
                0f,
                0f,
                0f,
                alpha
            );

            music.volume =
                volume * (1f - alpha);

            yield return null;
        }

        // Completely black screen.
        fade.color = Color.black;

        music.Stop();

        // =================================
        // QUIT GAME
        // =================================

        if (quitting)
        {
            yield return null;

            while (clicks.isPlaying)
                yield return null;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif

            yield break;
        }

        // =================================
        // SHOW LOADING TEXT
        // =================================

        loadingText.maxVisibleCharacters = 8;

        loadingText.gameObject.SetActive(true);

        // Allow loading text to render first.
        yield return null;

        // =================================
        // ASYNCHRONOUS SCENE LOADING
        // =================================

        AsyncOperation load =
            SceneManager.LoadSceneAsync(nextScene);

        if (load == null)
        {
            loadingText.gameObject.SetActive(false);

            fade.gameObject.SetActive(false);

            play.interactable = true;
            quit.interactable = true;

            music.volume = volume;

            if (menuMusic)
                music.Play();

            busy = false;

            Debug.LogError(
                "Could not load " + nextScene,
                this
            );

            yield break;
        }

        // Prevent immediate scene activation.
        load.allowSceneActivation = false;

        float elapsed = 0f;

        float interval = Mathf.Max(
            0.05f,
            dotInterval
        );

        // =================================
        // ANIMATED LOADING DOTS
        // =================================

        while (!load.isDone)
        {
            // 8 characters = LOADING.
            // 9 characters = LOADING..
            // 10 characters = LOADING...

            loadingText.maxVisibleCharacters =
                8 + (int)(elapsed / interval) % 3;

            // Wait for minimum loading duration
            // and button SFX completion.
            if (!load.allowSceneActivation &&
                elapsed >= minimumLoadingTime &&
                !clicks.isPlaying)
            {
                load.allowSceneActivation = true;
            }

            yield return null;

            elapsed += Time.unscaledDeltaTime;
        }
    }

#if UNITY_EDITOR

    // =====================================
    // AUTOMATIC MENU GENERATOR
    // =====================================

    [ContextMenu("Build EMBARGO Menu")]
    private void BuildMenu()
    {
        if (Application.isPlaying)
            return;

        // Update existing generated menu.
        if (Ready)
        {
            UnityEditor.Undo.RegisterFullObjectHierarchyUndo(
                gameObject,
                "Update EMBARGO Menu"
            );

            ApplyMenu();

            return;
        }

        if (transform.childCount != 0)
        {
            Debug.LogWarning(
                "Use an empty Canvas for a new menu.",
                this
            );

            return;
        }

        var canvas = GetComponent<Canvas>();

        var scaler = GetComponent<CanvasScaler>();

        UnityEditor.Undo.RecordObjects(
            new UnityEngine.Object[]
            {
                this,
                canvas,
                scaler
            },
            "Build EMBARGO Menu"
        );

        // Canvas settings
        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(480, 270);

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight = 1f;

        // =================================
        // BACKGROUND
        // =================================

        var root = Box(
            transform,
            "MenuRoot"
        );

        var bg = Box(
            root,
            "Background"
        ).gameObject.AddComponent<Image>();

        bg.color = Color.black;
        bg.raycastTarget = false;

        // =================================
        // MAIN MENU
        // =================================

        main = Box(
            root,
            "MainMenuPanel"
        ).gameObject;

        title = Box(
            main.transform,
            "EmbargoLogo",
            60,
            320,
            48
        ).gameObject.AddComponent<Image>();

        title.preserveAspect = true;

        // Fallback title
        titleText = Label(
            "TitleFallback",
            "EMBARGO",
            60,
            38,
            320,
            50
        );

        // PLAY
        play = MakeButton(
            "PLAY",
            -13
        );

        // QUIT
        quit = MakeButton(
            "QUIT",
            -45
        );

        // =================================
        // FADE OVERLAY
        // =================================

        fade = Box(
            root,
            "FadeOverlay"
        ).gameObject.AddComponent<Image>();

        fade.color = Color.black;

        ApplyMenu();

        UnityEditor.Undo.RegisterCreatedObjectUndo(
            root.gameObject,
            "Build EMBARGO Menu"
        );

        UnityEditor.EditorUtility.SetDirty(this);
    }

    // =====================================
    // CREATE RECT TRANSFORM
    // =====================================

    private RectTransform Box(
        Transform parent,
        string id,
        float y = 0,
        float w = 0,
        float h = 0)
    {
        var r = new GameObject(
            id,
            typeof(RectTransform)
        ).GetComponent<RectTransform>();

        r.SetParent(parent, false);

        if (w == 0)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;

            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }
        else
        {
            r.anchorMin =
                new Vector2(0.5f, 0.5f);

            r.anchorMax =
                new Vector2(0.5f, 0.5f);

            r.sizeDelta = new Vector2(w, h);

            r.anchoredPosition =
                new Vector2(0, y);
        }

        return r;
    }

    // =====================================
    // CREATE TEXT
    // =====================================

    private TMP_Text Label(
        string id,
        string text,
        float y,
        int size,
        int w,
        int h)
    {
        var label = Box(
            main.transform,
            id,
            y,
            w,
            h
        ).gameObject.AddComponent<TextMeshProUGUI>();

        label.text = text;
        label.fontSize = size;

        label.alignment =
            TextAlignmentOptions.Center;

        label.color = Color.white;

        label.raycastTarget = false;

        return label;
    }

    // =====================================
    // CREATE BUTTON
    // =====================================

    private Button MakeButton(
        string caption,
        float y)
    {
        var label = Label(
            caption,
            caption,
            y,
            15,
            110,
            24
        );

        label.raycastTarget = true;

        var button =
            label.gameObject.AddComponent<Button>();

        button.targetGraphic = label;

        var c = button.colors;

        c.normalColor =
            new Color(1, 1, 1, 0.65f);

        c.highlightedColor = Color.white;

        c.selectedColor = Color.white;

        c.pressedColor =
            new Color(1, 1, 1, 0.4f);

        c.fadeDuration = 0.1f;

        button.colors = c;

        return button;
    }

#endif
}