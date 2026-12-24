using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class InspectionIntroSequence : MonoBehaviour
{
    [Header("Existing Systems")]
    public DialogueManager dialogue;
    public SpriteRenderer radio;
    public ViewSwitchButton toCargo;
    public ViewSwitchButton toBooth;

    [Header("Kamil and Booth")]
    public GameObject kamil;
    public GameObject kamilCargo;
    public GameObject guidebook;
    public GameObject greenLight;
    public Transform guidebookHand;

    [Header("Movement")]
    [Min(0.1f)]
    public float walkDuration = 1.4f;

    [Min(0.1f)]
    public float bookDuration = 0.55f;

    public Sprite[] walkFrames = new Sprite[0];

    public bool framesFaceRight = true;

    [Header("Audio")]
    public AudioClip knock;
    public AudioClip radioClick;
    public AudioClip explosion;

    public UnityEvent onExplosion = new UnityEvent();

    [Header("Gameplay Controls")]
    public Behaviour[] lockDuringIntro =
        new Behaviour[0];

    [Header("01 - Guard")]
    public DialogueLine[] guardLines = Lines(
        "Oy! Turn on the radio. We're all ready except for you!"
    );

    [Header("02 - Bird's Eye")]
    public DialogueLine[] radioLines = Lines(
        "New kid, you there? Bird's Eye here. Welcome to Scarrow.",
        "Wait. Nobody trained you?",
        "Check the passport against the visa cover letter.",
        "If something doesn't match, question the traveler.",
        "Truckers need a customs declaration, too.",
        "Hold on. Dispatch, this is Bird's Eye. Bearing zero-four-fi-"
    );

    [Header("03 - Kamil Introduction")]
    public DialogueLine[] kamilLines = Lines(
        "Everybody down!",
        "Copy that, Bird's Eye. I'll show the kid around.",
        "Private Kamil. Come on, Fish. Head left to the cargo stand."
    );

    [Header("04 - Cargo Tutorial")]
    public DialogueLine[] cargoLines = Lines(
        "Read the scale. Compare the weight with the customs declaration.",
        "If it doesn't match, question the driver.",
        "Careful with that knife. Damage the goods and it's on you.",
        "Back to the booth. Head right, Fish."
    );

    [Header("05 - Final Briefing")]
    public DialogueLine[] finalLines = Lines(
        "Stamp the passport, then return every document through the window.",
        "Find contraband? Call the guard.",
        "Three warnings and Security comes for you.",
        "Keep the guidebook close. First car's coming."
    );

    private AudioSource sfx;
    private Camera cam;
    private int ppu;

    // =====================================
    // DEFAULT DIALOGUE
    // =====================================

    private static DialogueLine[] Lines(
        params string[] lines)
    {
        return System.Array.ConvertAll(
            lines,
            line => new DialogueLine
            {
                text = line
            }
        );
    }

    // =====================================
    // AUDIO
    // =====================================

    private void Sound(AudioClip clip)
    {
        if (clip)
            sfx.PlayOneShot(clip);
    }

    // =====================================
    // MAIN OPENING SEQUENCE
    // =====================================

    public IEnumerator Play(ViewSwitcher view)
    {
        cam = Camera.main;

        if (!cam ||
            !view ||
            !view.isActiveAndEnabled ||
            !dialogue ||
            !radio ||
            !guidebook ||
            !toCargo ||
            !toBooth ||
            !toCargo.goToCargo ||
            toBooth.goToCargo ||
            toCargo.viewSwitcher != view ||
            toBooth.viewSwitcher != view)
        {
            Debug.LogError(
                "Check camera, view, dialogue, radio, book and buttons.",
                this
            );

            yield break;
        }

        if (!ValidActor(kamil, view.boothEnv) ||
            !ValidActor(kamilCargo, view.standEnv) ||
            kamil == kamilCargo)
        {
            Debug.LogError(
                "Put Kamil under BoothEnv and KamilCargo under StandEnv. " +
                "Both need a SpriteRenderer.",
                this
            );

            yield break;
        }

        // Use the existing game's pixel settings.
        ppu = Mathf.Max(1, view.pixelsPerUnit);

        // Dedicated intro audio.
        if (!sfx)
            sfx = gameObject.AddComponent<AudioSource>();

        sfx.spatialBlend = 0f;

        // Remember original navigation settings.
        bool left = toCargo.enabled;
        bool right = toBooth.enabled;

        // Remember gameplay scripts that were enabled.
        var locked = System.Array.FindAll(
            lockDuringIntro,
            b => b && b.enabled
        );

        // Prevent guidebook interaction during handover.
        var bookHits = System.Array.FindAll(
            guidebook.GetComponentsInChildren<Collider2D>(true),
            c => c.enabled
        );

        foreach (var b in locked)
            b.enabled = false;

        foreach (var c in bookHits)
            c.enabled = false;

        // Initial state.
        toCargo.enabled = false;
        toBooth.enabled = false;

        kamil.SetActive(false);
        kamilCargo.SetActive(false);
        guidebook.SetActive(false);

        if (greenLight)
            greenLight.SetActive(false);

        try
        {
            // =================================
            // 01. ARRIVAL AT SCARROW
            // =================================

            yield return new WaitForSecondsRealtime(
                0.8f
            );

            // =================================
            // 02. GUARD KNOCKS
            // =================================

            for (int i = 0; i < 3; i++)
            {
                Sound(knock);

                yield return new WaitForSecondsRealtime(
                    0.22f
                );
            }

            yield return dialogue.PlayDialogue(
                guardLines
            );

            yield return null;

            // =================================
            // 03. WAIT FOR RADIO CLICK
            // =================================

            yield return new WaitUntil(() =>
                Input.GetMouseButtonUp(0) &&
                radio.bounds.IntersectRay(
                    cam.ScreenPointToRay(
                        Input.mousePosition
                    )
                )
            );

            Sound(radioClick);

            if (greenLight)
                greenLight.SetActive(true);

            yield return null;

            // =================================
            // 04. BIRD'S EYE
            // =================================

            var voice = DialogueVoiceSFX.Instance;

            if (voice)
                voice.BeginBirdsEye();

            try
            {
                yield return dialogue.PlayDialogue(
                    radioLines
                );
            }
            finally
            {
                if (voice)
                    voice.EndBirdsEye();
            }

            // =================================
            // 05. EXPLOSION
            // =================================

            Sound(explosion);

            onExplosion?.Invoke();

            yield return new WaitForSecondsRealtime(
                0.6f
            );

            // =================================
            // 06. KAMIL ARRIVES FROM RIGHT
            // =================================

            yield return Walk(
                kamil,
                1,
                true
            );

            // =================================
            // 07. KAMIL INTRODUCTION
            // =================================

            yield return dialogue.PlayDialogue(
                kamilLines
            );

            // =================================
            // 08. KAMIL LEAVES TO THE LEFT
            // =================================

            yield return Walk(
                kamil,
                -1,
                false
            );

            // =================================
            // 09. PLAYER FOLLOWS TO CARGO
            // =================================

            // Kamil is already at the cargo stand
            // before the player switches views.

            kamilCargo.SetActive(true);

            toCargo.enabled = true;

            yield return new WaitUntil(() =>
                view.IsCargo &&
                !view.IsMoving
            );

            toCargo.enabled = false;

            // =================================
            // 10. CARGO TUTORIAL
            // =================================

            yield return dialogue.PlayDialogue(
                cargoLines
            );

            // =================================
            // 11. KAMIL RETURNS TO BOOTH
            // =================================

            yield return Walk(
                kamilCargo,
                1,
                false
            );

            // =================================
            // 12. PLAYER FOLLOWS TO BOOTH
            // =================================

            // Kamil is already waiting at the booth.

            kamil.SetActive(true);

            toBooth.enabled = true;

            yield return new WaitUntil(() =>
                !view.IsCargo &&
                !view.IsMoving
            );

            toBooth.enabled = false;

            // =================================
            // 13. FINAL BRIEFING
            // =================================

            yield return dialogue.PlayDialogue(
                finalLines
            );

            // =================================
            // 14. GIVE GUIDEBOOK
            // =================================

            yield return GiveGuidebook();

            // =================================
            // 15. KAMIL LEAVES TO THE RIGHT
            // =================================

            yield return Walk(
                kamil,
                1,
                false
            );
        }
        finally
        {
            // =================================
            // 16. RESTORE GAMEPLAY
            // =================================

            if (kamil)
                kamil.SetActive(false);

            if (kamilCargo)
                kamilCargo.SetActive(false);

            foreach (var c in bookHits)
            {
                if (c)
                    c.enabled = true;
            }

            foreach (var b in locked)
            {
                if (b)
                    b.enabled = true;
            }

            if (toCargo)
                toCargo.enabled = left;

            if (toBooth)
                toBooth.enabled = right;
        }

        // EncounterManager continues to Lance.
    }

    // =====================================
    // VALIDATE CHARACTER
    // =====================================

    private bool ValidActor(
        GameObject actor,
        Transform env)
    {
        return actor &&
               env &&
               actor.transform != env &&
               actor.transform.IsChildOf(env) &&
               actor.GetComponentInChildren<SpriteRenderer>(
                   true
               );
    }

    // =====================================
    // KAMIL MOVEMENT
    //
    // SIDE 1  = RIGHT
    // SIDE -1 = LEFT
    //
    // ENTERING TRUE  = ARRIVE
    // ENTERING FALSE = LEAVE
    // =====================================

    private IEnumerator Walk(
        GameObject actor,
        int side,
        bool entering)
    {
        Transform root = actor.transform;

        Vector3 home = root.position;

        Vector3 localHome = root.localPosition;

        actor.SetActive(true);

        SpriteRenderer[] parts =
            actor.GetComponentsInChildren<SpriteRenderer>(
                true
            );

        Color[] colors = System.Array.ConvertAll(
            parts,
            r => r.color
        );

        SpriteRenderer body = parts[0];

        Sprite idle = body.sprite;

        bool flip = body.flipX;

        bool animated =
            walkFrames != null &&
            walkFrames.Length > 0;

        // Optional walking sprite animation.
        if (animated)
        {
            bool movingRight =
                entering ? side < 0 : side > 0;

            body.flipX =
                movingRight != framesFaceRight;
        }

        // =================================
        // AUTOMATIC OFFSCREEN POSITION
        // =================================

        Bounds bounds = body.bounds;

        foreach (var part in parts)
        {
            if (part.enabled &&
                part.gameObject.activeInHierarchy)
            {
                bounds.Encapsulate(part.bounds);
            }
        }

        float depth =
            cam.WorldToViewportPoint(home).z;

        float edge = cam.ViewportToWorldPoint(
            new Vector3(
                side > 0 ? 1f : 0f,
                0.5f,
                depth
            )
        ).x;

        float trailingEdge =
            side > 0
                ? bounds.min.x
                : bounds.max.x;

        Vector3 outside = home;

        outside.x +=
            edge -
            trailingEdge +
            side * (2f / ppu);

        if (entering)
            root.position = outside;

        // =================================
        // ANIMATE MOVEMENT
        // =================================

        try
        {
            yield return Animate(
                walkDuration,
                t =>
                {
                    float progress =
                        entering ? t : 1f - t;

                    Vector3 pos = Vector3.Lerp(
                        outside,
                        home,
                        progress
                    );

                    // Walking animation if available.
                    if (animated)
                    {
                        int index = Mathf.FloorToInt(
                            t * walkDuration * 10f
                        ) % walkFrames.Length;

                        body.sprite =
                            walkFrames[index]
                                ? walkFrames[index]
                                : idle;
                    }
                    else
                    {
                        // Subtle walking bounce.
                        pos.y += Mathf.Abs(
                            Mathf.Sin(t * Mathf.PI * 6f)
                        ) * 2f / ppu;
                    }

                    root.position = Snap(pos);

                    // Dark-tone arrival and departure.
                    float light = Mathf.SmoothStep(
                        0.25f,
                        1f,
                        progress
                    );

                    for (int i = 0; i < parts.Length; i++)
                    {
                        Color c = colors[i];

                        parts[i].color = new Color(
                            c.r * light,
                            c.g * light,
                            c.b * light,
                            c.a
                        );
                    }
                }
            );
        }
        finally
        {
            // Hide before resetting position.
            if (!entering)
                actor.SetActive(false);

            // Restore original position for reuse.
            root.localPosition = localHome;

            body.sprite = idle;
            body.flipX = flip;

            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].color = colors[i];
            }
        }
    }

    // =====================================
    // GUIDEBOOK HANDOVER
    // =====================================

    private IEnumerator GiveGuidebook()
    {
        Transform book = guidebook.transform;

        // Existing position becomes landing point.
        Vector3 target = book.position;

        Vector3 from = guidebookHand
            ? guidebookHand.position
            : kamil.transform.position;

        // Preserve guidebook depth.
        from.z = target.z;

        book.position = from;

        guidebook.SetActive(true);

        yield return Animate(
            bookDuration,
            t =>
            {
                Vector3 pos = Vector3.Lerp(
                    from,
                    target,
                    t
                );

                // Parabolic throwing arc.
                pos.y += 4f * 0.7f * t * (1f - t);

                book.position = Snap(pos);
            }
        );

        book.position = target;
    }

    // =====================================
    // REUSABLE ANIMATION
    // =====================================

    private IEnumerator Animate(
        float duration,
        System.Action<float> apply)
    {
        duration = Mathf.Max(
            0.01f,
            duration
        );

        for (
            float time = 0;
            time < duration;
            time += Time.unscaledDeltaTime
        )
        {
            apply(time / duration);

            yield return null;
        }

        apply(1f);
    }

    // =====================================
    // PIXEL SNAPPING
    // =====================================

    private Vector3 Snap(Vector3 p)
    {
        p.x = Mathf.Round(
            p.x * ppu
        ) / ppu;

        p.y = Mathf.Round(
            p.y * ppu
        ) / ppu;

        return p;
    }
}