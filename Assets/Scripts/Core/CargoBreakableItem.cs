
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(PolygonCollider2D))]
[RequireComponent(typeof(AudioSource))]
public class CargoBreakableItem : MonoBehaviour
{
    [Header("Sprites")]
    public SpriteRenderer itemRenderer;
    public Sprite normalSprite;
    public Sprite brokenSprite;

    [Header("Hit Area")]
    public PolygonCollider2D hitCollider;

    [Header("Damage")]
    [Min(1)]
    public int hitsToBreak = 3;

    [Header("Sound Effects")]
    public AudioSource audioSource;
    public AudioClip tearingSound;
    public AudioClip finalTearingSound;

    [Header("Events")]
    public UnityEvent onHit = new UnityEvent();
    public UnityEvent onBroken = new UnityEvent();

    [Header("Runtime")]
    [SerializeField] private int currentHits;
    [SerializeField] private bool isBroken;

    public int CurrentHits => currentHits;
    public bool IsBroken => isBroken;

    // =====================================
    // AWAKE
    // =====================================

    private void Awake()
    {
        if (itemRenderer == null)
            itemRenderer = GetComponent<SpriteRenderer>();

        if (hitCollider == null)
            hitCollider = GetComponent<PolygonCollider2D>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (normalSprite == null && itemRenderer != null)
            normalSprite = itemRenderer.sprite;

        ResetDamage();
    }

    // =====================================
    // RECEIVE DAMAGE
    // =====================================

    public void ReceiveHit()
    {
        if (isBroken || !isActiveAndEnabled)
            return;

        currentHits++;

        bool finalHit = currentHits >= hitsToBreak;

        // =================================
        // PLAY SOUND EFFECT
        // =================================

        if (audioSource != null)
        {
            AudioClip selectedSound = finalHit
                ? finalTearingSound
                : tearingSound;

            if (selectedSound != null)
            {
                audioSource.Stop();
                audioSource.PlayOneShot(selectedSound);
            }
        }

        Debug.Log(
            gameObject.name + ": Hit " +
            currentHits + "/" + hitsToBreak,
            this
        );

        onHit?.Invoke();

        // =================================
        // BREAK ON FINAL HIT
        // =================================

        if (finalHit)
            BreakItem();
    }

    // =====================================
    // BREAK ITEM
    // =====================================

    private void BreakItem()
    {
        if (isBroken)
            return;

        isBroken = true;

        // Change normal sprite to broken sprite.
        if (itemRenderer != null &&
            brokenSprite != null)
        {
            itemRenderer.sprite = brokenSprite;
        }

        Debug.Log(
            gameObject.name + ": BROKEN!",
            this
        );

        // Notify alternate ending system.
        onBroken?.Invoke();
    }

    // =====================================
    // RESET DAMAGE
    // =====================================

    public void ResetDamage()
    {
        currentHits = 0;
        isBroken = false;

        if (itemRenderer != null &&
            normalSprite != null)
        {
            itemRenderer.sprite = normalSprite;
        }
    }
}
