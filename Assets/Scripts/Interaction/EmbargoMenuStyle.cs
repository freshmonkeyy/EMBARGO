using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
[RequireComponent(typeof(EmbargoMainMenu))]
[DefaultExecutionOrder(1000)]
public class EmbargoMenuStyle : MonoBehaviour
{
    [Header("Button Settings")]
    public Vector2 buttonSize = new Vector2(107, 21);

    public float playY = -13f;
    public float gap = 8f;
    public float cornerRadius = 3.5f;
    public float buttonFontSize = 14f;

    [Header("Loading Settings")]
    public Vector2 loadingMargin = new Vector2(14, 10);

    public float loadingFontSize = 13f;

    private Texture2D texture;
    private Sprite background;

    // =====================================
    // INITIALIZATION
    // =====================================

    private void Start()
    {
        Transform panel = transform.Find(
            "MenuRoot/MainMenuPanel"
        );

        Transform loading = transform.Find(
            "MenuRoot/FadeOverlay/LoadingText"
        );

        if (!panel || !loading)
        {
            Debug.LogError(
                "Check MainMenuCanvas and run Build EMBARGO Menu.",
                this
            );

            return;
        }

        // =================================
        // LOADING TEXT - BOTTOM RIGHT
        // =================================

        TMP_Text text = loading.GetComponent<TMP_Text>();

        RectTransform r = text.rectTransform;

        r.anchorMin = new Vector2(1f, 0f);
        r.anchorMax = new Vector2(1f, 0f);
        r.pivot = new Vector2(1f, 0f);

        r.sizeDelta = new Vector2(160, 24);

        r.anchoredPosition = new Vector2(
            -loadingMargin.x,
            loadingMargin.y
        );

        text.alignment =
            TextAlignmentOptions.BottomRight;

        text.fontSize = loadingFontSize;

        // =================================
        // BUTTONS
        // =================================

        background = CreateBackground();

        StyleButton(
            panel,
            "PLAY",
            playY
        );

        StyleButton(
            panel,
            "QUIT",
            playY - buttonSize.y - gap
        );
    }

    // =====================================
    // STYLE BUTTON
    // =====================================

    private void StyleButton(
        Transform panel,
        string id,
        float y)
    {
        Transform item = panel.Find(id);

        if (!item)
            return;

        Button button = item.GetComponent<Button>();

        TMP_Text label = item.GetComponent<TMP_Text>();

        if (!button || !label)
            return;

        // =================================
        // BUTTON POSITION AND SIZE
        // =================================

        RectTransform rect = label.rectTransform;

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.sizeDelta = buttonSize;

        rect.anchoredPosition =
            new Vector2(0f, y);

        // =================================
        // CREATE BACKGROUND
        // =================================

        GameObject obj = new GameObject(
            id + "_Background",
            typeof(RectTransform)
        );

        Image image = obj.AddComponent<Image>();

        RectTransform bg = image.rectTransform;

        bg.SetParent(panel, false);

        // Keep background behind the text.
        bg.SetAsFirstSibling();

        bg.anchorMin = new Vector2(0.5f, 0.5f);
        bg.anchorMax = new Vector2(0.5f, 0.5f);
        bg.pivot = new Vector2(0.5f, 0.5f);

        bg.sizeDelta = buttonSize;

        bg.anchoredPosition = rect.anchoredPosition;

        image.sprite = background;

        image.raycastTarget = false;

        // =================================
        // TEXT APPEARANCE
        // =================================

        button.transition =
            Selectable.Transition.None;

        button.targetGraphic = image;

        label.color = Color.white;

        label.canvasRenderer.SetColor(
            Color.white
        );

        label.raycastTarget = true;

        label.alignment =
            TextAlignmentOptions.Center;

        label.fontSize = buttonFontSize;

        // =================================
        // BUTTON COLORS
        // =================================

        ColorBlock c = button.colors;

        // Normal - #202020
        c.normalColor =
            new Color32(32, 32, 32, 255);

        // Hover - #373737
        c.highlightedColor =
            new Color32(55, 55, 55, 255);

        // Selected
        c.selectedColor =
            c.highlightedColor;

        // Pressed - #131313
        c.pressedColor =
            new Color32(19, 19, 19, 255);

        c.disabledColor = c.normalColor;

        c.colorMultiplier = 1f;

        c.fadeDuration = 0.1f;

        button.colors = c;

        image.canvasRenderer.SetColor(
            c.normalColor
        );

        button.transition =
            Selectable.Transition.ColorTint;
    }

    // =====================================
    // GENERATE ROUNDED RECTANGLE
    // =====================================

    private Sprite CreateBackground()
    {
        const int scale = 4;

        int w = Mathf.Max(
            1,
            Mathf.RoundToInt(buttonSize.x * scale)
        );

        int h = Mathf.Max(
            1,
            Mathf.RoundToInt(buttonSize.y * scale)
        );

        float radius = Mathf.Clamp(
            cornerRadius * scale,
            0f,
            Mathf.Min(w, h) / 2f
        );

        texture = new Texture2D(
            w,
            h,
            TextureFormat.RGBA32,
            false
        );

        texture.filterMode = FilterMode.Bilinear;

        texture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Max(
                    0f,
                    Mathf.Abs(x + 0.5f - w / 2f)
                    - w / 2f + radius
                );

                float dy = Mathf.Max(
                    0f,
                    Mathf.Abs(y + 0.5f - h / 2f)
                    - h / 2f + radius
                );

                float alpha = radius == 0f
                    ? 1f
                    : Mathf.Clamp01(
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

        return Sprite.Create(
            texture,
            new Rect(0, 0, w, h),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect
        );
    }

    // =====================================
    // CLEANUP
    // =====================================

    private void OnDestroy()
    {
        if (background)
            Destroy(background);

        if (texture)
            Destroy(texture);
    }
}