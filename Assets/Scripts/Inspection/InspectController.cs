
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InspectController : MonoBehaviour
{
    public static InspectController Instance { get; private set; }

    [Header("ui")]
    public Canvas inspectionCanvas;
    public RectTransform dimOverlay;
    public Image inspectButtonImage;
    public GameObject resultPanel;
    public TMP_Text resultText;

    [Header("inspection settings")]
    [Range(0f, 0.9f)] public float dimOpacity = 0.6f;
    public float fadeDuration = 0.25f;
    public float highlightPadding = 3f;
    public int pixelsPerUnit = 16;
    public ViewSwitcher viewSwitcher;

    [Header("connection animation")]
    public float connectionDuration = 0.45f;
    public float meetFlashDuration = 0.09f;

    public bool IsActive { get; private set; }
    public bool CanQuestion { get; private set; }
    public bool CanDetain { get; private set; }

    private Camera worldCamera;
    private Camera uiCamera;

    private Color normalButtonColor;
    private float currentDim;

    private InspectionField firstField;
    private InspectionField secondField;

    private RectTransform dimLayer;
    private RectTransform connectionLayer;

    private readonly List<Image> dimImages = new List<Image>();

    // six pieces allow both sides to grow toward the center
    private readonly Image[] outerLines = new Image[6];
    private readonly Image[] innerLines = new Image[6];

    private Image meetFlash;

    private Coroutine connectionRoutine;
    private Coroutine blinkRoutine;

    private bool showConnection;
    private float connectionProgress;
    private Color connectionColor;

    private readonly Color yellow = new Color32(235, 199, 95, 255);
    private readonly Color green = new Color32(161, 194, 138, 255);
    private readonly Color red = new Color32(216, 116, 103, 255);
    private readonly Color gray = new Color32(184, 184, 184, 255);
    private readonly Color dark = new Color32(40, 35, 29, 255);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("only one inspect controller can be active");
            enabled = false;
            return;
        }

        Instance = this;
        worldCamera = Camera.main;

        if (inspectionCanvas == null ||
            dimOverlay == null ||
            inspectButtonImage == null ||
            resultPanel == null ||
            resultText == null ||
            worldCamera == null)
        {
            Debug.LogError("inspect controller has missing references", this);
            enabled = false;
            return;
        }

        uiCamera = inspectionCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : inspectionCanvas.worldCamera;

        normalButtonColor = inspectButtonImage.color;
        connectionColor = yellow;

        // keep the dim overlay behind the button and result
        dimOverlay.SetAsFirstSibling();

        dimOverlay.anchorMin = Vector2.zero;
        dimOverlay.anchorMax = Vector2.one;
        dimOverlay.offsetMin = Vector2.zero;
        dimOverlay.offsetMax = Vector2.zero;
        dimOverlay.localScale = Vector3.one;

        Image overlayImage = dimOverlay.GetComponent<Image>();

        if (overlayImage != null)
        {
            overlayImage.color = Color.clear;
            overlayImage.raycastTarget = false;
        }

        // create the dim and connection layers
        dimLayer = CreateLayer("dim pieces", dimOverlay);
        connectionLayer = CreateLayer("connection lines", dimOverlay);

        for (int i = 0; i < 6; i++)
        {
            outerLines[i] = CreateImage(
                "outline " + i,
                connectionLayer
            );

            innerLines[i] = CreateImage(
                "line " + i,
                connectionLayer
            );
        }

        meetFlash = CreateImage("meet flash", connectionLayer);
        meetFlash.gameObject.SetActive(false);

        HideLines();
        resultPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void ToggleMode()
    {
        if (viewSwitcher != null && viewSwitcher.IsMoving)
            return;

        IsActive = !IsActive;

        ClearSelection();

        inspectButtonImage.color = IsActive
            ? yellow
            : normalButtonColor;
    }

    public void SelectField(InspectionField field)
    {
        if (!IsActive || field == null)
            return;

        if (viewSwitcher != null && viewSwitcher.IsMoving)
            return;

        if (field.role == FieldRole.Evidence && !field.evidenceFound)
            return;

        // start a new comparison after the previous one
        if (secondField != null)
            ClearSelection();

        // highlight the first field without showing a line
        if (firstField == null)
        {
            firstField = field;
            firstField.SetHighlight(true);
            return;
        }

        if (firstField == field)
            return;

        // highlight the second field before connecting them
        secondField = field;
        secondField.SetHighlight(true);

        connectionColor = yellow;
        connectionProgress = 0f;
        showConnection = true;

        connectionRoutine = StartCoroutine(AnimateConnection());
    }

    private IEnumerator AnimateConnection()
    {
        EvaluateFields(
            out string message,
            out Color resultColor,
            out bool canQuestion,
            out bool canDetain
        );

        // grow both lines until they meet in the middle
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, connectionDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            connectionProgress = Mathf.SmoothStep(0f, 1f, t);

            yield return null;
        }

        connectionProgress = 1f;

        // flash at the point where the lines meet
        Vector2[] path = GetConnectionPath();

        float totalLength = GetPathLength(path);

        Vector2 meetPosition = PointAlongPath(
            path,
            totalLength * 0.5f
        );

        RectTransform flashRect = meetFlash.rectTransform;

        flashRect.anchoredPosition = meetPosition;
        meetFlash.gameObject.SetActive(true);

        elapsed = 0f;
        duration = Mathf.Max(0.01f, meetFlashDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            flashRect.sizeDelta = Vector2.one *
                Mathf.Lerp(8f, 22f, t);

            meetFlash.color = new Color(
                1f,
                0.94f,
                0.65f,
                1f - t
            );

            yield return null;
        }

        meetFlash.gameObject.SetActive(false);

        // only show the result after the connection is complete
        connectionColor = resultColor;

        CanQuestion |= canQuestion;
        CanDetain |= canDetain;

        resultText.text = message;
        resultText.color = resultColor;
        resultText.enabled = true;

        resultPanel.SetActive(true);

        blinkRoutine = StartCoroutine(BlinkResult());

        connectionRoutine = null;
    }

    private void EvaluateFields(
        out string message,
        out Color color,
        out bool canQuestion,
        out bool canDetain
    )
    {
        canQuestion = false;
        canDetain = false;

        string keyA = Clean(firstField.dataKey);
        string keyB = Clean(secondField.dataKey);

        if (keyA == "" ||
            keyB == "" ||
            keyA != keyB ||
            (firstField.role == FieldRole.Rule &&
             secondField.role == FieldRole.Rule))
        {
            message = "NO CORRELATION";
            color = gray;
            return;
        }

        if (Clean(firstField.dataValue) ==
            Clean(secondField.dataValue))
        {
            message = "MATCHING DATA";
            color = green;
            return;
        }

        message = "DISCREPANCY DETECTED";
        color = red;
        canQuestion = true;

        // detention requires confirmed evidence and a matching rule
        InspectionField rule = firstField.role == FieldRole.Rule
            ? firstField
            : secondField;

        InspectionField evidence = firstField.role == FieldRole.Evidence
            ? firstField
            : secondField;

        if (rule.role == FieldRole.Rule &&
            evidence.role == FieldRole.Evidence &&
            evidence.evidenceFound &&
            rule.ruleAction == RuleAction.Detain)
        {
            canDetain = true;
        }
    }

    private string Clean(string value)
    {
        return (value ?? "").Trim().ToUpperInvariant();
    }

    private IEnumerator BlinkResult()
    {
        // blink three times after the lines connect
        for (int i = 0; i < 3; i++)
        {
            resultText.enabled = false;
            yield return new WaitForSecondsRealtime(0.1f);

            resultText.enabled = true;
            yield return new WaitForSecondsRealtime(0.16f);
        }

        resultText.enabled = true;
        blinkRoutine = null;
    }

    void Update()
    {
        float target = IsActive ? dimOpacity : 0f;

        float speed = Mathf.Max(0.01f, dimOpacity) /
                      Mathf.Max(0.01f, fadeDuration);

        currentDim = Mathf.MoveTowards(
            currentDim,
            target,
            speed * Time.unscaledDeltaTime
        );
    }

    void LateUpdate()
    {
        UpdateDim();

        if (showConnection &&
            firstField != null &&
            secondField != null)
        {
            DrawGrowingConnection();
        }
        else
        {
            HideLines();
        }
    }

    private void UpdateDim()
    {
        if (currentDim <= 0.001f)
        {
            foreach (Image image in dimImages)
                image.gameObject.SetActive(false);

            return;
        }

        // leave the selected fields bright
        List<Rect> regions = new List<Rect> { dimOverlay.rect };

        if (IsActive && firstField != null)
            regions = CutHole(regions, FieldRect(firstField));

        if (IsActive && secondField != null)
            regions = CutHole(regions, FieldRect(secondField));

        for (int i = 0; i < regions.Count; i++)
        {
            Image piece = GetDimPiece(i);

            piece.gameObject.SetActive(true);
            piece.color = new Color(0f, 0f, 0f, currentDim);

            SetRectangle(piece.rectTransform, regions[i]);
        }

        for (int i = regions.Count; i < dimImages.Count; i++)
            dimImages[i].gameObject.SetActive(false);
    }

    private Rect FieldRect(InspectionField field)
    {
        Bounds bounds = field.GetComponent<Collider2D>().bounds;

        Vector2 min = WorldToOverlay(bounds.min);
        Vector2 max = WorldToOverlay(bounds.max);

        return Rect.MinMaxRect(
            Mathf.Min(min.x, max.x) - highlightPadding,
            Mathf.Min(min.y, max.y) - highlightPadding,
            Mathf.Max(min.x, max.x) + highlightPadding,
            Mathf.Max(min.y, max.y) + highlightPadding
        );
    }

    private Vector2 WorldToOverlay(Vector3 worldPosition)
    {
        Vector2 screen = worldCamera.WorldToScreenPoint(worldPosition);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            dimOverlay,
            screen,
            uiCamera,
            out Vector2 localPosition
        );

        return localPosition;
    }

    private List<Rect> CutHole(List<Rect> regions, Rect hole)
    {
        List<Rect> remaining = new List<Rect>();

        foreach (Rect region in regions)
        {
            float x0 = Mathf.Max(region.xMin, hole.xMin);
            float x1 = Mathf.Min(region.xMax, hole.xMax);
            float y0 = Mathf.Max(region.yMin, hole.yMin);
            float y1 = Mathf.Min(region.yMax, hole.yMax);

            if (x1 <= x0 || y1 <= y0)
            {
                remaining.Add(region);
                continue;
            }

            AddRect(remaining, region.xMin, region.yMin, x0, region.yMax);
            AddRect(remaining, x1, region.yMin, region.xMax, region.yMax);
            AddRect(remaining, x0, region.yMin, x1, y0);
            AddRect(remaining, x0, y1, x1, region.yMax);
        }

        return remaining;
    }

    private void AddRect(
        List<Rect> regions,
        float left,
        float bottom,
        float right,
        float top
    )
    {
        if (right > left && top > bottom)
            regions.Add(Rect.MinMaxRect(left, bottom, right, top));
    }

    private Image GetDimPiece(int index)
    {
        while (dimImages.Count <= index)
        {
            dimImages.Add(
                CreateImage("dim " + dimImages.Count, dimLayer)
            );
        }

        return dimImages[index];
    }

    private RectTransform CreateLayer(
        string objectName,
        RectTransform parent
    )
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        RectTransform rect = obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return rect;
    }

    private Image CreateImage(
        string objectName,
        RectTransform parent
    )
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        RectTransform rect = obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = obj.GetComponent<Image>();
        image.raycastTarget = false;

        return image;
    }

    private void SetRectangle(RectTransform rect, Rect area)
    {
        rect.anchoredPosition = area.center;
        rect.sizeDelta = area.size;
        rect.localRotation = Quaternion.identity;
    }

    private Vector2[] GetConnectionPath()
    {
        Vector2 a = WorldToOverlay(firstField.Center);
        Vector2 b = WorldToOverlay(secondField.Center);

        float middleX = Mathf.Round((a.x + b.x) * 0.5f);

        return new Vector2[]
        {
            a,
            new Vector2(middleX, a.y),
            new Vector2(middleX, b.y),
            b
        };
    }

    private float GetPathLength(Vector2[] path)
    {
        float length = 0f;

        for (int i = 0; i < 3; i++)
            length += Vector2.Distance(path[i], path[i + 1]);

        return length;
    }

    private Vector2 PointAlongPath(Vector2[] path, float distance)
    {
        float traveled = 0f;

        for (int i = 0; i < 3; i++)
        {
            float segmentLength = Vector2.Distance(
                path[i],
                path[i + 1]
            );

            if (distance <= traveled + segmentLength &&
                segmentLength > 0.001f)
            {
                float t = (distance - traveled) / segmentLength;

                return Vector2.Lerp(
                    path[i],
                    path[i + 1],
                    Mathf.Clamp01(t)
                );
            }

            traveled += segmentLength;
        }

        return path[3];
    }

    private void DrawGrowingConnection()
    {
        Vector2[] path = GetConnectionPath();

        float totalLength = GetPathLength(path);

        float reach = totalLength * 0.5f * connectionProgress;

        float traveled = 0f;

        for (int i = 0; i < 3; i++)
        {
            float segmentLength = Vector2.Distance(
                path[i],
                path[i + 1]
            );

            float segmentStart = traveled;
            float segmentEnd = traveled + segmentLength;

            // grow the first line from the first field
            DrawPartialSegment(
                i,
                path[i],
                path[i + 1],
                segmentStart,
                segmentLength,
                segmentStart,
                Mathf.Min(segmentEnd, reach)
            );

            // grow the second line from the second field
            DrawPartialSegment(
                i + 3,
                path[i],
                path[i + 1],
                segmentStart,
                segmentLength,
                Mathf.Max(segmentStart, totalLength - reach),
                segmentEnd
            );

            traveled = segmentEnd;
        }
    }

    private void DrawPartialSegment(
        int index,
        Vector2 start,
        Vector2 end,
        float segmentStart,
        float segmentLength,
        float fromDistance,
        float toDistance
    )
    {
        if (segmentLength <= 0.001f ||
            toDistance <= fromDistance + 0.001f)
        {
            outerLines[index].gameObject.SetActive(false);
            innerLines[index].gameObject.SetActive(false);
            return;
        }

        float fromT = (fromDistance - segmentStart) / segmentLength;
        float toT = (toDistance - segmentStart) / segmentLength;

        Vector2 from = Vector2.Lerp(start, end, fromT);
        Vector2 to = Vector2.Lerp(start, end, toT);

        DrawSegment(outerLines[index], from, to, 4f, dark);
        DrawSegment(innerLines[index], from, to, 2f, connectionColor);
    }

    private void DrawSegment(
        Image image,
        Vector2 from,
        Vector2 to,
        float thickness,
        Color color
    )
    {
        Vector2 delta = to - from;
        float length = delta.magnitude;

        if (length <= 0.001f)
        {
            image.gameObject.SetActive(false);
            return;
        }

        image.gameObject.SetActive(true);

        RectTransform rect = image.rectTransform;

        rect.anchoredPosition = (from + to) * 0.5f;
        rect.sizeDelta = new Vector2(length, thickness);

        rect.localRotation = Quaternion.Euler(
            0f,
            0f,
            Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg
        );

        image.color = color;
    }

    private void HideLines()
    {
        for (int i = 0; i < 6; i++)
        {
            outerLines[i].gameObject.SetActive(false);
            innerLines[i].gameObject.SetActive(false);
        }
    }

    private void ClearSelection()
    {
        if (connectionRoutine != null)
        {
            StopCoroutine(connectionRoutine);
            connectionRoutine = null;
        }

        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }

        if (firstField != null)
            firstField.SetHighlight(false);

        if (secondField != null)
            secondField.SetHighlight(false);

        firstField = null;
        secondField = null;

        showConnection = false;
        connectionProgress = 0f;

        meetFlash.gameObject.SetActive(false);

        HideLines();

        resultText.enabled = true;
        resultPanel.SetActive(false);
    }

    public void ResetEncounter()
    {
        ClearSelection();

        IsActive = false;
        CanQuestion = false;
        CanDetain = false;

        inspectButtonImage.color = normalButtonColor;
    }
}
