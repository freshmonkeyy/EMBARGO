
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[Serializable]
public class DialogueLine
{
    // Kept for compatibility with existing dialogue data.
    // You do NOT need to assign a speaker.
    [HideInInspector]
    public string speaker;

    [TextArea(2, 5)]
    public string text;
}

public class DialogueManager : MonoBehaviour
{
    [Header("Dialogue UI")]
    public GameObject dialoguePanel;
    public TMP_Text dialogueText;
    public GameObject nextIndicator;

    [Header("Optional Next Button")]
    public Button nextButton;

    [Header("Typewriter Settings")]
    [Min(0.001f)]
    public float typingSpeed = 0.035f;

    [Header("Input")]
    public bool clickDialoguePanelToAdvance = true;
    public bool spaceToAdvance = true;

    [Min(0f)]
    public float minimumClickInterval = 0.08f;

    [Header("Runtime")]
    public bool IsPlaying { get; private set; }
    public bool IsTyping { get; private set; }

    // Used by DialogueVoiceSFX.
    public event Action<string, string> OnLineDisplayed;

    private DialogueLine[] currentLines;
    private int currentLineIndex;

    private Coroutine typingCoroutine;

    private int lineStartedFrame;
    private int lastAdvanceFrame = -1;
    private float lastAdvanceTime = -999f;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        IsPlaying = false;
        IsTyping = false;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (nextIndicator != null)
            nextIndicator.SetActive(false);

        if (dialogueText != null)
        {
            dialogueText.text = "";
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }

        if (nextButton != null)
            nextButton.onClick.AddListener(NextLine);
    }

    // =====================================
    // INPUT
    // =====================================

    private void Update()
    {
        if (!IsPlaying)
            return;

        if (spaceToAdvance &&
            Input.GetKeyDown(KeyCode.Space))
        {
            NextLine();
            return;
        }

        // Mouse release is used to prevent
        // conflicts with UI Button.onClick.
        if (clickDialoguePanelToAdvance &&
            Input.GetMouseButtonUp(0) &&
            IsMouseOverDialoguePanel())
        {
            NextLine();
        }
    }

    // =====================================
    // CHECK DIALOGUE PANEL
    // =====================================

    private bool IsMouseOverDialoguePanel()
    {
        if (dialoguePanel == null)
            return false;

        RectTransform rect =
            dialoguePanel.GetComponent<RectTransform>();

        if (rect == null)
            return false;

        Canvas canvas =
            dialoguePanel.GetComponentInParent<Canvas>();

        Camera uiCamera = null;

        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }

        return RectTransformUtility
            .RectangleContainsScreenPoint(
                rect,
                Input.mousePosition,
                uiCamera
            );
    }

    // =====================================
    // PLAY DIALOGUE
    // =====================================

    public IEnumerator PlayDialogue(DialogueLine[] lines)
    {
        if (lines == null || lines.Length == 0)
            yield break;

        if (dialoguePanel == null ||
            dialogueText == null)
        {
            Debug.LogError(
                "DialogueManager: Dialogue UI is missing!",
                this
            );

            yield break;
        }

        // Wait for previous dialogue to finish.
        while (IsPlaying)
            yield return null;

        currentLines = lines;
        currentLineIndex = 0;

        IsPlaying = true;
        dialoguePanel.SetActive(true);

        ShowCurrentLine();

        while (IsPlaying)
            yield return null;
    }

    // =====================================
    // SHOW CURRENT LINE
    // =====================================

    private void ShowCurrentLine()
    {
        if (currentLines == null ||
            currentLineIndex >= currentLines.Length)
        {
            EndDialogue();
            return;
        }

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        DialogueLine line =
            currentLines[currentLineIndex];

        string content =
            line != null ? line.text ?? "" : "";

        string speaker =
            line != null ? line.speaker ?? "" : "";

        dialogueText.text = content;

        // Hide all text before typewriter starts.
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();

        if (nextIndicator != null)
            nextIndicator.SetActive(false);

        IsTyping = true;
        lineStartedFrame = Time.frameCount;

        // Tell DialogueVoiceSFX a new line started.
        OnLineDisplayed?.Invoke(speaker, content);

        typingCoroutine =
            StartCoroutine(TypeDialogue());
    }

    // =====================================
    // TYPEWRITER
    // =====================================

    private IEnumerator TypeDialogue()
    {
        dialogueText.ForceMeshUpdate();

        int totalCharacters =
            dialogueText.textInfo.characterCount;

        for (int i = 0; i < totalCharacters; i++)
        {
            yield return new WaitForSecondsRealtime(
                typingSpeed
            );

            if (!IsTyping)
                yield break;

            dialogueText.maxVisibleCharacters = i + 1;
        }

        typingCoroutine = null;
        CompleteCurrentLine();
    }

    // =====================================
    // FINISH TYPEWRITER
    // =====================================

    private void CompleteCurrentLine()
    {
        if (!IsTyping)
            return;

        IsTyping = false;

        // Reveal the FULL current line.
        dialogueText.maxVisibleCharacters = int.MaxValue;

        if (nextIndicator != null)
            nextIndicator.SetActive(true);
    }

    // =====================================
    // NEXT LINE / SKIP TYPEWRITER
    // =====================================

    public void NextLine()
    {
        if (!IsPlaying)
            return;

        // Prevent two input sources from
        // advancing in the same frame.
        if (lastAdvanceFrame == Time.frameCount)
            return;

        // Prevent duplicate UI/mouse events.
        if (Time.unscaledTime - lastAdvanceTime <
            minimumClickInterval)
            return;

        // Don't skip on the same frame
        // the dialogue was opened.
        if (lineStartedFrame == Time.frameCount)
            return;

        lastAdvanceFrame = Time.frameCount;
        lastAdvanceTime = Time.unscaledTime;

        // FIRST CLICK WHILE TYPING:
        // Complete the current line only.
        if (IsTyping)
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            CompleteCurrentLine();
            return;
        }

        // SECOND CLICK:
        // Continue to the next line.
        currentLineIndex++;

        if (currentLines == null ||
            currentLineIndex >= currentLines.Length)
        {
            EndDialogue();
            return;
        }

        ShowCurrentLine();
    }

    // =====================================
    // END DIALOGUE
    // =====================================

    private void EndDialogue()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        IsPlaying = false;
        IsTyping = false;

        currentLines = null;
        currentLineIndex = 0;

        if (nextIndicator != null)
            nextIndicator.SetActive(false);

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (dialogueText != null)
        {
            dialogueText.text = "";
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }
    }

    // =====================================
    // CLEANUP
    // =====================================

    private void OnDestroy()
    {
        if (nextButton != null)
            nextButton.onClick.RemoveListener(NextLine);
    }
}
