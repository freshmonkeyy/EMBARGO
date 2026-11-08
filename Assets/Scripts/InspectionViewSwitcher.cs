
using System.Collections;
using UnityEngine;

public class InspectionViewSwitcher : MonoBehaviour
{
    [Header("Top View")]
    public GameObject boothEnv;
    public GameObject standEnv;

    [Header("Inspection Items")]
    public Transform boothItems;
    public Transform cargoItems;

    [Header("Shared Background")]
    public SpriteRenderer inspectionBG;

    [Header("Transition")]
    public float duration = 0.5f;
    public int pixelsPerUnit = 16;

    private const float slideDistance = 45f;

    private bool isBooth = true;
    private bool isMoving = false;

    private Color boothColor;
    private Color cargoColor;

    void Start()
    {
        boothColor = inspectionBG.color;

        // cargo slightly darker
        cargoColor = new Color(
            boothColor.r * 0.75f,
            boothColor.g * 0.75f,
            boothColor.b * 0.75f,
            boothColor.a
        );

        // start in booth
        boothEnv.SetActive(true);
        standEnv.SetActive(false);

        SetX(boothItems, 0f);
        SetX(cargoItems, -slideDistance);

        inspectionBG.color = boothColor;
    }

    public void ShowCargo()
    {
        if (isMoving || !isBooth) return;
        StartCoroutine(SwitchView(true));
    }

    public void ShowBooth()
    {
        if (isMoving || isBooth) return;
        StartCoroutine(SwitchView(false));
    }

    IEnumerator SwitchView(bool goToCargo)
    {
        isMoving = true;

        float boothStart = boothItems.localPosition.x;
        float cargoStart = cargoItems.localPosition.x;

        float boothEnd = goToCargo ? slideDistance : 0f;
        float cargoEnd = goToCargo ? 0f : -slideDistance;

        Color startColor = inspectionBG.color;
        Color endColor = goToCargo ? cargoColor : boothColor;

        // switch upper env
        boothEnv.SetActive(!goToCargo);
        standEnv.SetActive(goToCargo);

        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.01f, duration);

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / safeDuration);
            t = t * t * (3f - 2f * t);

            SetX(
                boothItems,
                Mathf.Lerp(boothStart, boothEnd, t)
            );

            SetX(
                cargoItems,
                Mathf.Lerp(cargoStart, cargoEnd, t)
            );

            inspectionBG.color = Color.Lerp(
                startColor, endColor, t
            );

            yield return null;
        }

        SetX(boothItems, boothEnd);
        SetX(cargoItems, cargoEnd);

        inspectionBG.color = endColor;

        isBooth = !goToCargo;
        isMoving = false;
    }

    void SetX(Transform target, float x)
    {
        Vector3 pos = target.localPosition;

        pos.x = Mathf.Round(x * pixelsPerUnit)
                / pixelsPerUnit;

        target.localPosition = pos;
    }
}
