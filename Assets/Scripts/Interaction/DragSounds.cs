using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Put this on GameSystems. ONE is enough for the whole game.
// Plays a soft sliding sound while an item is really moving.
// Move fast = louder. Hold still = silent.
public class DragSounds : MonoBehaviour
{
    [Header("One Sound For Everything")]
    [Tooltip("A soft sliding sound. It loops by itself.")]
    public AudioClip dragSound;

    [Tooltip("The loudest it gets, when you drag fast.")]
    [Range(0f, 1f)]
    public float volume = 0.25f;

    [Header("Feel")]
    [Tooltip("How fast you must drag to reach full volume. Higher = quieter on slow drags.")]
    public float fullVolumeSpeed = 25f;

    [Tooltip("Seconds to fade in when the item starts moving.")]
    public float fadeInTime = 0.04f;

    [Tooltip("Seconds to fade out when it stops or you let go.")]
    public float fadeOutTime = 0.12f;

    [Header("Pitch")]
    [Range(0.5f, 1.5f)]
    public float slowPitch = 0.9f;

    [Range(0.5f, 1.5f)]
    public float fastPitch = 1.1f;

    private AudioSource source;
    private Transform item;
    private Vector3 lastPosition;
    private Vector2 startMouse;
    private bool dragging;

    // 0 = still, 1 = dragging fast.
    private float strength;

    private readonly List<RaycastResult> hits =
        new List<RaycastResult>();

    // =====================================
    // SETUP
    // =====================================

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = true;
        source.volume = 0f;
    }

    private void OnDisable()
    {
        item = null;
        dragging = false;
        strength = 0f;

        if (source != null)
            source.Stop();
    }

    // =====================================
    // WATCH THE MOUSE
    // =====================================

    private void LateUpdate()
    {
        if (Input.GetMouseButtonDown(0))
        {
            item = FindItemUnderMouse();
            startMouse = Input.mousePosition;
            dragging = false;

            if (item != null)
                lastPosition = item.localPosition;
        }

        if (!Input.GetMouseButton(0))
        {
            item = null;
            dragging = false;
        }

        UpdateSound(GetTargetStrength());
    }

    // How strong the sound should be right now.
    private float GetTargetStrength()
    {
        if (item == null || Time.unscaledDeltaTime <= 0f)
            return 0f;

        float moved = Vector2.Distance(
            item.localPosition, lastPosition);

        lastPosition = item.localPosition;

        // Clicks and stamping stay silent. It only counts
        // as a drag once the mouse has really moved.
        if (!dragging)
        {
            dragging = Vector2.Distance(
                Input.mousePosition, startMouse) > 5f;

            return 0f;
        }

        float speed = moved / Time.unscaledDeltaTime;

        // The square root keeps slow drags hearable.
        return Mathf.Sqrt(Mathf.Clamp01(
            speed / Mathf.Max(0.01f, fullVolumeSpeed)));
    }

    // =====================================
    // PLAY
    // =====================================

    private void UpdateSound(float target)
    {
        if (dragSound == null)
            return;

        float time =
            target > strength ? fadeInTime : fadeOutTime;

        strength = Mathf.MoveTowards(
            strength,
            target,
            Time.unscaledDeltaTime / Mathf.Max(0.001f, time));

        source.volume = volume * strength;
        source.pitch =
            Mathf.Lerp(slowPitch, fastPitch, strength);

        if (strength > 0f && !source.isPlaying)
        {
            source.clip = dragSound;

            // Start somewhere different each time,
            // so it never sounds the same twice.
            source.time =
                Random.Range(0f, dragSound.length * 0.9f);

            source.Play();
        }
        else if (strength <= 0f && source.isPlaying)
        {
            source.Stop();
        }
    }

    // =====================================
    // FIND THE ITEM
    // =====================================

    // Finds the same item the game would drag.
    private Transform FindItemUnderMouse()
    {
        EventSystem events = EventSystem.current;

        if (events == null)
            return null;

        PointerEventData pointer = new PointerEventData(events)
        {
            position = Input.mousePosition
        };

        hits.Clear();
        events.RaycastAll(pointer, hits);

        if (hits.Count == 0)
            return null;

        GameObject target =
            ExecuteEvents.GetEventHandler<IDragHandler>(
                hits[0].gameObject);

        // Ignore UI like scroll bars.
        if (target == null ||
            target.transform is RectTransform)
        {
            return null;
        }

        return target.transform;
    }
}