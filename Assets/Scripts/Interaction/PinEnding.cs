
using UnityEngine;

public class PinEndingPrototype : MonoBehaviour
{
    public enum PinChoice
    {
        None,
        WearPin,
        LeavePin
    }

    [Header("Current Choice")]
    public PinChoice selectedChoice = PinChoice.None;

    [Header("Testing")]
    public bool showChoiceOnStart = true;

    private bool showingChoice;
    private bool showingEnding;

    private string endingTitle;
    private string endingDescription;

    private void Start()
    {
        if (showChoiceOnStart)
            OpenPinChoice();
    }

    // =====================================
    // PIN SELECTION
    // =====================================

    public void OpenPinChoice()
    {
        selectedChoice = PinChoice.None;

        showingChoice = true;
        showingEnding = false;
    }

    public void ChooseWearPin()
    {
        selectedChoice = PinChoice.WearPin;
        showingChoice = false;

        Debug.Log("Player chose to WEAR Davey's pin.");
    }

    public void ChooseLeavePin()
    {
        selectedChoice = PinChoice.LeavePin;
        showingChoice = false;

        Debug.Log("Player chose NOT to wear Davey's pin.");
    }

    // =====================================
    // FAKE ENDING TEST
    // =====================================

    public void TestEnding()
    {
        if (selectedChoice == PinChoice.None)
        {
            Debug.LogWarning("Choose the pin first!");
            return;
        }

        showingEnding = true;

        if (selectedChoice == PinChoice.WearPin)
        {
            endingTitle = "ENDING B - THE PIN";

            endingDescription =
                "Davey's men recognize the pin.\n\n" +
                "The player is told to escape into the forest.\n\n" +
                "Gunshots echo behind them.\n\n" +
                "FADE TO BLACK.";
        }
        else
        {
            endingTitle = "ENDING A - NO PIN";

            endingDescription =
                "A gun barrel appears from the vehicle.\n\n" +
                "Gunshots are heard off-screen.\n\n" +
                "The player falls to the ground.\n\n" +
                "Their fate remains unknown.\n\n" +
                "FADE TO BLACK.";
        }

        Debug.Log(endingTitle);
    }

    // =====================================
    // TEMPORARY TESTING UI
    // =====================================

    private void OnGUI()
    {
        float width = Mathf.Min(440f, Screen.width - 20f);
        float height = Mathf.Min(340f, Screen.height - 20f);

        Rect area = new Rect(
            (Screen.width - width) / 2f,
            (Screen.height - height) / 2f,
            width,
            height
        );

        if (showingChoice)
        {
            GUILayout.BeginArea(area, GUI.skin.box);

            GUILayout.Label("DAVEY'S PIN");

            GUILayout.Space(20);

            GUILayout.Label(
                "Do what you will with it.\n" +
                "Wear it or keep it on your desk."
            );

            GUILayout.Space(30);

            if (GUILayout.Button("WEAR THE PIN", GUILayout.Height(45)))
                ChooseWearPin();

            if (GUILayout.Button("LEAVE THE PIN", GUILayout.Height(45)))
                ChooseLeavePin();

            GUILayout.EndArea();
            return;
        }

        if (showingEnding)
        {
            GUILayout.BeginArea(area, GUI.skin.box);

            GUILayout.Label(endingTitle);

            GUILayout.Space(15);

            GUILayout.Label(endingDescription);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("RESET TEST", GUILayout.Height(40)))
                OpenPinChoice();

            GUILayout.EndArea();
            return;
        }

        GUILayout.BeginArea(area, GUI.skin.box);

        GUILayout.Label("PIN CHOICE SAVED");

        GUILayout.Space(15);

        GUILayout.Label("Choice: " + selectedChoice);

        GUILayout.Space(20);

        if (GUILayout.Button("TEST ENDING", GUILayout.Height(45)))
            TestEnding();

        if (GUILayout.Button("CHANGE CHOICE", GUILayout.Height(45)))
            OpenPinChoice();

        GUILayout.EndArea();
    }
}
