using UnityEngine;
using UnityEngine.UI;

// Put this on GameSystems.
// Davey arrives: vignette and creepy ambience fade in.
// Davey leaves: both fade out.
public class DaveyAtmosphere : MonoBehaviour
{
    [Header("Creepy Ambience")]
    public AudioClip ambience;

    [Range(0f, 1f)]
    public float ambienceVolume = 0.5f;

    [Header("Vignette")]
    [Tooltip("How dark the edges get.")]
    [Range(0f, 1f)]
    public float darkness = 0.8f;

    [Tooltip("Lower = the dark reaches closer to the middle.")]
    [Range(0.1f, 0.9f)]
    public float clearCenter = 0.5f;

    [Header("Fade")]
    [Min(0.01f)]
    public float fadeInTime = 3f;

    [Min(0.01f)]
    public float fadeOutTime = 2f;

    [Header("Player Shaking")]
    [Tooltip("How many pixels the screen trembles. 0 = off.")]
    [Min(0)]
    public int shakePixels = 1;

    [Tooltip("Lower = slow and uneasy. Higher = fast and panicked.")]
    [Min(0f)]
    public float shakeSpeed = 6f;

    public int pixelsPerUnit = 16;

    [Header("Found Automatically If Empty")]
    public DaveyArrival daveyArrival;
    public DaveyEnding daveyEnding;
    public ViewSwitcher viewSwitcher;

    // 0 = normal, 1 = full effect.
    private float strength;

    private bool daveyCame;
    private AudioSource source;
    private RawImage vignette;
    private Texture2D texture;

    private Transform cam;
    private Vector3 shakeOffset;

    // =====================================
    // SETUP
    // =====================================

    private void Start()
    {
        if (daveyArrival == null)
        {
            daveyArrival = FindFirstObjectByType<DaveyArrival>(
                FindObjectsInactive.Include);
        }

        if (daveyEnding == null)
        {
            daveyEnding = FindFirstObjectByType<DaveyEnding>(
                FindObjectsInactive.Include);
        }

        if (viewSwitcher == null)
            viewSwitcher = FindFirstObjectByType<ViewSwitcher>();

        if (Camera.main != null)
            cam = Camera.main.transform;

        if (daveyArrival == null)
        {
            Debug.LogWarning(
                "DaveyAtmosphere: Davey Arrival is missing.",
                this
            );
        }

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }

    // =====================================
    // FADE
    // =====================================

    private void Update()
    {
        bool here = IsDaveyHere();

        float time = here ? fadeInTime : fadeOutTime;

        strength = Mathf.MoveTowards(
            strength,
            here ? 1f : 0f,
            Time.deltaTime / Mathf.Max(0.01f, time)
        );

        float eased = Mathf.SmoothStep(0f, 1f, strength);

        UpdateVignette(eased);
        UpdateAmbience(eased);
        UpdateShake(eased);
    }

    private bool IsDaveyHere()
    {
        if (daveyArrival == null ||
            daveyArrival.character == null ||
            !daveyArrival.character.gameObject.activeInHierarchy)
        {
            daveyCame = false;
            return false;
        }

        // Starts the moment he starts walking in.
        if (daveyArrival.IsRunning)
            daveyCame = true;

        // Ends the moment he starts to leave.
        if (daveyEnding != null &&
            (daveyEnding.IsRunning || daveyEnding.HasFinished))
        {
            return false;
        }

        return daveyCame;
    }

    private void UpdateAmbience(float amount)
    {
        if (ambience == null)
            return;

        if (amount > 0f && !source.isPlaying)
        {
            source.clip = ambience;
            source.Play();
        }

        source.volume = ambienceVolume * amount;

        if (amount <= 0f && source.isPlaying)
            source.Stop();
    }

    // =====================================
    // VIGNETTE
    // Made by the script, so there is nothing to import.
    // =====================================

    private void UpdateVignette(float amount)
    {
        if (amount > 0f && vignette == null)
            CreateVignette();

        if (vignette == null)
            return;

        vignette.enabled = amount > 0f;
        vignette.color = new Color(
            0f, 0f, 0f, darkness * amount);
    }

