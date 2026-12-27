using UnityEngine;

// Put this on anyone who moves: Lance, Kamil and the car travelers.
// The sound starts when they start moving,
// and fades out when they stop.
public class MoveSound : MonoBehaviour
{
    [Header("Sounds")]
    [Tooltip("Footsteps, or a car pulling up.")]
    public AudioClip arriveSound;

    [Tooltip("Car driving away. Empty = use Arrive Sound again.")]
    public AudioClip leaveSound;

    [Range(0f, 1f)]
    public float volume = 0.6f;

    [Tooltip("Seconds to fade out after they stop.")]
    [Min(0f)]
    public float fadeOutTime = 0.4f;

    // Bigger jumps than this are teleports, not walking.
    private const float TeleportDistance = 3f;

    // Ignores tiny pauses between pixels.
    private const float StopDelay = 0.15f;

    private MoveSoundPlayer player;
    private Vector3 lastPosition;
    private float stillTime;
    private bool moving;
    private bool hasArrived;

    private void OnEnable()
    {
        lastPosition = transform.localPosition;
        stillTime = 0f;
        moving = false;
        hasArrived = false;
    }

    private void LateUpdate()
    {
        // Local position, so switching to cargo
        // doesn't count as moving.
        Vector3 position = transform.localPosition;

        float distance =
            Vector2.Distance(position, lastPosition);

        lastPosition = position;

        if (distance > TeleportDistance)
            return;

        if (distance > 0.001f)
        {
            stillTime = 0f;

            if (!moving)
                StartMoving();
        }
        else if (moving)
        {
            stillTime += Time.deltaTime;

            if (stillTime >= StopDelay)
                StopMoving();
        }
    }

    private void OnDisable()
    {
        if (moving)
            StopMoving();
    }

    private void OnDestroy()
    {
        if (player != null)
            Destroy(player.gameObject);
    }

    private void StartMoving()
    {
        moving = true;

        AudioClip clip =
            hasArrived && leaveSound != null
                ? leaveSound
                : arriveSound;

        if (clip == null)
            return;

        // On its own object, so it can still fade
        // after the traveler is hidden.
        if (player == null)
        {
            GameObject obj =
                new GameObject(name + " Move Sound");

            player = obj.AddComponent<MoveSoundPlayer>();
        }

        player.Play(clip, volume);
    }

    private void StopMoving()
    {
        moving = false;
        hasArrived = true;

        if (player != null)
            player.FadeOut(fadeOutTime);
    }
}

// Added by MoveSound automatically.
// Don't put this on anything yourself.
public class MoveSoundPlayer : MonoBehaviour
{
    private AudioSource source;
    private float fadeSpeed;

    public void Play(AudioClip clip, float volume)
    {
        if (source == null)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        fadeSpeed = 0f;

        source.Stop();
        source.clip = clip;
        source.volume = volume;
        source.Play();
    }

    public void FadeOut(float time)
    {
        if (source == null)
            return;

        fadeSpeed = source.volume / Mathf.Max(0.01f, time);
    }

    private void Update()
    {
        if (fadeSpeed <= 0f)
            return;

        source.volume -= fadeSpeed * Time.deltaTime;

        if (source.volume <= 0f)
        {
            source.Stop();
            fadeSpeed = 0f;
        }
    }
}