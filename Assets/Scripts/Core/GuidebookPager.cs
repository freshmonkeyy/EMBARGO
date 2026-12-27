using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider2D))]
public class GuidebookPager : MonoBehaviour, IPointerClickHandler
{
    [Header("Main Book Renderer")]
    public SpriteRenderer bookRenderer;

    [Header("Pages - In Order")]
    public Sprite[] pageSprites = new Sprite[3];

    [Header("Inspection Fields Per Page")]
    public GameObject[] pageFieldGroups = new GameObject[3];

    [Header("Page Navigation")]
    public int startPage = 0;

    [Range(0.1f, 0.5f)]
    public float pageTurnEdgeFraction = 0.25f;

    [Header("Page Sound")]
    [Tooltip("ONE single page turn.")]
    public AudioClip pageSound;

    [Range(0f, 1f)]
    public float pageVolume = 1f;

    private AudioSource pageSource;

    public int CurrentPageIndex { get; private set; }

    public int PageCount =>
        pageSprites != null ? pageSprites.Length : 0;

    private void Awake()
    {
        if (bookRenderer == null)
            bookRenderer = GetComponent<SpriteRenderer>();

        if (bookRenderer == null || PageCount == 0)
        {
            Debug.LogError(
                "GuidebookPager: Missing book renderer or pages.",
                this
            );
            return;
        }

        ShowPage(Mathf.Clamp(
            startPage, 0, PageCount - 1
        ));
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        // Do not change pages while dragging
        if (eventData.dragging)
            return;

        if (bookRenderer == null || bookRenderer.sprite == null)
            return;

        Camera cam = eventData.pressEventCamera;

        if (cam == null)
            cam = Camera.main;

        if (cam == null)
            return;

        float depth = Mathf.Abs(
            bookRenderer.transform.position.z -
            cam.transform.position.z
        );

        Vector3 worldPoint = cam.ScreenToWorldPoint(
            new Vector3(
                eventData.position.x,
                eventData.position.y,
                depth
            )
        );

        // Convert mouse position to book-local coordinates
        Vector3 localPoint =
            bookRenderer.transform.InverseTransformPoint(worldPoint);

        Bounds spriteBounds = bookRenderer.sprite.bounds;

        if (spriteBounds.size.x <= 0f)
            return;

        // Ignore clicks above/below the book
        if (localPoint.y < spriteBounds.min.y ||
            localPoint.y > spriteBounds.max.y)
            return;

        float normalizedX = Mathf.InverseLerp(
            spriteBounds.min.x,
            spriteBounds.max.x,
            localPoint.x
        );

        // Forward clicks to the active InspectionField
        // when Inspection Mode is enabled.
        if (InspectController.Instance != null &&
            InspectController.Instance.IsActive)
        {
            // Keep the outer edges available for page turning.
            bool isPageEdge =
                normalizedX <= pageTurnEdgeFraction ||
                normalizedX >= 1f - pageTurnEdgeFraction;

            if (!isPageEdge)
            {
                InspectionField[] fields =
                    GetComponentsInChildren<InspectionField>();

                foreach (InspectionField field in fields)
                {
                    if (field == null || !field.isActiveAndEnabled)
                        continue;

                    Collider2D fieldCollider =
                        field.GetComponent<Collider2D>();

                    if (fieldCollider != null &&
                        fieldCollider.enabled &&
                        fieldCollider.OverlapPoint(worldPoint))
                    {
                        Debug.Log(
                            "Guidebook Inspection: " + field.name
                        );

                        InspectController.Instance.SelectField(field);
                        return;
                    }
                }

                // Do not turn pages when clicking the center
                // during Inspection Mode.
                return;
            }
        }

        Debug.Log(
            "Guidebook clicked. X: " + normalizedX,
            this
        );

        // Left edge = Previous
        if (normalizedX <= pageTurnEdgeFraction)
        {
            PreviousPage();
        }
        // Right edge = Next
        else if (normalizedX >= 1f - pageTurnEdgeFraction)
        {
            NextPage();
        }
    }

    public void NextPage()
    {
        if (CurrentPageIndex >= PageCount - 1)
            return;

        TurnTo(CurrentPageIndex + 1);
    }

    public void PreviousPage()
    {
        if (CurrentPageIndex <= 0)
            return;

        TurnTo(CurrentPageIndex - 1);
    }

    // Changes the page and plays the paper sound.
    private void TurnTo(int index)
    {
        ShowPage(index);

        // No sound if the page didn't really change.
        if (CurrentPageIndex != index || pageSound == null)
            return;

        if (pageSource == null)
        {
            pageSource = gameObject.AddComponent<AudioSource>();
            pageSource.playOnAwake = false;
            pageSource.spatialBlend = 0f;
        }

        // Cut the last page sound, like the stamps.
        pageSource.Stop();
        pageSource.PlayOneShot(pageSound, pageVolume);
    }

    public void ShowPage(int index)
    {
        if (index < 0 || index >= PageCount)
            return;

        if (pageSprites[index] == null)
        {
            Debug.LogWarning(
                "Missing sprite for page " + (index + 1),
                this
            );
            return;
        }

        // Clear selection before disabling old fields
        if (InspectController.Instance != null &&
            InspectController.Instance.IsActive)
        {
            InspectController.Instance
                .CancelSelectionForPageChange();
        }

        CurrentPageIndex = index;

        bookRenderer.sprite = pageSprites[index];

        for (int i = 0; i < pageFieldGroups.Length; i++)
        {
            if (pageFieldGroups[i] != null)
            {
                pageFieldGroups[i].SetActive(
                    i == CurrentPageIndex
                );
            }
        }

        Debug.Log(
            "Guidebook: Page " +
            (CurrentPageIndex + 1) + "/" + PageCount,
            this
        );
    }
}