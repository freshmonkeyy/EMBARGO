using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Camera))]
public class EmbargoClickPan : MonoBehaviour
{
    [Header("Camera Targets")]
    public float redCargoX = -15f;
    public float blueBoothX = 15f;

    [Header("Pan")]
    public float panDuration = 0.65f;
    public bool snapToPixelGrid = true;
    public int pixelsPerUnit = 16;

    [Header("Reference Resolution (4:3)")]
    public int referenceWidth = 480;
    public int referenceHeight = 360;

    [Header("Bar Size (native pixels)")]
    public float barWidth = 12f;
    public float barHeight = 120f;

    [Header("Bar Offset (native pixels)")]
    public float xInset = 16f;   // jarak dari tepi kiri/kanan game area
    public float yInset = 10f;   // jarak dari atas game area

    [Header("Bar Color")]
    public Color barColor = new Color(1f, 0.78f, 0.85f, 0.8f);

    private Camera cam;
    private bool showingBlue = true; // start di BLUE
    private bool isMoving = false;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
    }

    void Start()
    {
        transform.position = new Vector3(blueBoothX, 0f, -10f);
    }

    void Update()
    {
        if (isMoving) return;

        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mouse = Input.mousePosition;
            Rect clickRect = GetCurrentBarRectBottomLeft();

            if (clickRect.Contains(mouse))
            {
                if (showingBlue)
                    StartCoroutine(PanTo(redCargoX, false));
                else
                    StartCoroutine(PanTo(blueBoothX, true));
            }
        }
    }

    IEnumerator PanTo(float targetX, bool targetBlue)
    {
        isMoving = true;

        Vector3 startPos = transform.position;
        Vector3 targetPos = new Vector3(targetX, startPos.y, startPos.z);

        float elapsed = 0f;

        while (elapsed < panDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / panDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            Vector3 pos = Vector3.Lerp(startPos, targetPos, t);

            if (snapToPixelGrid)
                pos = SnapPosition(pos);

            transform.position = pos;
            yield return null;
        }

        transform.position = snapToPixelGrid ? SnapPosition(targetPos) : targetPos;
        showingBlue = targetBlue;
        isMoving = false;
    }

    Vector3 SnapPosition(Vector3 pos)
    {
        float unitsPerPixel = 1f / pixelsPerUnit;
        pos.x = Mathf.Round(pos.x / unitsPerPixel) * unitsPerPixel;
        pos.y = Mathf.Round(pos.y / unitsPerPixel) * unitsPerPixel;
        return pos;
    }

    Rect GetGameplayRectBottomLeft()
    {
        // 4:3 area yang memenuhi tinggi layar, jadi margin hitam cuma kiri-kanan
        float gameHeight = Screen.height;
        float gameWidth = gameHeight * ((float)referenceWidth / referenceHeight);

        float x = (Screen.width - gameWidth) * 0.5f;
        float y = 0f;

        return new Rect(x, y, gameWidth, gameHeight);
    }

    Rect GetCurrentBarRectBottomLeft()
    {
        Rect gameRect = GetGameplayRectBottomLeft();

        float scale = gameRect.height / referenceHeight;

        float bw = barWidth * scale;
        float bh = barHeight * scale;
        float insetX = xInset * scale;
        float insetY = yInset * scale;

        float x;
        float y = gameRect.yMax - insetY - bh;

        if (showingBlue)
        {
            // BLUE = bar kiri atas, agak masuk dari tepi kiri
            x = gameRect.xMin + insetX;
        }
        else
        {
            // RED = bar kanan atas, agak masuk dari tepi kanan
            x = gameRect.xMax - insetX - bw;
        }

        return new Rect(x, y, bw, bh);
    }

    void OnGUI()
    {
        if (isMoving) return;

        Rect barRectBL = GetCurrentBarRectBottomLeft();

        // convert BL coords ke GUI coords (top-left origin)
        Rect guiRect = new Rect(
            barRectBL.x,
            Screen.height - barRectBL.y - barRectBL.height,
            barRectBL.width,
            barRectBL.height
        );

        Color old = GUI.color;
        GUI.color = barColor;
        GUI.DrawTexture(guiRect, Texture2D.whiteTexture);
        GUI.color = old;
    }
}