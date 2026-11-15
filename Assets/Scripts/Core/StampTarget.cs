
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.RuleTile.TilingRuleOutput;

public enum StampDecision
{
    None,
    Approved,
    Denied
}

public class StampTarget : MonoBehaviour
{
    [Header("Stamp Area")]
    public Vector2 areaOffset = Vector2.zero;
    public Vector2 areaSize = new Vector2(1.5f, 0.8f);

    [Header("Imprint Appearance")]
    public float imprintScale = 0.4f;
    public float imprintRotation = 0f;
    public int imprintSortingOrder = 40;
    public Vector2 imprintOffset = new Vector2(0f, -0.18f);

    [Header("Saved Decision")]
    [SerializeField]
    private StampDecision savedDecision = StampDecision.None;

    public StampDecision Decision => savedDecision;

    // Store ALL imprints instead of only one
    private readonly List<GameObject> imprints =
        new List<GameObject>();

    void Awake()
    {
        savedDecision = StampDecision.None;
    }

    public bool ContainsPoint(Vector3 worldPoint)
    {
        if (!isActiveAndEnabled)
            return false;

        Vector3 localPoint =
            transform.InverseTransformPoint(worldPoint);

        float x = localPoint.x - areaOffset.x;
        float y = localPoint.y - areaOffset.y;

        return
            Mathf.Abs(x) <= areaSize.x * 0.5f &&
            Mathf.Abs(y) <= areaSize.y * 0.5f;
    }

    public bool TryStamp(
        StampDecision decision,
        Vector3 worldPosition,
        Sprite imprintSprite,
        float opacity)
    {
        if (decision == StampDecision.None)
            return false;

        // Allow multiple stamps of the same decision
        // Do not allow Approved and Denied to mix
        if (savedDecision != StampDecision.None &&
            savedDecision != decision)
        {
            Debug.Log(
                "Passport already has a different decision."
            );
            return false;
        }

        if (!ContainsPoint(worldPosition))
            return false;

        if (imprintSprite == null)
        {
            Debug.LogWarning(
                "Imprint Sprite is missing.",
                this
            );
            return false;
        }

        if (opacity <= 0f)
            return false;

        // Create a NEW imprint every time
        GameObject newImprint = new GameObject(
            decision == StampDecision.Approved
                ? "APPROVED Imprint"
                : "DENIED Imprint"
        );

        // Parent to Passport so it follows dragging
        newImprint.transform.SetParent(
            transform,
            false
        );

        Vector3 offsetWorld = new Vector3(
        imprintOffset.x,
        imprintOffset.y,
        0f
        );

        newImprint.transform.position = new Vector3(
            worldPosition.x,
            worldPosition.y,
            transform.position.z
        ) + offsetWorld;

        newImprint.transform.localRotation =
            Quaternion.Euler(
                0f,
                0f,
                imprintRotation
            );

        newImprint.transform.localScale =
            Vector3.one * imprintScale;

        SpriteRenderer renderer =
            newImprint.AddComponent<SpriteRenderer>();

        renderer.sprite = imprintSprite;

        // Original PNG colors with decreasing alpha
        renderer.color = new Color(
            1f,
            1f,
            1f,
            Mathf.Clamp01(opacity)
        );

        SpriteRenderer passportRenderer =
    GetComponentInParent<SpriteRenderer>();

        if (passportRenderer != null)
        {
            // Follow the Passport sorting layer
            renderer.sortingLayerID =
                passportRenderer.sortingLayerID;

            // Use the same Sprite Mask behavior as Passport
            renderer.maskInteraction =
                passportRenderer.maskInteraction;

            // Keep the imprint directly above the Passport
            renderer.sortingOrder =
                passportRenderer.sortingOrder + 1;
        }
        else
        {
            renderer.sortingOrder = imprintSortingOrder;
        }

        // Save the new imprint without deleting old ones
        imprints.Add(newImprint);

        // Save Passport decision
        savedDecision = decision;

        Debug.Log(
            "Passport stamped: " + savedDecision +
            " | Total imprints: " + imprints.Count +
            " | Alpha: " + opacity,
            this
        );

        return true;
    }

    public void ClearDecision()
    {
        savedDecision = StampDecision.None;

        // Remove all imprints when resetting the Passport
        foreach (GameObject imprint in imprints)
        {
            if (imprint != null)
                Destroy(imprint);
        }

        imprints.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.DrawWireCube(
            areaOffset,
            new Vector3(
                areaSize.x,
                areaSize.y,
                0.01f
            )
        );

        Gizmos.matrix = Matrix4x4.identity;
    }
}