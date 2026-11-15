
using System.Collections;
using UnityEngine;

// Arrival for Colonel Davey (no passport, no document handover).
// EncounterManager calls BeginArrival() when Davey becomes the active traveler.
public class DaveyArrival : MonoBehaviour
{
    [Header("Davey Booth Character")]
    public Transform character;
    public Transform characterStartPoint;
    public EncounterInteraction characterInteraction;

    [Header("Optional Land Rover (if separate from Davey)")]
    public Transform landRover;
    public Transform landRoverStartPoint;

    [Header("Existing Dialogue System")]
    public DialogueManager dialogueManager;
    public DialogueLine[] openingDialogue;

    [Header("Arrival Animation")]
    [Min(0.01f)] public float arrivalDuration = 2f;
    [Min(1)] public int pixelsPerUnit = 16;
    public bool revealFromDark = true;
    [Range(0f, 1f)] public float initialBrightness = 0.25f;

    public bool IsRunning { get; private set; }

    private bool hasStarted;
    private SpriteRenderer[] visualRenderers;
    private Color[] originalColors;

    // The final destination is the character/vehicle position in Scene View.
    public void BeginArrival()
    {
        if (hasStarted || !isActiveAndEnabled)
            return;

        if (character == null || characterStartPoint == null)
        {
            Debug.LogError(
                "DaveyArrival: Assign Character and Character Start Point.", this);
            return;
        }

        bool moveRoverSeparately = landRover != null &&
                                    landRover != character &&
                                    !landRover.IsChildOf(character);

        if (moveRoverSeparately && landRoverStartPoint == null)
        {
            Debug.LogError(
                "DaveyArrival: Assign Land Rover Start Point (or clear Land Rover).", this);
            return;
        }

        if (characterInteraction == null)
            characterInteraction = character.GetComponent<EncounterInteraction>();

        // Prevent clicking Davey during the approach and opening dialogue.
        if (characterInteraction != null)
            characterInteraction.enabled = false;

        Vector3 characterDestination = character.position;
        Vector3 characterOrigin = characterStartPoint.position;
        characterOrigin.z = characterDestination.z;

        Vector3 roverDestination = Vector3.zero;
        Vector3 roverOrigin = Vector3.zero;

        if (moveRoverSeparately)
        {
            roverDestination = landRover.position;
            roverOrigin = landRoverStartPoint.position;
            roverOrigin.z = roverDestination.z;
            landRover.gameObject.SetActive(true);
        }
        else if (landRover != null)
        {
            landRover.gameObject.SetActive(true);
        }

        visualRenderers = character.GetComponentsInChildren<SpriteRenderer>(true);
        originalColors = new Color[visualRenderers.Length];

        for (int i = 0; i < visualRenderers.Length; i++)
            originalColors[i] = visualRenderers[i].color;

        character.position = SnapToPixel(characterOrigin);

        if (moveRoverSeparately)
            landRover.position = SnapToPixel(roverOrigin);

        SetBrightness(0f);

        hasStarted = true;
        IsRunning = true;

        StartCoroutine(ArrivalRoutine(
            characterOrigin, characterDestination,
            roverOrigin, roverDestination, moveRoverSeparately));
    }

    private IEnumerator ArrivalRoutine(
        Vector3 characterOrigin, Vector3 characterDestination,
        Vector3 roverOrigin, Vector3 roverDestination,
        bool moveRoverSeparately)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, arrivalDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            character.position = SnapToPixel(
                Vector3.Lerp(characterOrigin, characterDestination, eased));

            if (moveRoverSeparately)
            {
                landRover.position = SnapToPixel(
                    Vector3.Lerp(roverOrigin, roverDestination, eased));
            }

            SetBrightness(t);
            yield return null;
        }

        character.position = characterDestination;

        if (moveRoverSeparately)
            landRover.position = roverDestination;

        SetBrightness(1f);

        if (dialogueManager != null &&
            openingDialogue != null && openingDialogue.Length > 0)
        {
            yield return StartCoroutine(
                dialogueManager.PlayDialogue(openingDialogue));
        }

        // Re-enable clicks only after the opening has finished.
        if (characterInteraction != null)
        {
            characterInteraction.enabled = true;
            characterInteraction.UnlockInteraction();
        }

        IsRunning = false;

        Debug.Log(
            "DaveyArrival: Arrival finished. Davey can be clicked.",
            this
        );
    }

    private void SetBrightness(float progress)
    {
        if (!revealFromDark || visualRenderers == null)
            return;

        float brightness = Mathf.Lerp(initialBrightness, 1f, progress);

        for (int i = 0; i < visualRenderers.Length; i++)
        {
            if (visualRenderers[i] == null)
                continue;

            Color c = originalColors[i];

            visualRenderers[i].color = new Color(
                c.r * brightness,
                c.g * brightness,
                c.b * brightness,
                c.a
            );
        }
    }

    private Vector3 SnapToPixel(Vector3 position)
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);

        position.x = Mathf.Round(position.x * ppu) / ppu;
        position.y = Mathf.Round(position.y * ppu) / ppu;

        return position;
    }

    private void OnDisable()
    {
        IsRunning = false;
        hasStarted = false;

        if (landRover != null &&
            !landRover.IsChildOf(character != null ? character : transform))
        {
            landRover.gameObject.SetActive(false);
        }
    }
}
