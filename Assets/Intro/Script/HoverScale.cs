
using UnityEngine;
using UnityEngine.EventSystems;

public class HoverScale : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("Settings")]
    public RectTransform hoverTarget;

    [Range(1f, 1.3f)]
    public float hoverScale = 1.10f;

    public float animationSpeed = 12f;

    private Vector3 originalScale;
    private bool isHovering;

    void Awake()
    {
        if (hoverTarget != null)
            originalScale = hoverTarget.localScale;
    }

    void Update()
    {
        if (hoverTarget == null)
            return;

        // only scale the text image
        Vector3 target = isHovering
            ? originalScale * hoverScale
            : originalScale;

        hoverTarget.localScale = Vector3.Lerp(
            hoverTarget.localScale,
            target,
            Mathf.Clamp01(Time.unscaledDeltaTime * animationSpeed)
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
    }

    void OnDisable()
    {
        isHovering = false;

        if (hoverTarget != null)
            hoverTarget.localScale = originalScale;
    }
}
