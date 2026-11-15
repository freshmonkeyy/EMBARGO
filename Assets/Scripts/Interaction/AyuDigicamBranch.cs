
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class AyuDigiCamBranch : MonoBehaviour
{
    [Header("Existing Systems")]
    public DigiCamViewer digiCam;
    public ViewSwitcher viewSwitcher;
    public EncounterInteraction ayuInteraction;
    public DialogueManager dialogueManager;

    [Header("Departure System")]
    public AyuDeleteDeparture ayuDeparture;

    [Header("Ayu Angry Animation")]
    public Animator ayuAnimator;
    public string angryTrigger = "Angry";

    [Header("Delete Branch Dialogue")]
    public DialogueLine[] angryDialogue;

    [Header("After Angry Dialogue")]
    public UnityEvent onDeleteEnding;

    [Header("Timing")]
    public float minimumAnimationHold = 0.3f;

    private int previousPhotoIndex;

    private bool hasViewedPhotos;
    private bool extraInfoUnlocked;

    private bool deleteDetected;
    private bool deleteDialogueStarted;

    private void Start()
    {
        if (digiCam != null)
        {
            previousPhotoIndex =
                digiCam.CurrentPhotoIndex;
        }
    }

    // =====================================
    // CAMERA STATE
    // =====================================

    private void Update()
    {
        if (digiCam == null ||
            viewSwitcher == null)
        {
            return;
        }

        // =================================
        // DELETE BRANCH
        // =================================

        if (digiCam.PhotosDeleted)
        {
            // FIRST: Hide documents immediately
            // when player confirms DELETE ALL.

            if (!deleteDetected)
            {
                deleteDetected = true;

                if (ayuDeparture != null)
                {
                    ayuDeparture.HideDocuments();
                }
                else
                {
                    Debug.LogError(
                        "AyuDigiCamBranch: " +
                        "Ayu Departure is not assigned!",
                        this
                    );
                }

                Debug.Log(
                    "Ayu: Photos deleted. " +
                    "Waiting for player to return.",
                    this
                );
            }

            // SECOND: Wait for manual Back.
            // Do not change the view automatically.

            if (!deleteDialogueStarted &&
                !viewSwitcher.IsCargo &&
                !viewSwitcher.IsMoving)
            {
                deleteDialogueStarted = true;

                StartCoroutine(
                    RunDeleteDialogue()
                );
            }

            return;
        }

        // =================================
        // GREEN BRANCH
        // =================================

        if (digiCam.CurrentPhotoIndex !=
            previousPhotoIndex)
        {
            previousPhotoIndex =
                digiCam.CurrentPhotoIndex;

            hasViewedPhotos = true;
        }

        if (hasViewedPhotos &&
            !extraInfoUnlocked &&
            !viewSwitcher.IsCargo &&
            !viewSwitcher.IsMoving)
        {
            if (ayuInteraction != null)
            {
                ayuInteraction
                    .UnlockDiscrepancyDialogue();

                extraInfoUnlocked = true;

                Debug.Log(
                    "Ayu: Extra camera dialogue unlocked.",
                    this
                );
            }
        }
    }

    // =====================================
    // DELETE DIALOGUE
    // =====================================

    private IEnumerator RunDeleteDialogue()
    {
        Debug.Log(
            "Ayu: Player returned to Booth.",
            this
        );

        // Lock normal interaction only
        // AFTER player returns to Booth.

        if (ayuInteraction != null)
        {
            ayuInteraction.enabled = false;
        }

        // Start Angry animation.
        if (ayuAnimator != null &&
            !string.IsNullOrEmpty(angryTrigger))
        {
            ayuAnimator.SetTrigger(
                angryTrigger
            );

            Debug.Log(
                "Ayu: Angry animation started.",
                this
            );
        }

        // Play Angry dialogue.
        if (dialogueManager != null &&
            angryDialogue != null &&
            angryDialogue.Length > 0)
        {
            yield return StartCoroutine(
                dialogueManager.PlayDialogue(
                    angryDialogue
                )
            );
        }
        else
        {
            yield return new WaitForSeconds(
                Mathf.Max(
                    0f,
                    minimumAnimationHold
                )
            );
        }

        Debug.Log(
            "Ayu: Angry dialogue finished.",
            this
        );

        // Start Left departure through UnityEvent.
        onDeleteEnding?.Invoke();
    }

    // =====================================
    // RESET
    // =====================================

    public void ResetBranch()
    {
        StopAllCoroutines();

        hasViewedPhotos = false;
        extraInfoUnlocked = false;

        deleteDetected = false;
        deleteDialogueStarted = false;

        if (digiCam != null)
        {
            previousPhotoIndex =
                digiCam.CurrentPhotoIndex;
        }

        if (ayuInteraction != null)
        {
            ayuInteraction.enabled = true;
        }

        if (ayuDeparture != null)
        {
            ayuDeparture.ResetDeparture();
        }
    }
}
