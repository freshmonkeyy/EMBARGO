
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(350)]
public class AndreCargoReveal : MonoBehaviour
{
    [Header("Current Encounter")]
    public EncounterManager encounterManager;
    public GameObject andreBoothCharacter;
    public DaveyArrival andreArrival;

    [Header("View System")]
    public ViewSwitcher viewSwitcher;

    [Header("Lock Left / Right Navigation")]
    public Collider2D[] navigationColliders;
    public Behaviour[] navigationScripts;

    [Header("Lock Other Interactions")]
    public Collider2D[] interactionColliders;
    public Behaviour[] interactionScripts;

    [Header("Andre's Friend")]
    public GameObject friendObject;
    public Animator friendAnimator;

    [Header("Opening Animation")]
    public string openingState = "AndreFriendOpening";

    [Min(0f)]
    public float openingDuration = 1f;

    [Header("Default Animation")]
    public string defaultState = "AndreFriendDefault";

    [Header("Cargo Dialogue")]
    public DialogueManager dialogueManager;
    public DialogueLine[] cargoDialogue;

    [Header("Events")]
    public UnityEvent onCargoSequenceFinished =
        new UnityEvent();

    [Header("Runtime")]
    [SerializeField] private bool sequenceStarted;
    [SerializeField] private bool sequenceFinished;

    public bool IsRunning =>
        sequenceStarted && !sequenceFinished;

    public bool HasFinished => sequenceFinished;

    // NEW: Keep first animation frame visible
    // while waiting for the player.
    private bool friendPrepared;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        // CHANGED:
        // Do not hide Andre's Friend.
        if (friendObject != null)
            friendObject.SetActive(true);

        // Pause the opening animation.
        if (friendAnimator != null)
            friendAnimator.speed = 0f;
    }

    // =====================================
    // CHECK CURRENT TRAVELER
    // =====================================

    private bool IsAndreCurrent()
    {
        if (encounterManager == null ||
            encounterManager.travelers == null ||
            andreBoothCharacter == null)
        {
            return false;
        }

        int index = encounterManager.CurrentIndex;

        if (index < 0 ||
            index >= encounterManager.travelers.Length)
        {
            return false;
        }

        TravelerEntry current =
            encounterManager.travelers[index];

        return current != null &&
               current.boothCharacter ==
               andreBoothCharacter;
    }

    // =====================================
    // PREPARE FRIEND BEFORE CARGO VIEW
    // =====================================

    private void PrepareFriend()
    {
        if (friendPrepared)
            return;

        if (friendObject == null ||
            friendAnimator == null)
            return;

        if (!friendObject.activeSelf)
            friendObject.SetActive(true);

        // Wait until Andre's cargo set is active.
        if (!friendObject.activeInHierarchy)
            return;

        // Display FIRST FRAME of Opening.
        // Window should still be closed here.
        friendAnimator.speed = 0f;

        PlayAnimatorState(
            friendAnimator,
            openingState
        );

        friendAnimator.Update(0f);

        friendPrepared = true;

        Debug.Log(
            "ANDRE: Friend ready on opening frame.",
            this
        );
    }

    // =====================================
    // WAIT FOR PLAYER TO ENTER CARGO
    // =====================================

    private void Update()
    {
        if (sequenceStarted || sequenceFinished)
            return;

        if (!IsAndreCurrent())
            return;

        // Prepare visual before the player
        // switches from Booth to Cargo.
        if (!friendPrepared)
            PrepareFriend();

        if (!friendPrepared)
            return;

        // Wait for Andre's opening dialogue.
        if (andreArrival != null &&
            andreArrival.IsRunning)
        {
            return;
        }

        if (viewSwitcher == null)
            return;

        // Player switches manually.
        if (!viewSwitcher.IsCargo ||
            viewSwitcher.IsMoving)
        {
            return;
        }

        BeginCargoSequence();
    }

    // =====================================
    // BEGIN CARGO SEQUENCE
    // =====================================

    public void BeginCargoSequence()
    {
        if (sequenceStarted ||
            sequenceFinished ||
            !IsAndreCurrent())
        {
            return;
        }

        if (viewSwitcher == null ||
            !viewSwitcher.IsCargo ||
            viewSwitcher.IsMoving)
        {
            return;
        }

        if (friendObject == null ||
            friendAnimator == null ||
            !friendPrepared)
        {
            Debug.LogError(
                "ANDRE: Friend is not ready!",
                this
            );

            return;
        }

        sequenceStarted = true;

        LockPlayerControls();

        Debug.Log(
            "ANDRE: Cargo reached. Controls LOCKED.",
            this
        );

        StartCoroutine(CargoSequence());
    }

    // =====================================
    // LOCK PLAYER CONTROLS
    // =====================================

    private void LockPlayerControls()
    {
        if (navigationColliders != null)
        {
            foreach (Collider2D collider
                in navigationColliders)
            {
                if (collider != null)
                    collider.enabled = false;
            }
        }

        if (navigationScripts != null)
        {
            foreach (Behaviour script
                in navigationScripts)
            {
                if (script != null &&
                    script != this &&
                    script != dialogueManager)
                {
                    script.enabled = false;
                }
            }
        }

        if (interactionColliders != null)
        {
            foreach (Collider2D collider
                in interactionColliders)
            {
                if (collider != null)
                    collider.enabled = false;
            }
        }

        if (interactionScripts != null)
        {
            foreach (Behaviour script
                in interactionScripts)
            {
                if (script != null &&
                    script != this &&
                    script != dialogueManager)
                {
                    script.enabled = false;
                }
            }
        }
    }

    // =====================================
    // CARGO CINEMATIC
    // =====================================

    private IEnumerator CargoSequence()
    {
        // 1. Opening animation starts
        // from its FIRST FRAME.
        // The Friend was already visible.
        friendAnimator.speed = 1f;

        PlayAnimatorState(
            friendAnimator,
            openingState
        );

        Debug.Log(
            "ANDRE: Opening animation started.",
            this
        );

        if (openingDuration > 0f)
        {
            yield return new WaitForSeconds(
                openingDuration
            );
        }

        // 2. Switch to Default animation.
        PlayAnimatorState(
            friendAnimator,
            defaultState
        );

        Debug.Log(
            "ANDRE: Friend switched to Default.",
            this
        );

        // 3. Cargo dialogue.
        if (dialogueManager != null &&
            cargoDialogue != null &&
            cargoDialogue.Length > 0)
        {
            yield return StartCoroutine(
                dialogueManager.PlayDialogue(
                    cargoDialogue
                )
            );
        }

        // 4. Finished; controls remain locked.
        sequenceFinished = true;

        Debug.Log(
            "ANDRE: Cargo cinematic finished.",
            this
        );

        onCargoSequenceFinished?.Invoke();
    }

    // =====================================
    // PLAY ANIMATOR STATE
    // =====================================

    private void PlayAnimatorState(
        Animator animator,
        string stateName)
    {
        if (animator == null ||
            string.IsNullOrWhiteSpace(stateName))
        {
            return;
        }

        string fullName = stateName.Contains(".")
            ? stateName
            : "Base Layer." + stateName;

        int fullHash =
            Animator.StringToHash(fullName);

        int shortHash =
            Animator.StringToHash(stateName);

        if (animator.HasState(0, fullHash))
        {
            animator.Play(fullHash, 0, 0f);
        }
        else if (animator.HasState(0, shortHash))
        {
            animator.Play(shortHash, 0, 0f);
        }
        else
        {
            Debug.LogWarning(
                "ANDRE: Animator state '" +
                stateName +
                "' not found on " +
                animator.gameObject.name,
                animator
            );
        }
    }
}
