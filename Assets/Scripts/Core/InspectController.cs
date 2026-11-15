
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InspectController : MonoBehaviour
{
    public static InspectController Instance { get; private set; }

    [Header("UI")]
    public Canvas inspectionCanvas;
    public RectTransform dimOverlay;
    public Image inspectButtonImage;
    public GameObject resultPanel;
    public TMP_Text resultText;

    [Header("Inspection Settings")]
    [Range(0f, 0.9f)] public float dimOpacity = 0.6f;
    public float fadeDuration = 0.25f;
    public float highlightPadding = 3f;
    public int pixelsPerUnit = 16;
    public ViewSwitcher viewSwitcher;

    [Header("Area Limit")]
    public float inspectionBoundaryY = 0f;

    [Header("Animation")]
    public float connectionDuration = 0.45f;
    public float meetFlashDuration = 0.09f;
    public float branchDuration = 0.18f;

    [Header("Lines")]
    [Range(1, 4)] public int dotSize = 1;
    [Range(1, 8)] public int dotGap = 2;
    public Color dotColor = new Color32(212, 207, 191, 255);

    [Header("Result")]
    public float labelGap = 26f;
    public float labelHeightOffset = 15f;

    public bool IsActive { get; private set; }
    public bool CanQuestion { get; private set; }
    public bool CanDetain { get; private set; }

    public void CancelSelectionForPageChange()
    {
        ClearSelection();
    }

    private Camera worldCamera;
    private Camera uiCamera;

    private RectTransform panelRect;
    private RectTransform dimLayer;
    private RectTransform connectionLayer;

    private InspectionField firstField;
    private InspectionField secondField;

    private Color normalButtonColor;
    private float currentDim;
    private float connectionProgress;
    private float branchProgress;

    private bool showConnection;
    private bool showBranch;

    private Coroutine sequenceRoutine;
    private Coroutine blinkRoutine;

    private readonly List<Image> dimImages = new List<Image>();

    private readonly Image[] mainDots = new Image[6];
    private readonly Image[] branchDots = new Image[2];

    private Image meetFlash;
    private Sprite dotSprite;
    private Texture2D dotTexture;

    private readonly Color yellow = Color.white;

    private readonly Color green =
        new Color32(161, 194, 138, 255);

    private readonly Color red =
        new Color32(216, 116, 103, 255);

    private readonly Color gray =
        new Color32(184, 184, 184, 255);


    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError(
                "only one inspect controller can be active",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;
        worldCamera = Camera.main;

        panelRect = resultPanel != null
            ? resultPanel.GetComponent<RectTransform>()
            : null;

        if (inspectionCanvas == null ||
            dimOverlay == null ||
            inspectButtonImage == null ||
            panelRect == null ||
            resultText == null ||
            worldCamera == null)
        {
            Debug.LogError(
                "inspect controller is missing inspector references",
                this
            );

            enabled = false;
            return;
        }

        uiCamera =
            inspectionCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : inspectionCanvas.worldCamera;

        normalButtonColor = Color.white;
        inspectButtonImage.color = Color.white;

        // Keep the overlay behind the result and button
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

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);

        // Create dim and connection layers
        dimLayer = CreateLayer(
            "dim pieces",
            dimOverlay
        );

        connectionLayer = CreateLayer(
            "inspection connections",
            dimOverlay
        );

        CreateDotSprite();

        for (int i = 0; i < mainDots.Length; i++)
        {
            mainDots[i] = CreateDot("main dot " + i);
        }

        for (int i = 0; i < branchDots.Length; i++)
        {
            branchDots[i] = CreateDot("label branch " + i);
        }

        meetFlash = CreateImage(
            "meet flash",
            connectionLayer
        );

        meetFlash.gameObject.SetActive(false);

        HideLines();
        resultPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (dotSprite != null)
            Destroy(dotSprite);

        if (dotTexture != null)
            Destroy(dotTexture);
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

        // Block upper-view inspection unless explicitly allowed
        if (field.Center.y >= inspectionBoundaryY &&
            !field.allowTopViewInspection)
        {
            return;
        }

        // Prevent inspection during view transitions
        if (viewSwitcher != null && viewSwitcher.IsMoving)
            return;

        if (sequenceRoutine != null)
            return;

        // Unrevealed evidence cannot be inspected
        if (field.role == FieldRole.Evidence &&
            !field.evidenceFound)
            return;

        // Every field must belong to a document
        if (field.documentRoot == null)
        {
            Debug.LogWarning(
                "document root is missing on " +
                field.gameObject.name
            );
            return;
        }

        // Clear previous completed comparison
        if (secondField != null)
            ClearSelection();

        // Select first field
        if (firstField == null)
        {
            firstField = field;
            firstField.SetHighlight(true);
            return;
        }

        // Prevent selecting the exact same field
        if (firstField == field)
            return;

        // Prevent comparing fields from the same document
        if (firstField.documentRoot == field.documentRoot)
        {
            Debug.Log(
                "cannot compare fields from the same document"
            );
            return;
        }

        secondField = field;
        secondField.SetHighlight(true);

        connectionProgress = 0f;
        branchProgress = 0f;

        showConnection = true;
        showBranch = false;

        sequenceRoutine = StartCoroutine(PlayComparison());
    }

    private IEnumerator PlayComparison()
    {
        EvaluateFields(
            out string message,
            out bool canQuestion,
            out bool canDetain
        );

        // Grow both lines until they meet
        float elapsed = 0f;

        float duration = Mathf.Max(
            0.01f,
            connectionDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            connectionProgress = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        connectionProgress = 1f;

        Vector2[] path = GetMainPath();

        float totalLength = GetPathLength(path);

        Vector2 meet = PointAlongPath(
            path,
            totalLength * 0.5f
        );

        // Flash at connection point
        RectTransform flashRect = meetFlash.rectTransform;

        flashRect.anchoredPosition = meet;
        meetFlash.gameObject.SetActive(true);

        elapsed = 0f;

        duration = Mathf.Max(
            0.01f,
            meetFlashDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            flashRect.sizeDelta = Vector2.one *
                Mathf.Lerp(4f, 12f, t);

            meetFlash.color = new Color(
                1f,
                0.96f,
                0.75f,
                1f - t
            );

            yield return null;
        }

        meetFlash.gameObject.SetActive(false);

        // Extend branch toward result label
        showBranch = true;

        elapsed = 0f;

        duration = Mathf.Max(
            0.01f,
            branchDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            branchProgress = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        branchProgress = 1f;

        CanQuestion |= canQuestion;
        CanDetain |= canDetain;

        // Unlock questioning only when a discrepancy is found.
        if (canQuestion)
        {
            EncounterInteraction target =
                FindQuestionTarget(firstField, secondField);

            if (target != null)
            {
                target.UnlockDiscrepancyDialogue();
            }
            else
            {
                Debug.LogWarning(
                    "Discrepancy detected, but no character " +
                    "was assigned as the question target."
                );
            }
        }

        resultText.text = message;
        resultText.color = Color.white;
        resultText.enabled = true;

        resultPanel.SetActive(true);

        blinkRoutine = StartCoroutine(BlinkResult());

        sequenceRoutine = null;
    }

    private void EvaluateFields(
        out string message,
        out bool canQuestion,
        out bool canDetain
    )
    {
        canQuestion = false;
        canDetain = false;

        // MULTIPLE DATA KEY SUPPORT
        // At least one checked key must be shared
        if (!firstField.HasSharedDataKey(secondField) ||
            (firstField.role == FieldRole.Rule &&
             secondField.role == FieldRole.Rule))
        {
            message = "NO\nCORRELATION";
            return;
        }

        // Both values valid
        if (!firstField.HasInvalidSharedDataKey(secondField))
        {
            message = "MATCHING\nDATA";
            return;
        }

        // One or both invalid
        message = "DISCREPANCY\nDETECTED";
        canQuestion = true;

        // Detain requires evidence and matching rule
        InspectionField rule =
            firstField.role == FieldRole.Rule
            ? firstField
            : secondField;

        InspectionField evidence =
            firstField.role == FieldRole.Evidence
            ? firstField
            : secondField;

        canDetain =
            rule.role == FieldRole.Rule &&
            evidence.role == FieldRole.Evidence &&
            evidence.evidenceFound &&
            rule.ruleAction == RuleAction.Detain;
    }

    private string Clean(string value)
    {
        return (value ?? "").Trim().ToUpperInvariant();
    }

    private IEnumerator BlinkResult()
    {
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

        float speed =
            Mathf.Max(0.01f, dimOpacity) /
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
            DrawMainConnection();
        }
        else
        {
            HideMainLines();
        }

        if (showBranch &&
            firstField != null &&
            secondField != null)
        {
            DrawLabelBranch();
        }
        else
        {
            HideBranchLines();
        }
    }

    private void UpdateDim()
    {
        if (currentDim <= 0.001f)
        {
            foreach (Image image in dimImages)
            {
                image.gameObject.SetActive(false);
            }

            return;
        }

        List<Rect> regions = new List<Rect>
        {
            dimOverlay.rect
        };

        if (IsActive && firstField != null)
        {
            regions = CutHole(
                regions,
                FieldRect(firstField)
            );
        }

        if (IsActive && secondField != null)
        {
            regions = CutHole(
                regions,
                FieldRect(secondField)
            );
        }

        for (int i = 0; i < regions.Count; i++)
        {
            Image piece = GetDimPiece(i);

            piece.gameObject.SetActive(true);

            piece.color = new Color(
                0f,
                0f,
                0f,
                currentDim
            );

            SetRectangle(
                piece.rectTransform,
                regions[i]
            );
        }

        for (int i = regions.Count; i < dimImages.Count; i++)
        {
            dimImages[i].gameObject.SetActive(false);
        }
    }

    private Rect FieldRect(InspectionField field)
    {
        Bounds bounds =
            field.GetComponent<Collider2D>().bounds;

        Vector2 min = WorldToOverlay(bounds.min);
        Vector2 max = WorldToOverlay(bounds.max);

        return Rect.MinMaxRect(
            Mathf.Min(min.x, max.x) - highlightPadding,
            Mathf.Min(min.y, max.y) - highlightPadding,
            Mathf.Max(min.x, max.x) + highlightPadding,
            Mathf.Max(min.y, max.y) + highlightPadding
        );
    }

    private Vector2 WorldToOverlay(Vector3 position)
    {
        Vector2 screen =
            worldCamera.WorldToScreenPoint(position);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            dimOverlay,
            screen,
            uiCamera,
            out Vector2 local
        );

        return local;
    }

    private List<Rect> CutHole(
        List<Rect> regions,
        Rect hole
    )
    {
        List<Rect> remaining = new List<Rect>();

        foreach (Rect region in regions)
        {
            float x0 = Mathf.Max(
                region.xMin,
                hole.xMin
            );

            float x1 = Mathf.Min(
                region.xMax,
                hole.xMax
            );

            float y0 = Mathf.Max(
                region.yMin,
                hole.yMin
            );

            float y1 = Mathf.Min(
                region.yMax,
                hole.yMax
            );

            if (x1 <= x0 || y1 <= y0)
            {
                remaining.Add(region);
                continue;
            }

            AddRect(
                remaining,
                region.xMin,
                region.yMin,
                x0,
                region.yMax
            );

            AddRect(
                remaining,
                x1,
                region.yMin,
                region.xMax,
                region.yMax
            );

            AddRect(
                remaining,
                x0,
                region.yMin,
                x1,
                y0
            );

            AddRect(
                remaining,
                x0,
                y1,
                x1,
                region.yMax
            );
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
        {
            regions.Add(
                Rect.MinMaxRect(left, bottom, right, top)
            );
        }
    }

    private Image GetDimPiece(int index)
    {
        while (dimImages.Count <= index)
        {
            dimImages.Add(
                CreateImage(
                    "dim " + dimImages.Count,
                    dimLayer
                )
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

        RectTransform rect =
            obj.GetComponent<RectTransform>();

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

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = obj.GetComponent<Image>();

        image.raycastTarget = false;

        return image;
    }

    private void SetRectangle(
        RectTransform rect,
        Rect area
    )
    {
        rect.anchoredPosition = area.center;
        rect.sizeDelta = area.size;
        rect.localRotation = Quaternion.identity;
    }

    private void CreateDotSprite()
    {
        int width = Mathf.Max(1, dotSize);
        int gap = Mathf.Max(1, dotGap);

        int textureWidth = width + gap;

        dotTexture = new Texture2D(
            textureWidth,
            width,
            TextureFormat.RGBA32,
            false
        );

        dotTexture.filterMode = FilterMode.Point;
        dotTexture.wrapMode = TextureWrapMode.Repeat;

        for (int y = 0; y < width; y++)
        {
            for (int x = 0; x < textureWidth; x++)
            {
                dotTexture.SetPixel(
                    x,
                    y,
                    x < width
                        ? Color.white
                        : Color.clear
                );
            }
        }

        dotTexture.Apply();

        dotSprite = Sprite.Create(
            dotTexture,
            new Rect(
                0f,
                0f,
                textureWidth,
                width
            ),
            new Vector2(0.5f, 0.5f),
            Mathf.Max(
                1f,
                inspectionCanvas.referencePixelsPerUnit
            ),
            0,
            SpriteMeshType.FullRect
        );
    }

    private Image CreateDot(string objectName)
    {
        Image image = CreateImage(
            objectName,
            connectionLayer
        );

        image.sprite = dotSprite;
        image.type = Image.Type.Tiled;
        image.color = dotColor;

        return image;
    }

    private Vector2[] GetMainPath()
    {
        Vector2 a = WorldToOverlay(firstField.Center);
        Vector2 b = WorldToOverlay(secondField.Center);

        float middleX = Mathf.Round(
            (a.x + b.x) * 0.5f
        );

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

        for (int i = 0; i < path.Length - 1; i++)
        {
            length += Vector2.Distance(
                path[i],
                path[i + 1]
            );
        }

        return length;
    }

    private Vector2 PointAlongPath(
        Vector2[] path,
        float distance
    )
    {
        float traveled = 0f;

        for (int i = 0; i < path.Length - 1; i++)
        {
            float length = Vector2.Distance(
                path[i],
                path[i + 1]
            );

            if (distance <= traveled + length &&
                length > 0.001f)
            {
                float t = Mathf.Clamp01(
                    (distance - traveled) / length
                );

                return Vector2.Lerp(
                    path[i],
                    path[i + 1],
                    t
                );
            }

            traveled += length;
        }

        return path[path.Length - 1];
    }

    private void DrawMainConnection()
    {
        Vector2[] path = GetMainPath();

        float total = GetPathLength(path);

        float reach =
            total * 0.5f * connectionProgress;

        float traveled = 0f;

        for (int i = 0; i < 3; i++)
        {
            float len = Vector2.Distance(
                path[i],
                path[i + 1]
            );

            float from = traveled;
            float to = traveled + len;

            // Grow connection from first field
            DrawPartial(
                mainDots[i],
                path[i],
                path[i + 1],
                from,
                len,
                from,
                Mathf.Min(to, reach)
            );

            // Grow connection from second field
            DrawPartial(
                mainDots[i + 3],
                path[i],
                path[i + 1],
                from,
                len,
                Mathf.Max(from, total - reach),
                to
            );

            traveled = to;
        }
    }

    private void DrawLabelBranch()
    {
        Vector2[] mainPath = GetMainPath();

        Vector2 junction = PointAlongPath(
            mainPath,
            GetPathLength(mainPath) * 0.5f
        );

        PositionResultLabel(
            junction,
            out Vector2 labelCenter,
            out float labelWidth,
            out bool onRight
        );

        float edgeX = labelCenter.x +
            (onRight
                ? -labelWidth * 0.5f - 1f
                : labelWidth * 0.5f + 1f);

        Vector2 corner = new Vector2(
            junction.x,
            labelCenter.y
        );

        Vector2 edge = new Vector2(
            edgeX,
            labelCenter.y
        );

        float firstLength = Vector2.Distance(
            junction,
            corner
        );

        float secondLength = Vector2.Distance(
            corner,
            edge
        );

        float reach =
            (firstLength + secondLength) * branchProgress;

        DrawPartial(
            branchDots[0],
            junction,
            corner,
            0f,
            firstLength,
            0f,
            Mathf.Min(firstLength, reach)
        );

        DrawPartial(
            branchDots[1],
            corner,
            edge,
            firstLength,
            secondLength,
            firstLength,
            Mathf.Min(
                firstLength + secondLength,
                reach
            )
        );
    }

    private void PositionResultLabel(
        Vector2 junction,
        out Vector2 center,
        out float labelWidth,
        out bool onRight
    )
    {
        Rect area = dimOverlay.rect;

        labelWidth = Mathf.Max(
            1f,
            panelRect.rect.width
        );

        float labelHeight = Mathf.Max(
            1f,
            panelRect.rect.height
        );

        float margin = 8f;

        float rightRoom =
            area.xMax - junction.x;

        float leftRoom =
            junction.x - area.xMin;

        onRight =
            rightRoom >= labelWidth + labelGap + margin ||
            rightRoom >= leftRoom;

        float x = junction.x +
            (onRight ? 1f : -1f) *
            (labelGap + labelWidth * 0.5f);

        x = Mathf.Clamp(
            x,
            area.xMin + labelWidth * 0.5f + margin,
            area.xMax - labelWidth * 0.5f - margin
        );

        float y = Mathf.Clamp(
            junction.y + labelHeightOffset,
            area.yMin + labelHeight * 0.5f + margin,
            area.yMax - labelHeight * 0.5f - margin
        );

        center = new Vector2(
            Mathf.Round(x),
            Mathf.Round(y)
        );

        // Convert to result panel parent coordinates
        RectTransform parent =
            panelRect.parent as RectTransform;

        Vector3 world =
            dimOverlay.TransformPoint(center);

        Vector2 screen =
            RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                world
            );

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            screen,
            uiCamera,
            out Vector2 local
        );

        panelRect.anchoredPosition = local;
    }

    private void DrawPartial(
        Image image,
        Vector2 start,
        Vector2 end,
        float segmentStart,
        float length,
        float fromDistance,
        float toDistance
    )
    {
        if (length <= 0.001f ||
            toDistance <= fromDistance + 0.001f)
        {
            image.gameObject.SetActive(false);
            return;
        }

        float t0 = Mathf.Clamp01(
            (fromDistance - segmentStart) / length
        );

        float t1 = Mathf.Clamp01(
            (toDistance - segmentStart) / length
        );

        DrawDotSegment(
            image,
            Vector2.Lerp(start, end, t0),
            Vector2.Lerp(start, end, t1)
        );
    }

    private void DrawDotSegment(
        Image image,
        Vector2 from,
        Vector2 to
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

        rect.anchoredPosition =
            (from + to) * 0.5f;

        rect.sizeDelta = new Vector2(
            length,
            Mathf.Max(1, dotSize)
        );

        rect.localRotation = Quaternion.Euler(
            0f,
            0f,
            Mathf.Atan2(delta.y, delta.x) *
            Mathf.Rad2Deg
        );

        image.color = dotColor;
    }

    private void HideMainLines()
    {
        foreach (Image image in mainDots)
        {
            if (image != null)
                image.gameObject.SetActive(false);
        }
    }

    private void HideBranchLines()
    {
        foreach (Image image in branchDots)
        {
            if (image != null)
                image.gameObject.SetActive(false);
        }
    }

    private void HideLines()
    {
        HideMainLines();
        HideBranchLines();
    }

    private void ClearSelection()
    {
        if (sequenceRoutine != null)
        {
            StopCoroutine(sequenceRoutine);
            sequenceRoutine = null;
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
        showBranch = false;

        connectionProgress = 0f;
        branchProgress = 0f;

        meetFlash.gameObject.SetActive(false);

        HideLines();

        resultText.enabled = true;
        resultPanel.SetActive(false);
    }

    private EncounterInteraction FindQuestionTarget(
    InspectionField a,
    InspectionField b)
    {
        InspectionField[] fields = { a, b };

        foreach (InspectionField field in fields)
        {
            if (field == null || field.role == FieldRole.Rule)
                continue;

            // Explicit target assigned in Inspector
            if (field.questionTarget != null)
                return field.questionTarget;

            // Automatically find the character for fields
            // located inside a character's hierarchy
            EncounterInteraction character =
                field.GetComponentInParent<EncounterInteraction>();

            if (character != null)
                return character;
        }

        return null;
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
