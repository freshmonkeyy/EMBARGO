
using System.Collections;
using UnityEngine;

public class ViewSwitcher : MonoBehaviour
{
    [Header("top view")]
    public GameObject boothEnv;
    public GameObject cargoEnv;

    [Header("inspection desk")]
    public Transform boothItems;
    public Transform cargoItems;
    public SpriteRenderer inspectionBG;

    [Header("transition settings")]
    public int screenWidthPixels = 720;
    public int pixelsPerUnit = 16;
    public float transitionDuration = 0.5f;

    public bool IsMoving { get; private set; }
    public bool IsCargo { get; private set; }

    private Vector3 boothHome;
    private Vector3 cargoHome;
    private Color normalDeskColor;
    private float slideDistance;

    void Start()
    {
        // save the original positions
        boothHome = boothItems.localPosition;
        cargoHome = cargoItems.localPosition;
        normalDeskColor = inspectionBG.color;

        slideDistance = (float)screenWidthPixels / Mathf.Max(1, pixelsPerUnit);

        // start at the booth
        boothItems.localPosition = boothHome;
        cargoItems.localPosition = cargoHome + Vector3.left * slideDistance;
        boothEnv.SetActive(true);
        cargoEnv.SetActive(false);
        IsCargo = false;
    }

    public void GoToCargo()
    {
        if (!IsCargo && !IsMoving)
            StartCoroutine(ChangeView(true));
    }

    public void GoToBooth()
    {
        if (IsCargo && !IsMoving)
            StartCoroutine(ChangeView(false));
    }

    private IEnumerator ChangeView(bool toCargo)
    {
        IsMoving = true;

        Vector3 boothStart = boothItems.localPosition;
        Vector3 cargoStart = cargoItems.localPosition;

        Vector3 boothEnd = boothHome +
            (toCargo ? Vector3.right * slideDistance : Vector3.zero);

        Vector3 cargoEnd = cargoHome +
            (toCargo ? Vector3.zero : Vector3.left * slideDistance);

        Color fromColor = inspectionBG.color;

        Color toColor = toCargo
            ? new Color(
                normalDeskColor.r * 0.8f,
                normalDeskColor.g * 0.8f,
                normalDeskColor.b * 0.8f,
                normalDeskColor.a)
            : normalDeskColor;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, transitionDuration);
        bool switchedTop = false;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f, 1f,
                Mathf.Clamp01(elapsed / duration)
            );

            boothItems.localPosition =
                Snap(Vector3.Lerp(boothStart, boothEnd, t));

            cargoItems.localPosition =
                Snap(Vector3.Lerp(cargoStart, cargoEnd, t));

            inspectionBG.color =
                Color.Lerp(fromColor, toColor, t);

            // swap the upper scene halfway through
            if (!switchedTop && t >= 0.5f)
            {
                boothEnv.SetActive(!toCargo);
                cargoEnv.SetActive(toCargo);
                switchedTop = true;
            }

            yield return null;
        }

        boothItems.localPosition = Snap(boothEnd);
        cargoItems.localPosition = Snap(cargoEnd);
        inspectionBG.color = toColor;

        boothEnv.SetActive(!toCargo);
        cargoEnv.SetActive(toCargo);

        IsCargo = toCargo;
        IsMoving = false;
    }

    private Vector3 Snap(Vector3 position)
    {
        int ppu = Mathf.Max(1, pixelsPerUnit);

        position.x = Mathf.Round(position.x * ppu) / ppu;
        position.y = Mathf.Round(position.y * ppu) / ppu;

        return position;
    }
}
