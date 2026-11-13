
using UnityEngine;
using UnityEngine.EventSystems;

public enum FieldRole
{
    Document,
    Evidence,
    Rule
}

public enum RuleAction
{
    None,
    Deny,
    Detain
}

[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class InspectionField : MonoBehaviour, IPointerClickHandler
{
    [Header("Information")]
    public string dataKey;
    public string dataValue;
    public FieldRole role = FieldRole.Document;

    [Header("Document Source")]
    public Transform documentRoot;

    [Header("Rule and Evidence")]
    public bool evidenceFound;
    public RuleAction ruleAction = RuleAction.None;

    private BoxCollider2D hitbox;
    private SpriteRenderer highlight;

    public Vector3 Center => hitbox.bounds.center;

    void Awake()
    {
        hitbox = GetComponent<BoxCollider2D>();
        highlight = GetComponent<SpriteRenderer>();

        highlight.sortingOrder = 30;
        SetHighlight(false);
    }

    void Start()
    {
        // unrevealed evidence cannot be selected
        if (role == FieldRole.Evidence)
            hitbox.enabled = evidenceFound;
    }

    public void SetHighlight(bool selected)
    {
        highlight.color = selected
            ? new Color(0.95f, 0.78f, 0.28f, 0.35f)
            : new Color(0.95f, 0.78f, 0.28f, 0f);
    }

    public void RevealEvidence()
    {
        evidenceFound = true;
        hitbox.enabled = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (InspectController.Instance != null)
            InspectController.Instance.SelectField(this);
    }
}