    private void CreateVignette()
    {
        GameObject canvasObject =
            new GameObject("Davey Vignette");

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // Behind the dialogue and buttons.
        canvas.sortingOrder = -10;

        GameObject imageObject = new GameObject("Image");
        imageObject.transform.SetParent(
            canvasObject.transform, false);

        vignette = imageObject.AddComponent<RawImage>();
        vignette.raycastTarget = false;

        RectTransform rect = vignette.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        texture = CreateTexture();
        vignette.texture = texture;
    }

    private Texture2D CreateTexture()
    {
        // Low resolution on purpose, for chunky pixels.
        const int height = 186;
        const int levels = 6;

        float screen =
            (float)Screen.width / Mathf.Max(1, Screen.height);

        // The game picture is 4:3, even on a wide screen.
        float game = Mathf.Min(screen, 4f / 3f);

        int width = Mathf.Max(
            1, Mathf.RoundToInt(height * screen));

        int[] pattern =
        {
             0,  8,  2, 10,
            12,  4, 14,  6,
             3, 11,  1,  9,
            15,  7, 13,  5
        };

        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float nx = Mathf.Abs(
                    ((x + 0.5f) / width - 0.5f) *
                    2f * screen / game);

                float ny = Mathf.Abs(
                    ((y + 0.5f) / height - 0.5f) * 2f);

                nx = Mathf.Min(nx, 1f);

                float distance = Mathf.Pow(
                    Mathf.Pow(nx, 2.5f) +
                    Mathf.Pow(ny, 2.5f),
                    0.4f);

                float value = Mathf.SmoothStep(
                    0f, 1f,
                    Mathf.InverseLerp(
                        clearCenter, 1.25f, distance));

                // Pixel art dithering instead of a smooth blur.
                float dither =
                    (pattern[(y % 4) * 4 + x % 4] + 0.5f) / 16f;

                value = Mathf.Clamp01(
                    Mathf.Floor(value * levels + dither) /
                    levels);

                pixels[y * width + x] = new Color32(
                    255, 255, 255,
                    (byte)Mathf.RoundToInt(value * 255f));
            }
        }

        Texture2D result = new Texture2D(
            width, height, TextureFormat.RGBA32, false);

        result.filterMode = FilterMode.Point;
        result.wrapMode = TextureWrapMode.Clamp;
        result.SetPixels32(pixels);
        result.Apply();

        return result;
    }

    // =====================================
    // PLAYER SHAKING
    // Constant and subtle. Fades in and out with Davey.
    // =====================================

    private void UpdateShake(float amount)
    {
        bool still =
            amount <= 0f ||
            shakePixels <= 0 ||
            (viewSwitcher != null && viewSwitcher.IsMoving);

        if (still)
        {
            SetShake(Vector3.zero);
            return;
        }

        float time = Time.time * shakeSpeed;

        SetShake(new Vector3(
            Tremble(time, 0f, amount),
            Tremble(time, 50f, amount),
            0f));
    }

    // Smooth random movement in whole pixels,
    // so the art stays sharp.
    private float Tremble(
        float time, float seed, float amount)
    {
        float noise =
            Mathf.PerlinNoise(time, seed) * 2f - 1f;

        float pixels = Mathf.Clamp(
            Mathf.Round(noise * 1.5f * shakePixels * amount),
            -shakePixels,
            shakePixels);

        return pixels / Mathf.Max(1, pixelsPerUnit);
    }

    // Only adds the shake, so the camera
    // always ends up back where it was.
    private void SetShake(Vector3 offset)
    {
        if (cam == null || offset == shakeOffset)
            return;

        cam.localPosition += offset - shakeOffset;
        shakeOffset = offset;
    }

    private void OnDisable()
    {
        SetShake(Vector3.zero);
    }

    private void OnDestroy()
    {
        if (texture != null)
            Destroy(texture);
    }
}