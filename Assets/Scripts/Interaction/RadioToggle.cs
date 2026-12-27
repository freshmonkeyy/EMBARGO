using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider2D))]
public class RadioToggle : MonoBehaviour, IPointerClickHandler
{
    [Header("Button Sound")]
    [Tooltip("Plays on every click, both on and off.")]
    public AudioClip buttonSound;

    [Range(0f, 1f)]
    public float buttonVolume = 1f;

    [Header("Button Look")]
    [Tooltip("How dark the button gets while the radio is on. 0 = off.")]
    [Range(0f, 1f)]
    public float pressedDarkness = 0.4f;

    [Header("Song")]
    [Tooltip("Loops forever, even while the radio is off.")]
    public AudioClip song;

    [Range(0f, 1f)]
    public float songVolume = 0.4f;

    [Min(0f)]
    public float fadeInTime = 1f;

    [Min(0f)]
    public float fadeOutTime = 1f;

    [Header("Settings")]
    [Tooltip("Tick this if the radio should already be on.")]
    public bool startOn = false;

    public bool IsOn { get; private set; }

    // The opening uses this to block clicks.
    public bool Locked { get; set; }

    private AudioSource songSource;
    private AudioSource buttonSource;

    private SpriteRenderer darkBox;
    private Sprite darkSprite;

    // How loud the radio is, before any black screen.
    private float songLevel;

    // The black screens used when someone gets arrested.
    private readonly List<CanvasGroup> blackScreens =
        new List<CanvasGroup>();

    // =====================================
    // SETUP
    // =====================================

    private void Awake()
    {
        songSource = CreateSource();
        songSource.clip = song;
        songSource.loop = true;
        songSource.volume = 0f;

        buttonSource = CreateSource();

        IsOn = startOn;

        CreateDarkBox();
        RefreshLook();
        FindBlackScreens();
    }

    private void Start()
    {
        // The song is always running.
        // OFF only means you can't hear it.
        if (song != null)
            songSource.Play();
    }

    private AudioSource CreateSource()
    {
        AudioSource source =
            gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.spatialBlend = 0f;

        return source;
    }

    // =====================================
    // BLACK SCREENS
    // Found automatically, nothing to drag in.
    // =====================================

    private void FindBlackScreens()
    {
        // You getting arrested by Kamil.
        foreach (KamilMaxWarningSequence kamil in
            FindObjectsByType<KamilMaxWarningSequence>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
        {
            AddBlackScreen(kamil.blackOverlay);
        }

        // Travelers getting arrested by the guard.
        foreach (EncounterDetainVisualSequence detain in
            FindObjectsByType<EncounterDetainVisualSequence>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
        {
            AddBlackScreen(detain.blackOverlay);
        }
    }

    private void AddBlackScreen(CanvasGroup screen)
    {
        if (screen != null &&
            !blackScreens.Contains(screen))
        {
            blackScreens.Add(screen);
        }
    }

    // 0 = normal screen, 1 = fully black.
    private float GetBlackness()
    {
        float darkest = 0f;

        foreach (CanvasGroup screen in blackScreens)
        {
            if (screen != null &&
                screen.gameObject.activeInHierarchy)
            {
                darkest = Mathf.Max(darkest, screen.alpha);
            }
        }

        return Mathf.Clamp01(darkest);
    }

    // =====================================
    // DARK BOX
    // Same size and place as the Box Collider 2D.
    // =====================================

    private void CreateDarkBox()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        SpriteRenderer radio = GetComponent<SpriteRenderer>();

        Vector2 min = box.offset - box.size * 0.5f;
        Vector2 max = box.offset + box.size * 0.5f;

        // Line it up with the radio's pixels.
        if (radio != null && radio.sprite != null)
        {
            min = SnapToPixel(min, radio.sprite);
            max = SnapToPixel(max, radio.sprite);
        }

        darkSprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f, 0f, 4f, 4f),
            new Vector2(0.5f, 0.5f),
            4f
        );

        GameObject obj = new GameObject("Button Dark");
        obj.layer = gameObject.layer;

        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = (min + max) * 0.5f;
        obj.transform.localScale = new Vector3(
            max.x - min.x,
            max.y - min.y,
            1f
        );

        darkBox = obj.AddComponent<SpriteRenderer>();
        darkBox.sprite = darkSprite;

        // Draw it right above the radio.
        if (radio != null)
        {
            darkBox.sharedMaterial = radio.sharedMaterial;
            darkBox.sortingLayerID = radio.sortingLayerID;
            darkBox.sortingOrder = radio.sortingOrder + 1;
            darkBox.maskInteraction = radio.maskInteraction;
        }
    }

    private Vector2 SnapToPixel(Vector2 point, Sprite sprite)
    {
        float ppu = sprite.pixelsPerUnit;
        Vector2 pivot = sprite.pivot;

        point.x = (Mathf.Round(
            point.x * ppu + pivot.x) - pivot.x) / ppu;

        point.y = (Mathf.Round(
            point.y * ppu + pivot.y) - pivot.y) / ppu;

        return point;
    }

    // Dark while ON, normal while OFF.
    private void RefreshLook()
    {
        darkBox.enabled = IsOn;
        darkBox.color = new Color(
            0f, 0f, 0f, pressedDarkness);
    }

    // =====================================
    // CLICK
    // =====================================

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (Locked)
            return;

        // Same rule as the stamps.
        if (InspectController.Instance != null &&
            InspectController.Instance.IsActive)
        {
            return;
        }

        IsOn = !IsOn;
        RefreshLook();

        if (buttonSound != null)
        {
            // Cut the last click, like the stamps.
            buttonSource.Stop();
            buttonSource.PlayOneShot(
                buttonSound,
                buttonVolume
            );
        }
    }

    // Fades the song out without a button click.
    public void TurnOff()
    {
        IsOn = false;
        RefreshLook();
    }

    // =====================================
    // FADE
    // =====================================

    private void Update()
    {
        float target = IsOn ? songVolume : 0f;
        float time = IsOn ? fadeInTime : fadeOutTime;

        if (time <= 0f)
        {
            songLevel = target;
        }
        else
        {
            songLevel = Mathf.MoveTowards(
                songLevel,
                target,
                Mathf.Max(songVolume, 0.01f) /
                    time * Time.unscaledDeltaTime
            );
        }

        // The song fades together with the black screen.
        songSource.volume =
            songLevel * (1f - GetBlackness());
    }

    private void OnDestroy()
    {
        if (darkSprite != null)
            Destroy(darkSprite);
    }
}