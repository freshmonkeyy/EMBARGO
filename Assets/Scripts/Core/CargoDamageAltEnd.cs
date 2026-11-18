
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(300)]
public class CargoDamageAlternateEnding : MonoBehaviour
{
    [Header("Breakable Cargo Items")]
    public CargoBreakableItem[] breakableItems;

    [Header("Existing Systems")]
    public EncounterManager encounterManager;
    public ViewSwitcher viewSwitcher;
    public DialogueManager dialogueManager;
    public EncounterInteraction characterInteraction;
    public DocumentReturnController documentReturnController;

    [Header("Character")]
    public Transform character;

    // NEW - Same Angry animation system as Ayu.
    [Header("Character Animation - Same As Ayu")]
    public Animator characterAnimator;
    public string angryTriggerName = "Angry";

    [Header("Left Departure - Same As Ayu")]
    public Transform leftTarget;
    public float moveDuration = 1.5f;
    public int pixelsPerUnit = 16;

    [Header("Documents - Hide Immediately On Damage")]
    public GameObject documentsRoot;
    public GameObject[] additionalDocuments;

    [Header("Objects To Hide After Departure")]
    public bool hideCharacterAtEnd = true;
    public GameObject[] additionalExitObjects;

    [Header("Controls To Lock On Damage")]
    public Behaviour[] controlsToLockOnDamage;

    [Header("Navigation To Lock At Booth")]
    public Behaviour[] additionalNavigationControls;

    [Header("Optional Character Reaction")]
    public DialogueLine[] reactionDialogue;

    [Header("BIRD'S EYE Radio Warning")]
    public DialogueLine[] radioDialogue;

    [Header("Events")]
    public UnityEvent onDamageDetected = new UnityEvent();
    public UnityEvent onWarningFinished = new UnityEvent();
    public UnityEvent onDepartureFinished = new UnityEvent();

    [Header("Runtime")]
    [SerializeField] private bool damageDetected;
    [SerializeField] private bool departureStarted;

    public bool DamageDetected => damageDetected;
    public bool IsRunning { get; private set; }
    public bool HasFinished { get; private set; }

    private bool documentsHidden;

    private readonly Dictionary<Behaviour, bool> lockedControls =
        new Dictionary<Behaviour, bool>();

    // =====================================
    // LISTEN FOR BROKEN REBANA
    // =====================================

    private void OnEnable()
    {
        if (breakableItems == null)
            return;

        foreach (CargoBreakableItem item in breakableItems)
        {
            if (item != null)
                item.onBroken.AddListener(OnItemBroken);
        }
    }

    private void OnDisable()
    {
        if (breakableItems != null)
        {
            foreach (CargoBreakableItem item in breakableItems)
            {
                if (item != null)
                    item.onBroken.RemoveListener(OnItemBroken);
            }
        }

        StopAllCoroutines();
        RestoreControls();
        IsRunning = false;
    }

    // =====================================
    // CHECK CURRENT TRAVELER
    // =====================================

    private bool IsCurrentTraveler()
    {
        if (encounterManager == null ||
            encounterManager.travelers == null ||
            character == null)
            return false;

        int index = encounterManager.CurrentIndex;

        if (index < 0 ||
            index >= encounterManager.travelers.Length)
            return false;

        TravelerEntry traveler =
            encounterManager.travelers[index];

        return traveler != null &&
               traveler.boothCharacter == character.gameObject;
    }

    // =====================================
    // CHECK BROKEN CARGO
    // =====================================

    private bool HasBrokenItem()
    {
        if (breakableItems == null)
            return false;

        foreach (CargoBreakableItem item in breakableItems)
        {
            if (item != null && item.IsBroken)
                return true;
        }

        return false;
    }

    private void OnItemBroken()
    {
        DetectDamage();
    }

    // =====================================
    // DAMAGE DETECTED - WHILE IN CARGO
    // =====================================

    private void DetectDamage()
    {
        if (damageDetected ||
            !IsCurrentTraveler() ||
            !HasBrokenItem())
            return;

        damageDetected = true;

        Debug.Log(
            "RAHMAT: Cargo damaged! Hiding documents NOW.",
            this
        );

        // Stop normal Approved/Denied route.
        if (documentReturnController != null)
            documentReturnController.enabled = false;

        // Lock Rahmat's regular interaction.
        if (characterInteraction != null)
            characterInteraction.enabled = false;

        // Documents disappear IMMEDIATELY.
        HideDocuments();

        // Lock knife, NOT navigation.
        LockControls(controlsToLockOnDamage);

        onDamageDetected?.Invoke();
    }

    // =====================================
    // HIDE DOCUMENTS
    // =====================================

    public void HideDocuments()
    {
        documentsHidden = true;
        ApplyDocumentVisibility();
    }

    private void LateUpdate()
    {
        if (documentsHidden)
            ApplyDocumentVisibility();
    }

    private void ApplyDocumentVisibility()
    {
        if (documentsRoot != null &&
            documentsRoot.activeSelf)
        {
            documentsRoot.SetActive(false);
        }

        if (additionalDocuments == null)
            return;

        foreach (GameObject document in additionalDocuments)
        {
            if (document != null &&
                document.activeSelf)
            {
                document.SetActive(false);
            }
        }
    }

    // =====================================
    // WAIT FOR MANUAL RETURN TO BOOTH
    // =====================================

