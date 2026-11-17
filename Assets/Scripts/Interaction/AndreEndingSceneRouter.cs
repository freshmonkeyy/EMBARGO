
using UnityEngine;
using UnityEngine.SceneManagement;

public class AndreEndingSceneRouter : MonoBehaviour
{
    [Header("Ending Scenes")]
    public string withoutPinScene = "AndreBackboneEnding";
    public string withPinScene = "AndreBearerEnding";

    [Header("Runtime")]
    [SerializeField] private bool endingTriggered;

    // =====================================
    // CALLED BY ANDRE CARGO REVEAL
    // =====================================

    public void OpenAndreEnding()
    {
        if (endingTriggered)
            return;

        // Check the existing Davey pin system.
        bool wearingPin = WearPinDragDrop.WearingPin;

        string targetScene = wearingPin
            ? withPinScene
            : withoutPinScene;

        if (string.IsNullOrWhiteSpace(targetScene))
        {
            Debug.LogError(
                "ANDRE ENDING: Scene name is missing!",
                this
            );
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError(
                "ANDRE ENDING: Scene '" + targetScene +
                "' is not in the Build Scene List!",
                this
            );
            return;
        }

        endingTriggered = true;

        Debug.Log(
            wearingPin
                ? "ANDRE ENDING: BEARER - PIN WORN"
                : "ANDRE ENDING: BACKBONE - NO PIN",
            this
        );

        SceneManager.LoadScene(targetScene);
    }
}
