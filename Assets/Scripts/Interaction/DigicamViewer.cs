
using UnityEngine;
using UnityEngine.EventSystems;

public class DigiCamViewer : MonoBehaviour, IPointerClickHandler
{
    [Header("Camera Display")]
    public SpriteRenderer cameraRenderer;

    [Header("Photos - In Order")]
    public Sprite[] photos = new Sprite[3];

    [Header("Empty Camera")]
    public Sprite emptyCameraSprite;

    [Header("Buttons")]
    public Collider2D greenButtonHitbox;
    public Collider2D pinkButtonHitbox;

    [Header("Delete All Prompt")]
    public GameObject deleteAllPrompt;

    [Header("Settings")]
    public bool loopPhotos = true;
    public bool debugClicks = false;

    private int currentPhotoIndex = 0;
    private bool deletePromptOpen = false;
    private bool photosDeleted = false;

    public int CurrentPhotoIndex => currentPhotoIndex;
    public bool PhotosDeleted => photosDeleted;

    private void Awake()
    {
        currentPhotoIndex = 0;
        deletePromptOpen = false;
        photosDeleted = false;

        if (deleteAllPrompt != null)
            deleteAllPrompt.SetActive(false);

        ShowCurrentPhoto();
    }

    // =====================================
    // BUTTON INPUT
    // =====================================

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        Camera cam = eventData.pressEventCamera;

        if (cam == null)
            cam = Camera.main;

        if (cam == null)
            return;

        Vector2 mouseWorld = GetMouseWorld(
            eventData.position,
            cam
        );

        // Pink button has priority.
        if (pinkButtonHitbox != null &&
            pinkButtonHitbox.OverlapPoint(mouseWorld))
        {
            PressPinkButton();
            return;
        }

        if (greenButtonHitbox != null &&
            greenButtonHitbox.OverlapPoint(mouseWorld))
        {
            PressGreenButton();
            return;
        }
    }

    // =====================================
    // GREEN BUTTON
    // =====================================

    private void PressGreenButton()
    {
        if (debugClicks)
            Debug.Log("DigiCam: Green button clicked.", this);

        // No photos remain after deletion.
        if (photosDeleted)
            return;

        // Green cancels the delete prompt.
        if (deletePromptOpen)
        {
            SetDeletePrompt(false);
            return;
        }

        NextPhoto();
    }

    private void NextPhoto()
    {
        if (photos == null || photos.Length == 0)
            return;

        currentPhotoIndex++;

        if (currentPhotoIndex >= photos.Length)
        {
            if (loopPhotos)
                currentPhotoIndex = 0;
            else
                currentPhotoIndex = photos.Length - 1;
        }

        ShowCurrentPhoto();
    }

    // =====================================
    // PINK BUTTON
    // =====================================

    private void PressPinkButton()
    {
        if (debugClicks)
            Debug.Log("DigiCam: Pink button clicked.", this);

        if (photosDeleted)
            return;

        // First click: show DELETE ALL prompt.
        if (!deletePromptOpen)
        {
            SetDeletePrompt(true);
            return;
        }

        // Second click: confirm delete.
        DeleteAllPhotos();
    }

    // =====================================
    // DELETE PROMPT
    // =====================================

    private void SetDeletePrompt(bool visible)
    {
        deletePromptOpen = visible;

        if (deleteAllPrompt != null)
            deleteAllPrompt.SetActive(visible);
    }

    private void DeleteAllPhotos()
    {
        photosDeleted = true;

        SetDeletePrompt(false);

        // Show the empty camera sprite.
        if (cameraRenderer != null)
        {
            cameraRenderer.sprite = emptyCameraSprite;
        }

        if (debugClicks)
        {
            Debug.Log(
                "DigiCam: All photos deleted.",
                this
            );
        }
    }

    // =====================================
    // PHOTO DISPLAY
    // =====================================

    private void ShowCurrentPhoto()
    {
        if (cameraRenderer == null)
        {
            Debug.LogWarning(
                "DigiCam: Camera Renderer is missing.",
                this
            );
            return;
        }

        if (photosDeleted)
        {
            cameraRenderer.sprite = emptyCameraSprite;
            return;
        }

        if (photos == null || photos.Length == 0)
        {
            cameraRenderer.sprite = emptyCameraSprite;
            return;
        }

        currentPhotoIndex = Mathf.Clamp(
            currentPhotoIndex,
            0,
            photos.Length - 1
        );

        cameraRenderer.sprite = photos[currentPhotoIndex];
    }

    // =====================================
    // MOUSE WORLD POSITION
    // =====================================

    private Vector2 GetMouseWorld(
        Vector2 screenPosition,
        Camera cam)
    {
        float objectZ = cameraRenderer != null
            ? cameraRenderer.transform.position.z
            : transform.position.z;

        float distance = Mathf.Abs(
            objectZ - cam.transform.position.z
        );

        Vector3 screenPoint = new Vector3(
            screenPosition.x,
            screenPosition.y,
            distance
        );

        return cam.ScreenToWorldPoint(screenPoint);
    }
}
