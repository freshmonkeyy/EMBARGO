
using System.Collections;
using UnityEngine;

public class ViewSwitcher : MonoBehaviour
{
    [Header("Top View")]
    public Transform boothEnv;
    public Transform standEnv;

    [Header("Inspection Items")]
    public Transform boothItems;
    public Transform cargoItems;

    [Header("Desk Brightness")]
    public SpriteRenderer inspectionBG;

    public Color boothDeskColor =
        new Color(0.65f, 0.65f, 0.65f, 1f);

    public Color cargoDeskColor = Color.white;

    [Header("Transition Settings")]
    public int screenWidthPixels = 496;
    public int pixelsPerUnit = 16;
    public float transitionDuration = 0.7f;
    public bool snapToPixels = true;

    public bool IsMoving { get; private set; }
    public bool IsCargo { get; private set; }

    private Vector3 boothEnvHome;
    private Vector3 standEnvHome;

    private Vector3 boothItemsHome;
    private Vector3 cargoItemsHome;

    private float slideDistance;

    void Awake()
    {
        if (boothEnv == null ||
            standEnv == null ||
            boothItems == null ||
            cargoItems == null)
        {
            Debug.LogError(
                "view switcher is missing references",
                this
            );

            enabled = false;
            return;
        }

        // calculate the width of one view
        slideDistance =
            (float)screenWidthPixels /
            Mathf.Max(1, pixelsPerUnit);

        // remember the original positions
        boothEnvHome = boothEnv.localPosition;
        standEnvHome = standEnv.localPosition;

        boothItemsHome = boothItems.localPosition;
        cargoItemsHome = cargoItems.localPosition;

        // keep both environments active for sliding
        boothEnv.gameObject.SetActive(true);
        standEnv.gameObject.SetActive(true);

        IsMoving = false;
        IsCargo = false;

        // start at the booth
        ApplyView(false);
    }

    public void GoToCargo()
    {
        if (IsMoving || IsCargo)
            return;

        StartCoroutine(SlideToView(true));
    }

    public void GoToBooth()
    {
        if (IsMoving || !IsCargo)
            return;

        StartCoroutine(SlideToView(false));
    }

    private IEnumerator SlideToView(bool toCargo)
    {
        IsMoving = true;

        // save the current positions
        Vector3 boothStart = boothEnv.localPosition;
        Vector3 standStart = standEnv.localPosition;

        Vector3 boothItemsStart = boothItems.localPosition;
        Vector3 cargoItemsStart = cargoItems.localPosition;

        // booth is on the right and cargo is on the left
        Vector3 boothTarget =
            boothEnvHome +
            Vector3.right * (toCargo ? slideDistance : 0f);

        Vector3 standTarget =
            standEnvHome +
            Vector3.left * (toCargo ? 0f : slideDistance);

        // preserve the existing lower desk directions
        Vector3 boothItemsTarget =
            boothItemsHome +
            Vector3.right * (toCargo ? slideDistance : 0f);

        Vector3 cargoItemsTarget =
            cargoItemsHome +
            Vector3.left * (toCargo ? 0f : slideDistance);

        Color startDeskColor = inspectionBG != null
            ? inspectionBG.color
            : Color.white;

        Color targetDeskColor = toCargo
            ? cargoDeskColor
            : boothDeskColor;

        float elapsed = 0f;
        float duration = Mathf.Max(
            0.01f,
            transitionDuration
        );

        // animate both environments and document groups
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // smooth movement
            t = Mathf.SmoothStep(0f, 1f, t);

            boothEnv.localPosition = SlidePosition(
                boothStart,
                boothTarget,
                t
            );

            standEnv.localPosition = SlidePosition(
                standStart,
                standTarget,
                t
            );

            boothItems.localPosition = SlidePosition(
                boothItemsStart,
                boothItemsTarget,
                t
            );

            cargoItems.localPosition = SlidePosition(
                cargoItemsStart,
                cargoItemsTarget,
                t
            );

            // booth is darker and cargo is brighter
            if (inspectionBG != null)
            {
                inspectionBG.color = Color.Lerp(
                    startDeskColor,
                    targetDeskColor,
                    t
                );
            }

            yield return null;
        }

        IsCargo = toCargo;

        // make sure everything stops at exact positions
        ApplyView(IsCargo);

        IsMoving = false;
    }

    private Vector3 SlidePosition(
        Vector3 start,
        Vector3 target,
        float t)
    {
        Vector3 position = Vector3.Lerp(
            start,
            target,
            t
        );

        // prevent subpixel movement
        if (snapToPixels && pixelsPerUnit > 0)
        {
            position.x =
                Mathf.Round(position.x * pixelsPerUnit) /
                pixelsPerUnit;
        }

        return position;
    }

    private void ApplyView(bool cargo)
    {
        // upper view
        // booth is on the right
        // cargo is on the left

        boothEnv.localPosition =
            boothEnvHome +
            Vector3.right * (cargo ? slideDistance : 0f);

        standEnv.localPosition =
            standEnvHome +
            Vector3.left * (cargo ? 0f : slideDistance);

        // lower inspection items
        boothItems.localPosition =
            boothItemsHome +
            Vector3.right * (cargo ? slideDistance : 0f);

        cargoItems.localPosition =
            cargoItemsHome +
            Vector3.left * (cargo ? 0f : slideDistance);

        // apply desk brightness
        if (inspectionBG != null)
        {
            inspectionBG.color = cargo
                ? cargoDeskColor
                : boothDeskColor;
        }
    }
}
