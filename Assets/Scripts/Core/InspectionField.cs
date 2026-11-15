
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

public enum DataValue
{
    Valid,
    NotValid
}

[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class InspectionField : MonoBehaviour, IPointerClickHandler
{

    [Header("Data Keys - Exists and Validity")]

    public new bool name;
    public bool nameValid = false;

    public bool gender;
    public bool genderValid = false;

    public bool age;
    public bool ageValid = false;

    public bool nationality;
    public bool nationalityValid = false;

    public bool passportNumber;
    public bool passportNumberValid = false;

    public bool expiryDate;
    public bool expiryDateValid = false;

    public bool visaStatus;
    public bool visaStatusValid = false;

    public bool purpose;
    public bool purposeValid = false;

    public bool destination;
    public bool destinationValid = false;

    public bool duration;
    public bool durationValid = false;

    public bool entryMode;
    public bool entryModeValid = false;

    public bool cargoDescription;
    public bool cargoDescriptionValid = false;

    public bool cargoWeight;
    public bool cargoWeightValid = false;

    public bool photo;
    public bool photoValid = false;

    public bool restrictedWeapons;
    public bool restrictedWeaponsValid = false;

    public bool propertyDamage;
    public bool propertyDamageValid = false;

    public bool evidenceTampering;
    public bool evidenceTamperingValid = false;


    [Header("Information")]
    public FieldRole role = FieldRole.Document;

    // Kept for compatibility with older data.
    [HideInInspector]
    public DataValue dataValue = DataValue.Valid;

    [Header("Document Source")]
    public Transform documentRoot;

    [Header("Question Target")]
    public EncounterInteraction questionTarget;

    [Header("Inspection Area")]
    public bool allowTopViewInspection = false;

    [Header("Rule and Evidence")]
    public bool evidenceFound;
    public RuleAction ruleAction = RuleAction.None;

    private BoxCollider2D hitbox;
    private SpriteRenderer highlight;

    public Vector3 Center =>
        hitbox != null
            ? hitbox.bounds.center
            : transform.position;

    private void Awake()
    {
        hitbox = GetComponent<BoxCollider2D>();
        highlight = GetComponent<SpriteRenderer>();

        highlight.sortingOrder = 30;
        SetHighlight(false);
    }

    private void Start()
    {
        if (role == FieldRole.Evidence)
            hitbox.enabled = evidenceFound;
    }

    public void SetHighlight(bool selected)
    {
        if (highlight == null)
            return;

        highlight.color = selected
            ? new Color(1f, 1f, 1f, 0.35f)
            : new Color(1f, 1f, 1f, 0f);
    }

    // Check whether two fields share a DataKey
    public bool HasSharedDataKey(InspectionField other)
    {
        if (other == null)
            return false;

        return
            (name && other.name) ||
            (gender && other.gender) ||
            (age && other.age) ||
            (nationality && other.nationality) ||
            (passportNumber && other.passportNumber) ||
            (expiryDate && other.expiryDate) ||
            (visaStatus && other.visaStatus) ||
            (purpose && other.purpose) ||
            (destination && other.destination) ||
            (duration && other.duration) ||
            (entryMode && other.entryMode) ||
            (cargoDescription && other.cargoDescription) ||
            (cargoWeight && other.cargoWeight) ||
            (photo && other.photo) ||
            (restrictedWeapons && other.restrictedWeapons) ||
            (propertyDamage && other.propertyDamage) ||
            (evidenceTampering && other.evidenceTampering);
    }

    // Check validity for a matching DataKey
    private static bool IsSharedKeyInvalid(
        bool existsA,
        bool validA,
        bool existsB,
        bool validB)
    {
        return existsA &&
               existsB &&
               (!validA || !validB);
    }

    // True if at least one shared DataKey is invalid
    public bool HasInvalidSharedDataKey(InspectionField other)
    {
        if (other == null)
            return false;

        return
            IsSharedKeyInvalid(name, nameValid,
                other.name, other.nameValid) ||

            IsSharedKeyInvalid(gender, genderValid,
                other.gender, other.genderValid) ||

            IsSharedKeyInvalid(age, ageValid,
                other.age, other.ageValid) ||

            IsSharedKeyInvalid(nationality, nationalityValid,
                other.nationality, other.nationalityValid) ||

            IsSharedKeyInvalid(passportNumber, passportNumberValid,
                other.passportNumber, other.passportNumberValid) ||

            IsSharedKeyInvalid(expiryDate, expiryDateValid,
                other.expiryDate, other.expiryDateValid) ||

            IsSharedKeyInvalid(visaStatus, visaStatusValid,
                other.visaStatus, other.visaStatusValid) ||

            IsSharedKeyInvalid(purpose, purposeValid,
                other.purpose, other.purposeValid) ||

            IsSharedKeyInvalid(destination, destinationValid,
                other.destination, other.destinationValid) ||

            IsSharedKeyInvalid(duration, durationValid,
                other.duration, other.durationValid) ||

            IsSharedKeyInvalid(entryMode, entryModeValid,
                other.entryMode, other.entryModeValid) ||

            IsSharedKeyInvalid(cargoDescription, cargoDescriptionValid,
                other.cargoDescription, other.cargoDescriptionValid) ||

            IsSharedKeyInvalid(cargoWeight, cargoWeightValid,
                other.cargoWeight, other.cargoWeightValid) ||

            IsSharedKeyInvalid(photo, photoValid,
                other.photo, other.photoValid) ||

            IsSharedKeyInvalid(restrictedWeapons, restrictedWeaponsValid,
                other.restrictedWeapons, other.restrictedWeaponsValid) ||

            IsSharedKeyInvalid(propertyDamage, propertyDamageValid,
                other.propertyDamage, other.propertyDamageValid) ||

            IsSharedKeyInvalid(evidenceTampering, evidenceTamperingValid,
                other.evidenceTampering, other.evidenceTamperingValid);
    }

    public void RevealEvidence()
    {
        evidenceFound = true;

        if (hitbox != null)
            hitbox.enabled = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (InspectController.Instance != null &&
            InspectController.Instance.IsActive)
        {
            InspectController.Instance.SelectField(this);
            return;
        }

        // Normal character interaction
        EncounterInteraction interaction =
            GetComponentInParent<EncounterInteraction>();

        if (interaction != null)
            interaction.OnPointerClick(eventData);
    }
}
