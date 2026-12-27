using System.Collections.Generic;
using UnityEngine;

// Put this on GameSystems. ONE is enough for the whole game.
// Plays one thud every time a traveler's item lands on the desk:
// passports, visas, third documents, and anything they hand
// over while talking.
public class DropThud : MonoBehaviour
{
    [Header("One Thud For Everything")]
    public AudioClip thudSound;

    [Range(0f, 1f)]
    public float volume = 0.5f;

    [Tooltip("Tiny random pitch change, so two documents don't sound identical.")]
    [Range(0f, 0.2f)]
    public float randomPitch = 0.06f;

    private class Document
    {
        public EncounterArrival arrival;
        public Transform item;
        public Vector3 landing;
        public bool ready;
        public bool landed;
    }

    private class Handover
    {
        public EncounterInteraction interaction;
        public bool landed;
    }

    private readonly List<Document> documents =
        new List<Document>();

    private readonly List<Handover> handovers =
        new List<Handover>();

    private AudioSource source;

    // =====================================
    // SETUP
    // =====================================

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        // Find every traveler, even the ones still hidden.
        foreach (EncounterArrival arrival in
            FindObjectsByType<EncounterArrival>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
        {
            AddDocument(arrival, arrival.firstDocument);
            AddDocument(arrival, arrival.secondDocument);
            AddDocument(arrival, arrival.thirdDocument);
        }

        foreach (EncounterInteraction interaction in
            FindObjectsByType<EncounterInteraction>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
        {
            if (interaction.handoverObject != null)
            {
                handovers.Add(new Handover
                {
                    interaction = interaction
                });
            }
        }
    }

    private void AddDocument(
        EncounterArrival arrival,
        Transform item)
    {
        if (item == null)
            return;

        documents.Add(new Document
        {
            arrival = arrival,
            item = item
        });
    }

    // =====================================
    // WATCH FOR LANDINGS
    // =====================================

    private void LateUpdate()
    {
        foreach (Document document in documents)
            CheckDocument(document);

        foreach (Handover handover in handovers)
            CheckHandover(handover);
    }

    private void CheckDocument(Document document)
    {
        if (document.landed ||
            document.item == null ||
            document.arrival == null ||
            !document.arrival.isActiveAndEnabled)
        {
            return;
        }

        // Before the throw, the hidden document is still
        // sitting on the exact spot where it will land.
        if (!document.item.gameObject.activeSelf)
        {
            if (!document.ready)
            {
                document.landing = document.item.position;
                document.ready = true;
            }

            return;
        }

        if (document.ready &&
            IsAt(document.item.position, document.landing))
        {
            document.landed = true;
            PlayThud();
        }
    }

    private void CheckHandover(Handover handover)
    {
        EncounterInteraction interaction =
            handover.interaction;

        if (interaction == null ||
            interaction.handoverObject == null)
        {
            return;
        }

        // Not handed over yet.
        if (!interaction.ObjectGiven)
        {
            handover.landed = false;
            return;
        }

        if (handover.landed ||
            !interaction.handoverObject.activeInHierarchy)
        {
            return;
        }

        // Without both points the item just appears.
        bool isThrown =
            interaction.handoverStartPoint != null &&
            interaction.handoverLandingPoint != null;

        if (!isThrown ||
            IsAt(
                interaction.handoverObject.transform.position,
                interaction.handoverLandingPoint.position))
        {
            handover.landed = true;
            PlayThud();
        }
    }

    private bool IsAt(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(a, b) < 0.01f;
    }

    // =====================================
    // PLAY
    // =====================================

    private void PlayThud()
    {
        if (thudSound == null)
            return;

        // Cut the last one, like the stamps.
        source.Stop();

        source.pitch = 1f +
            Random.Range(-randomPitch, randomPitch);

        source.PlayOneShot(thudSound, volume);
    }
}