    private void Update()
    {
        if (departureStarted ||
            HasFinished ||
            !IsCurrentTraveler())
            return;

        if (!damageDetected && HasBrokenItem())
            DetectDamage();

        if (!damageDetected)
            return;

        if (viewSwitcher == null)
            return;

        // Player must manually return to Booth.
        if (viewSwitcher.IsCargo ||
            viewSwitcher.IsMoving)
            return;

        if (InspectController.Instance != null &&
            InspectController.Instance.IsActive)
            return;

        BeginDeparture();
    }

    // =====================================
    // BEGIN DEPARTURE
    // =====================================

    public void BeginDeparture()
    {
        if (!damageDetected ||
            departureStarted ||
            HasFinished ||
            !IsCurrentTraveler())
            return;

        if (viewSwitcher == null ||
            viewSwitcher.IsCargo ||
            viewSwitcher.IsMoving)
            return;

        if (character == null || leftTarget == null)
        {
            Debug.LogError(
                "CargoDamageAlternateEnding: " +
                "Character or Left Target missing!",
                this
            );
            return;
        }

        departureStarted = true;
        IsRunning = true;

        // Lock navigation after returning to Booth.
        LockControl(viewSwitcher);
        LockControls(additionalNavigationControls);

        HideDocuments();

        StartCoroutine(DepartureSequence());
    }

    // =====================================
    // LOCK CONTROLS
    // =====================================

    private void LockControls(Behaviour[] controls)
    {
        if (controls == null)
            return;

        foreach (Behaviour control in controls)
            LockControl(control);
    }

    private void LockControl(Behaviour control)
    {
        if (control == null ||
            control == this ||
            control == dialogueManager ||
            control == encounterManager)
            return;

        if (!lockedControls.ContainsKey(control))
            lockedControls.Add(control, control.enabled);

        control.enabled = false;
    }

    private void RestoreControls()
    {
        foreach (KeyValuePair<Behaviour, bool> entry
                 in lockedControls)
        {
            if (entry.Key != null)
                entry.Key.enabled = entry.Value;
        }

        lockedControls.Clear();
    }

    // =====================================
    // NEW - ANGRY ANIMATION LIKE AYU
    // =====================================

    private void PlayAngryAnimation()
    {
        if (characterAnimator == null)
        {
            Debug.LogWarning(
                "CargoDamageAlternateEnding: " +
                "Character Animator is missing.",
                this
            );
            return;
        }

        if (string.IsNullOrWhiteSpace(angryTriggerName))
            return;

        // Same method used for Ayu.
        characterAnimator.SetTrigger(angryTriggerName);

        Debug.Log(
            character.name + ": Angry animation triggered.",
            this
        );
    }

    // =====================================
    // ALTERNATE DEPARTURE - AYU STYLE
    // =====================================

    private IEnumerator DepartureSequence()
    {
        // NEW:
        // Change to Angry animation when
        // player has returned to Booth.
        PlayAngryAnimation();

        // Rahmat reacts while Angry.
        if (dialogueManager != null &&
            reactionDialogue != null &&
            reactionDialogue.Length > 0)
        {
            yield return StartCoroutine(
                dialogueManager.PlayDialogue(
                    reactionDialogue
                )
            );
        }

        // Rahmat moves LEFT.
        yield return StartCoroutine(MoveToLeft());

        // Hide Rahmat and exit objects.
        HideExitObjects();

        // BIRD'S EYE warning after departure.

        if (dialogueManager != null &&
            radioDialogue != null &&
            radioDialogue.Length > 0)
        {
            DialogueVoiceSFX.Instance?.BeginBirdsEye();

            yield return StartCoroutine(
                dialogueManager.PlayDialogue(radioDialogue)
            );

            DialogueVoiceSFX.Instance?.EndBirdsEye();
        }


        onWarningFinished?.Invoke();

        IsRunning = false;
        HasFinished = true;
        documentsHidden = false;

        RestoreControls();

        Debug.Log(
            "RAHMAT: Alternate ending finished.",
            this
        );

        onDepartureFinished?.Invoke();
    }

    // =====================================
    // MOVE TO LEFT - SAME AS AYU
    // =====================================

    private IEnumerator MoveToLeft()
    {
        Vector3 start = character.position;

        float distanceX =
            leftTarget.position.x - start.x;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, moveDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            Vector3 offset = new Vector3(
                distanceX * t,
                0f,
                0f
            );

            character.position = SnapToPixel(
                start + offset
            );

            yield return null;
        }

        character.position = SnapToPixel(
            start + new Vector3(distanceX, 0f, 0f)
        );
    }

    // =====================================
    // HIDE AFTER DEPARTURE
    // =====================================

    private void HideExitObjects()
    {
        if (hideCharacterAtEnd && character != null)
            character.gameObject.SetActive(false);

        if (additionalExitObjects == null)
            return;

        foreach (GameObject obj in additionalExitObjects)
        {
            if (obj != null)
                obj.SetActive(false);
        }
    }

    // =====================================
    // RESET
    // =====================================

    public void ResetAlternateEnding()
    {
        StopAllCoroutines();
        RestoreControls();

        damageDetected = false;
        departureStarted = false;
        documentsHidden = false;

        IsRunning = false;
        HasFinished = false;

        if (breakableItems != null)
        {
            foreach (CargoBreakableItem item in breakableItems)
            {
                if (item != null)
                    item.ResetDamage();
            }
        }

        if (documentReturnController != null)
            documentReturnController.enabled = true;
    }

    // =====================================
    // PIXEL PERFECT
    // =====================================

    private Vector3 SnapToPixel(Vector3 position)
    {
        float ppu = Mathf.Max(1, pixelsPerUnit);

        position.x =
            Mathf.Round(position.x * ppu) / ppu;

        position.y =
            Mathf.Round(position.y * ppu) / ppu;

        return position;
    }
}
