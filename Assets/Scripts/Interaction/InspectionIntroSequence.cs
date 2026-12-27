using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class InspectionIntroSequence : MonoBehaviour
{
    [Header("Existing Systems")]
    public DialogueManager dialogue;
    public SpriteRenderer radio;
    public ViewSwitchButton toCargo;
    public ViewSwitchButton toBooth;
    public Behaviour[] lockDuringIntro = new Behaviour[0];

    [Header("Scene Objects")]
    public GameObject greenLight;
    public GameObject kamil;
    public GameObject kamilCargo;

    [Header("Opening Fade")]
    [Tooltip("Found automatically. Uses the same black screen as Kamil's max warning.")]
    public CanvasGroup blackOverlay;

    [Tooltip("Seconds to go from black to the booth.")]
    [Min(0f)] public float fadeInDuration = 3f;

    [Tooltip("Seconds of nothing between the fade and the first knock.")]
    [Min(0f)] public float delayBeforeKnock = 2f;

    [Header("Guard Hand")]
    public SpriteRenderer guardVisual;

    [Tooltip("0 Enter, 1 In view, 2 Pull back, 3 CONTACT, 4 Recoil")]
    public Sprite[] handFrames = new Sprite[0];

    [Min(1f)] public float handFps = 12f;
    [Range(-1f, 1f)] public float knockPan = 0.6f;

    [Tooltip("Shakes on every knock. Use Glass.")]
    public Transform glassToShake;

    [Tooltip("How many pixels the glass shakes.")]
    [Min(0)] public int shakePixels = 1;

    [Header("Wrong Radio Joke")]
    [Tooltip("The music radio. Found automatically.")]
    public RadioToggle musicRadio;

    [Tooltip("Seconds the song plays before the guard yells.")]
    [Min(0f)] public float wrongRadioTime = 4f;

    [Header("Audio")]
    [Tooltip("ONE single knock. The script plays it three times.")]
    public AudioClip knock;
    public AudioClip radioClick;
    public AudioClip explosion;
    [Range(0f, 1f)] public float knockVolume = 1f;
    [Range(0f, 1f)] public float radioClickVolume = 1f;
    [Range(0f, 1f)] public float explosionVolume = 1f;

    [Header("Explosion Camera Shake")]
    [Tooltip("How many pixels the camera shakes. 0 = off.")]
    [Min(0)] public int cameraShakePixels = 2;
    [Min(0f)] public float cameraShakeTime = 0.3f;

    [Header("Explosion Birds")]
    public SpriteRenderer birdsVisual;

    [Tooltip("tree_birds_0 to tree_birds_4, in order.")]
    public Sprite[] explosionTreeFrames = new Sprite[0];
    [Min(1f)] public float birdFps = 8f;

    [Header("Kamil Walk")]
    [Tooltip("Found automatically. Kamil copies its start point, speed and brightness.")]
    public KamilMaxWarningSequence kamilWalkSettings;

    [Header("Dialogue")]
    public DialogueLine[] guardLines = Lines(
        "Oy! Turn on the <b>RADIO</b>! We're all ready except for you!");

    [Tooltip("After the player turns on the wrong radio.")]
    public DialogueLine[] wrongRadioLines = Lines(
        "I meant the WALKIE-TALKIE!");

    public DialogueLine[] radioLines = Lines(
        "New kid, you there? Bird's Eye here. Welcome to Scarrow.",
        "Wait. Nobody trained you?",
        "Check the passport against the visa cover letter.",
        "Truckers need a customs declaration, too.",
        "Hold on. Dispatch, this is Bird's Eye. Bearing zero-four-fi-");

    [Tooltip("Right after the explosion, before Kamil walks in.")]
    public DialogueLine[] kamilLinesOffscreen = Lines(
        "Copy that, Bird's Eye! We felt it down here!",
        "<b>EVERYBODY DOWN!</b> Heads down, stay down!",
        "Booth! Don't move! I'm coming to you!");

    [Tooltip("After Kamil has walked in.")]
    [FormerlySerializedAs("kamilLines")]
    public DialogueLine[] kamilLinesOnscreen = Lines(
        "Still breathing? Good.",
        "Private Kamil. Bird's Eye is busy, so you're stuck with me.",
        "On your feet, Fish. Head <b>left</b> to the cargo stand.");

    public DialogueLine[] cargoLines = Lines(
        "Compare the scale reading with the customs declaration.",
        "If the weight doesn't match, question the driver.",
        "Careful with that knife. Damage the goods and it's on you.",
        "Back to the booth. Head right, Fish.");

    [Tooltip("Back at the booth, before Kamil leaves.")]
    [FormerlySerializedAs("finalLines")]
    public DialogueLine[] kamilFinalLines = Lines(
        "That's all I've got. Bird's Eye will walk you through the rest.",
        "Three warnings, and <color=#FF4B4B><b>SECURITY COMES FOR YOU</b></color>.",
        "Stay sharp, Fish.");

    [Tooltip("Bird's Eye on the radio, after Kamil has left.")]
    public DialogueLine[] radioFinalLines = Lines(
        "Kid. You still there? ...Good. We're not done.",
        "Hit <b>INSPECT</b>. Click a detail on one document, then the same detail on <b>another</b>.",
        "<color=#4BE06A><b>MATCHING DATA</b></color>? That part's clean. <color=#FF4B4B><b>DISCREPANCY DETECTED</b></color>? <b>Got 'em.</b>",
        "Now <b>CONFRONT</b> them. Turn <b>INSPECT</b> off, click their <b>FACE</b>, and make them tell you <b>why</b>.",
        "That <b>GUIDEBOOK</b> on your desk? That's your <b>lifeline</b>. Every rule is in there. Click the page <b>edges</b> to flip through it.",
        "Something illegal? <b>INSPECT</b> it against the <b>RULE</b> in the guidebook. Question them, then click the <b>GUARD</b>.",
        "Made your call? <b>STAMP</b> the passport, then drag <b>every</b> document back through the window.",
        "First one's coming. Don't let me down, kid. Bird's Eye, out.");

    // Order of the hand drawings. -1 = no hand.
    // Drawing 3 is the contact, so it plays the knock.
    private const int ContactFrame = 3;

    private static readonly int[] KnockOrder =
        { -1, 0, 1, 2, 3, 4, 2, 3, 4, 2, 3, 4, 4, 1, 0, -1 };

    private AudioSource sfx;
    private Camera cam;
    private int ppu;
    private bool walkiePressed;

    private readonly List<Behaviour> locked = new List<Behaviour>();
    private bool cargoButtonState;
    private bool boothButtonState;

    private static DialogueLine[] Lines(params string[] lines)
    {
        return System.Array.ConvertAll(
            lines,
            text => new DialogueLine { text = text });
    }

    // =====================================
    // MAIN SEQUENCE
    // Called by EncounterManager.
    // =====================================

    public IEnumerator Play(ViewSwitcher view)
    {
        cam = Camera.main;

        string problem = FindProblem(view);

        if (problem != null)
        {
            Debug.LogError("INTRO SKIPPED: " + problem, this);
            yield break;
        }

        ppu = Mathf.Max(1, view.pixelsPerUnit);

        // Start fully black, before the first frame is shown.
        FindKamilSettings();
        SetBlack(1f);

        if (!sfx)
            sfx = gameObject.AddComponent<AudioSource>();

        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        // Starting state.
        LockControls();
        HideIntroObjects();

        if (greenLight) greenLight.SetActive(false);

        try
        {
            // 01. Slow fade in, then a quiet empty booth.
            yield return FadeIn();
            yield return new WaitForSecondsRealtime(delayBeforeKnock);

            // 02. Guard knocks, then speaks.
            yield return PlayKnock();
            yield return dialogue.PlayDialogue(guardLines);
            yield return null;

            // 03. The player picks the radio or the walkie-talkie.
            // The song keeps playing until the player turns it off.
            yield return WaitForWalkie();

            if (greenLight) greenLight.SetActive(true);

            // 04. Radio click first, then Bird's Eye.
            yield return PlayBirdsEye(radioLines);

            // 05. Explosion: birds fly out and the camera shakes.
            Sound(explosion, explosionVolume);
            StartCoroutine(PlayBirds());
            yield return ShakeCamera();
            yield return new WaitForSecondsRealtime(0.3f);

            // 06. Kamil shouts from off-screen.
            if (kamilLinesOffscreen.Length > 0)
                yield return dialogue.PlayDialogue(kamilLinesOffscreen);

            // 07-08. Kamil enters right, speaks, leaves left.
            yield return Walk(kamil, 1, true);
            yield return dialogue.PlayDialogue(kamilLinesOnscreen);
            yield return Walk(kamil, -1, false);

            // 09. Kamil is already waiting at cargo.
            kamilCargo.SetActive(true);
            toCargo.enabled = true;

            yield return new WaitUntil(
                () => view.IsCargo && !view.IsMoving);

            toCargo.enabled = false;

            // 10-11. Cargo tutorial, then he exits right.
            yield return dialogue.PlayDialogue(cargoLines);
            yield return Walk(kamilCargo, 1, false);

            // 12. Kamil is already waiting at the booth.
            kamil.SetActive(true);
            toBooth.enabled = true;

            yield return new WaitUntil(
                () => !view.IsCargo && !view.IsMoving);

            toBooth.enabled = false;

            // 13-14. Kamil's last words, then he exits right.
            yield return dialogue.PlayDialogue(kamilFinalLines);
            yield return Walk(kamil, 1, false);

            // 15. Bird's Eye finishes the briefing on the radio.
            if (radioFinalLines.Length > 0)
                yield return PlayBirdsEye(radioFinalLines);
        }
        finally
        {
            // Restore normal gameplay.
            SetBlack(0f);

            HideIntroObjects();
            UnlockControls();
        }

        // 16. EncounterManager loads Lance.
    }

    // =====================================
    // WRONG RADIO JOKE
    // =====================================

    private IEnumerator WaitForWalkie()
    {
        // The player can pick either one:
        // Radio first = the guard yells, then the walkie-talkie.
        // Walkie-talkie first = no joke, straight to Bird's Eye.
        walkiePressed = false;

        if (musicRadio)
        {
            musicRadio.Locked = false;

            bool started = false;
            float elapsed = 0f;

            while (elapsed < wrongRadioTime || !started)
            {
                // Picked the right one, so the joke is thrown away.
                if (WalkieClicked())
                    yield break;

                if (musicRadio.IsOn)
                    started = true;

                if (started)
                    elapsed += Time.unscaledDeltaTime;

                yield return null;
            }

            yield return dialogue.PlayDialogue(wrongRadioLines);
            yield return null;
        }
        else
        {
            Debug.LogError(
                "INTRO: Music Radio is missing, so the joke was skipped. " +
                "Put RadioToggle on BoothTools > Radio.",
                this);
        }

        walkiePressed = false;

        while (!WalkieClicked())
            yield return null;
    }

    // Fresh press AND release on the walkie-talkie.
    private bool WalkieClicked()
    {
        if (Input.GetMouseButtonDown(0))
            walkiePressed = OverRadio();

        return walkiePressed &&
               Input.GetMouseButtonUp(0) &&
               OverRadio();
    }

    // =====================================
    // RETRY
    // Same fade and gap as the opening, without the tutorial.
    // Called by EncounterManager.
    // =====================================

    public IEnumerator PlayRetryFade()
    {
        FindKamilSettings();
        SetBlack(1f);
        LockControls();
        HideIntroObjects();

        try
        {
            yield return FadeIn();
            yield return new WaitForSecondsRealtime(delayBeforeKnock);
        }
        finally
        {
            SetBlack(0f);
            UnlockControls();
        }
    }

    // =====================================
    // LOCK CONTROLS
    // Everything stays VISIBLE but can't be clicked.
    // =====================================

    private void LockControls()
    {
        locked.Clear();

        if (!musicRadio)
        {
            musicRadio = FindFirstObjectByType<RadioToggle>(
                FindObjectsInactive.Include);
        }

        if (musicRadio) musicRadio.Locked = true;

        foreach (Behaviour b in lockDuringIntro)
        {
            if (!b) continue;

            // Turning off a picture would hide it,
            // so turn off the button on it instead.
            if (b is Graphic || b is Canvas || b is CanvasGroup)
            {
                foreach (Selectable s in
                    b.GetComponentsInChildren<Selectable>(true))
                {
                    Lock(s);
                }
            }
            else
            {
                Lock(b);
            }
        }

        // The Inspect button is always locked and always visible.
        InspectController inspect = InspectController.Instance;

        if (inspect && inspect.inspectButtonImage)
        {
            Image picture = inspect.inspectButtonImage;
            picture.enabled = true;
            Lock(picture.GetComponentInParent<Button>(true));
        }

        if (toCargo)
        {
            cargoButtonState = toCargo.enabled;
            toCargo.enabled = false;
        }

        if (toBooth)
        {
            boothButtonState = toBooth.enabled;
            toBooth.enabled = false;
        }
    }

    private void Lock(Behaviour b)
    {
        if (!b || !b.enabled) return;

        // The music radio has its own lock, so it can still fade.
        if (b is RadioToggle) return;

        // Never lock the dialogue's own Next button.
        if (dialogue && b == dialogue.nextButton) return;

        b.enabled = false;
        locked.Add(b);
    }

    private void UnlockControls()
    {
        foreach (Behaviour b in locked)
            if (b) b.enabled = true;

        locked.Clear();

        if (musicRadio) musicRadio.Locked = false;

        if (toCargo) toCargo.enabled = cargoButtonState;
        if (toBooth) toBooth.enabled = boothButtonState;
    }

    private void HideIntroObjects()
    {
        if (kamil) kamil.SetActive(false);
        if (kamilCargo) kamilCargo.SetActive(false);
        if (guardVisual) guardVisual.gameObject.SetActive(false);
        if (birdsVisual) birdsVisual.gameObject.SetActive(false);
    }

    private void FindKamilSettings()
    {
        // Same walk as the maximum warning sequence.
        if (!kamilWalkSettings)
        {
            kamilWalkSettings =
                FindFirstObjectByType<KamilMaxWarningSequence>(
                    FindObjectsInactive.Include);
        }

        // Same black screen, too.
        if (!blackOverlay && kamilWalkSettings)
            blackOverlay = kamilWalkSettings.blackOverlay;
    }

    // =====================================
    // OPENING FADE
    // =====================================

    private IEnumerator FadeIn()
    {
        if (!blackOverlay)
        {
            Debug.LogWarning(
                "INTRO: Black Overlay is empty, so there is no fade in.",
                this);
            yield break;
        }

        // Let the scene finish loading while it is still black.
        yield return null;

        float elapsed = 0f;

        while (elapsed < fadeInDuration)
        {
            // Stops a loading hiccup from skipping the fade.
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            SetBlack(1f - Mathf.SmoothStep(
                0f, 1f, elapsed / fadeInDuration));

            yield return null;
        }

        SetBlack(0f);
    }

    private void SetBlack(float alpha)
    {
        if (!blackOverlay) return;

        if (alpha > 0f)
            blackOverlay.gameObject.SetActive(true);

        blackOverlay.alpha = alpha;
        blackOverlay.blocksRaycasts = alpha > 0f;
        blackOverlay.interactable = false;
    }

    // =====================================
    // BIRD'S EYE ON THE RADIO
    // =====================================

    private IEnumerator PlayBirdsEye(DialogueLine[] lines)
    {
        // Radio sound plays FIRST. Dialogue waits for it to finish.
        if (radioClick)
        {
            Sound(radioClick, radioClickVolume);
            yield return new WaitForSecondsRealtime(radioClick.length);
        }

        // Keeps the radio click from also clicking the dialogue.
        yield return null;

        DialogueVoiceSFX voice = DialogueVoiceSFX.Instance;
        if (voice) voice.BeginBirdsEye();

        try
        {
            yield return dialogue.PlayDialogue(lines);
        }
        finally
        {
            if (voice) voice.EndBirdsEye();
        }
    }

    // =====================================
    // SETUP CHECK
    // =====================================

    private string FindProblem(ViewSwitcher view)
    {
        if (!cam)
            return "Main Camera needs the MainCamera tag.";
        if (!view || !view.isActiveAndEnabled)
            return "View Switcher is missing or disabled on EncounterManager.";
        if (!dialogue)
            return "Dialogue is empty.";
        if (!radio)
            return "Radio is empty.";
        if (!toCargo || !toCargo.goToCargo || toCargo.viewSwitcher != view)
            return "To Cargo is empty, has Go To Cargo off, or uses another View Switcher.";
        if (!toBooth || toBooth.goToCargo || toBooth.viewSwitcher != view)
            return "To Booth is empty, has Go To Cargo on, or uses another View Switcher.";
        if (!ValidActor(kamil, view.boothEnv))
            return "Kamil must be under BoothEnv and have a SpriteRenderer.";
        if (!ValidActor(kamilCargo, view.standEnv))
            return "Kamil Cargo must be under StandEnv and have a SpriteRenderer.";

        return null;
    }

    private bool ValidActor(GameObject actor, Transform env)
    {
        return actor && env &&
               actor.transform != env &&
               actor.transform.IsChildOf(env) &&
               actor.GetComponentInChildren<SpriteRenderer>(true);
    }

    // =====================================
    // GUARD KNOCK
    // =====================================

    private IEnumerator PlayKnock()
    {
        sfx.panStereo = knockPan;

        try
        {
            if (guardVisual)
            {
                guardVisual.sprite = null;
                guardVisual.gameObject.SetActive(true);
            }

            float frameTime = 1f / Mathf.Max(1f, handFps);
            float elapsed = 0f;
            float frameEnd = 0f;

            foreach (int index in KnockOrder)
            {
                if (guardVisual)
                {
                    guardVisual.sprite =
                        index >= 0 && index < handFrames.Length
                            ? handFrames[index]
                            : null;
                }

                // Fist hits the glass.
                if (index == ContactFrame)
                {
                    // Cut the last knock, like the stamps.
                    sfx.Stop();
                    Sound(knock, knockVolume);
                    StartCoroutine(ShakeGlass());
                }

                frameEnd += frameTime;

                while (elapsed < frameEnd)
                {
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;
                }
            }

            // Let the last knock finish before the dialogue.
            while (sfx.isPlaying)
                yield return null;
        }
        finally
        {
            if (guardVisual) guardVisual.gameObject.SetActive(false);
            if (sfx) sfx.panStereo = 0f;
        }
    }

    // =====================================
    // GLASS SHAKE
    // =====================================

    private IEnumerator ShakeGlass()
    {
        if (!glassToShake || shakePixels <= 0)
            yield break;

        Vector3 home = glassToShake.localPosition;
        float distance = (float)shakePixels / ppu;

        glassToShake.localPosition =
            home + Vector3.right * distance;
        yield return new WaitForSecondsRealtime(0.04f);

        glassToShake.localPosition =
            home + Vector3.left * distance;
        yield return new WaitForSecondsRealtime(0.04f);

        glassToShake.localPosition = home;
    }

    // =====================================
    // EXPLOSION CAMERA SHAKE
    // =====================================

    private IEnumerator ShakeCamera()
    {
        if (cameraShakePixels <= 0 || cameraShakeTime <= 0f)
            yield break;

        const float stepTime = 0.04f;

        Transform view = cam.transform;
        Vector3 home = view.localPosition;
        int steps = Mathf.Max(
            1, Mathf.RoundToInt(cameraShakeTime / stepTime));

        try
        {
            for (int i = 0; i < steps; i++)
            {
                // Starts strong, then gets weaker.
                float strength = 1f - (float)i / steps;
                float distance =
                    Mathf.Ceil(cameraShakePixels * strength) / ppu;

                float x = i % 2 == 0 ? distance : -distance;
                float y = i % 4 < 2 ? distance : -distance;

                view.localPosition = home + new Vector3(x, y, 0f);
                yield return new WaitForSecondsRealtime(stepTime);
            }
        }
        finally
        {
            if (view) view.localPosition = home;
        }
    }

    // =====================================
    // BIRDS FLY OUT OF THE TREES
    // =====================================

    private IEnumerator PlayBirds()
    {
        if (!birdsVisual || explosionTreeFrames.Length == 0)
            yield break;

        float frameTime = 1f / Mathf.Max(1f, birdFps);

        birdsVisual.gameObject.SetActive(true);

        foreach (Sprite frame in explosionTreeFrames)
        {
            birdsVisual.sprite = frame;
            yield return new WaitForSecondsRealtime(frameTime);
        }

        birdsVisual.gameObject.SetActive(false);
    }

    // =====================================
    // KAMIL WALK
    // Same movement as KamilMaxWarningSequence.
    // side: 1 = right, -1 = left
    // =====================================

    private IEnumerator Walk(GameObject actor, int side, bool entering)
    {
        Transform root = actor.transform;
        Vector3 home = root.position;
        Vector3 localHome = root.localPosition;

        SpriteRenderer[] parts =
            actor.GetComponentsInChildren<SpriteRenderer>(true);
        Color[] colors = System.Array.ConvertAll(parts, r => r.color);

        // Settings copied from KamilMaxWarningSequence.
        KamilMaxWarningSequence settings = kamilWalkSettings;
        float duration = settings ? settings.arrivalDuration : 2f;
        float darkest = settings ? settings.initialBrightness : 0.25f;
        bool useDark = !settings || settings.revealFromDark;

        actor.SetActive(true);

        Vector3 outside;

        if (entering && settings && settings.kamilStartPoint)
        {
            outside = settings.kamilStartPoint.position;
            outside.z = home.z;
        }
        else
        {
            outside = OutsideScreen(home, parts, side);
        }

        Vector3 from = entering ? outside : home;
        Vector3 to = entering ? home : outside;

        try
        {
            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            root.position = Snap(from);
            SetBrightness(
                parts, colors, useDark && entering ? darkest : 1f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / duration);
                float eased = Mathf.SmoothStep(0f, 1f, t);

                root.position = Snap(Vector3.Lerp(from, to, eased));

                if (useDark)
                {
                    SetBrightness(
                        parts, colors,
                        Mathf.Lerp(darkest, 1f, entering ? t : 1f - t));
                }

                yield return null;
            }
        }
        finally
        {
            if (!entering) actor.SetActive(false);

            root.localPosition = localHome;
            SetBrightness(parts, colors, 1f);
        }
    }

    // Finds a position just outside the camera.
    private Vector3 OutsideScreen(
        Vector3 home, SpriteRenderer[] parts, int side)
    {
        Bounds bounds = parts[0].bounds;

        foreach (SpriteRenderer part in parts)
            if (part.enabled && part.gameObject.activeInHierarchy)
                bounds.Encapsulate(part.bounds);

        float depth = cam.WorldToViewportPoint(home).z;
        float edge = cam.ViewportToWorldPoint(
            new Vector3(side > 0 ? 1f : 0f, 0.5f, depth)).x;
        float trailingEdge = side > 0 ? bounds.min.x : bounds.max.x;

        home.x += edge - trailingEdge + side * (2f / ppu);
        return home;
    }

    private void SetBrightness(
        SpriteRenderer[] parts, Color[] colors, float brightness)
    {
        for (int i = 0; i < parts.Length; i++)
        {
            if (!parts[i]) continue;

            Color c = colors[i];
            parts[i].color = new Color(
                c.r * brightness,
                c.g * brightness,
                c.b * brightness,
                c.a);
        }
    }

    // =====================================
    // HELPERS
    // =====================================

    private bool OverRadio()
    {
        return radio.bounds.IntersectRay(
            cam.ScreenPointToRay(Input.mousePosition));
    }

    private void Sound(AudioClip clip, float volume)
    {
        if (clip) sfx.PlayOneShot(clip, volume);
    }

    private Vector3 Snap(Vector3 p)
    {
        p.x = Mathf.Round(p.x * ppu) / ppu;
        p.y = Mathf.Round(p.y * ppu) / ppu;
        return p;
    }
}