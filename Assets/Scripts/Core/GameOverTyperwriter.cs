
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverTypewriter : MonoBehaviour
{
    [Header("Game Over Text")]
    public TMP_Text gameOverText;

    [TextArea]
    public string message = "GAME OVER";

    [Header("Typing Animation")]
    public float startDelay = 0.5f;
    public float letterInterval = 0.15f;

    [Header("Scene Transition")]
    public string gameOverSceneName = "GameOver";

    // =====================================
    // START
    // =====================================

    private void Start()
    {
        if (gameOverText != null)
        {
            StartCoroutine(TypeGameOver());
        }
    }

    // =====================================
    // TYPEWRITER ANIMATION
    // =====================================

    private IEnumerator TypeGameOver()
    {
        gameOverText.text = message;

        gameOverText.ForceMeshUpdate();

        // Hide all characters initially.
        gameOverText.maxVisibleCharacters = 0;

        yield return new WaitForSecondsRealtime(
            startDelay
        );

        int totalCharacters =
            gameOverText.textInfo.characterCount;

        // Reveal one character at a time.
        for (int i = 1; i <= totalCharacters; i++)
        {
            gameOverText.maxVisibleCharacters = i;

            yield return new WaitForSecondsRealtime(
                letterInterval
            );
        }

        Debug.Log(
            "GAME OVER: Typewriter animation finished.",
            this
        );
    }

    // =====================================
    // LOAD GAME OVER SCENE
    // =====================================

    public void OpenGameOverScene()
    {
        Debug.Log(
            "Loading GAME OVER scene...",
            this
        );

        SceneManager.LoadScene(
            gameOverSceneName
        );
    }
}
