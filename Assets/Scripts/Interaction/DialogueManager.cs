
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class DialogueLine
{
    public string speaker;

    [TextArea(2, 5)]
    public string text;
}

public class DialogueManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject dialoguePanel;
    public TMP_Text dialogueText;
    public Image nextIndicator;

    [Header("Text Animation")]
    public float characterDelay = 0.035f;

    public bool IsPlaying { get; private set; }

    public event Action<string, string> OnLineDisplayed;

    private DialogueLine[] currentLines;
    private int currentIndex;

    private Coroutine typingRoutine;
    private bool textFinished;

    void Awake()
    {
        // Hide the indicator at the beginning
        if (nextIndicator != null)
            nextIndicator.gameObject.SetActive(false);

        // Hide the dialogue panel initially
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    public IEnumerator PlayDialogue(DialogueLine[] lines)
    {
        if (lines == null || lines.Length == 0)
            yield break;

        if (dialoguePanel == null ||
            dialogueText == null ||
            nextIndicator == null)
        {
            Debug.LogError(
                "DialogueManager is missing UI references",
                this
            );

            yield break;
        }

        // Wait for any previous dialogue to finish
        yield return new WaitUntil(() => !IsPlaying);

        currentLines = lines;
        currentIndex = 0;

        IsPlaying = true;
        dialoguePanel.SetActive(true);

        ShowCurrentLine();

        // Wait until all dialogue lines are completed
        yield return new WaitUntil(() => !IsPlaying);
    }

    private void ShowCurrentLine()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }

        DialogueLine line = currentLines[currentIndex];

        // Display dialogue without the speaker's name
        dialogueText.text = line.text;
        dialogueText.color = Color.white;
        dialogueText.maxVisibleCharacters = 0;

        textFinished = false;

        // Hide indicator while the text is typing
        nextIndicator.gameObject.SetActive(false);

        // Save the line for the future audio transcript
        OnLineDisplayed?.Invoke(line.speaker, line.text);

        typingRoutine = StartCoroutine(TypeCurrentLine());
    }

    private IEnumerator TypeCurrentLine()
    {
        dialogueText.ForceMeshUpdate();

        int totalCharacters =
            dialogueText.textInfo.characterCount;

        // Reveal characters one by one
        for (int i = 1; i <= totalCharacters; i++)
        {
            dialogueText.maxVisibleCharacters = i;

            if (characterDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(
                    characterDelay
                );
            }
            else
            {
                yield return null;
            }
        }

        // Show the complete dialogue text
        dialogueText.maxVisibleCharacters = int.MaxValue;

        textFinished = true;
        typingRoutine = null;

        // Show indicator only after typing finishes
        nextIndicator.gameObject.SetActive(true);
    }

    public void NextLine()
    {
        // Do not continue until the text has finished typing
        if (!IsPlaying || !textFinished)
            return;

        nextIndicator.gameObject.SetActive(false);

        currentIndex++;

        if (currentIndex >= currentLines.Length)
        {
            EndDialogue();
            return;
        }

        ShowCurrentLine();
    }

    private void EndDialogue()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }

        IsPlaying = false;
        textFinished = false;
        currentLines = null;

        nextIndicator.gameObject.SetActive(false);
        dialoguePanel.SetActive(false);
    }
}
