using UnityEngine;

/// <summary>
/// Ein Bewaesserungs-Ventil (F = aufdrehen). Die Reihenfolge prueft die ValveSequence.
/// Optional: Wasser-Partikel spritzen beim Aufdrehen und laufen weiter, solange das Ventil offen ist.
/// </summary>
public class Valve : GardenInteractable
{
    [Header("Ventil")]
    [SerializeField] private ValveSequence sequence;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;

    [Header("Wasser (optional)")]
    [Tooltip("Particle System als Kind: laeuft, solange das Ventil offen ist")]
    [SerializeField] private ParticleSystem waterParticles;
    [Tooltip("So viele Tropfen spritzen extra beim Aufdrehen")]
    [SerializeField] private int burstOnOpen = 25;

    [Header("Sound (optional)")]
    [SerializeField] private AudioClip turnSound;
    [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;

    public bool IsOpen { get; private set; }

    protected override bool CanInteract => !IsOpen && sequence != null && !sequence.IsSolved && !sequence.IsResetting;

    private void Reset()
    {
        promptText = "Press F to open the valve";
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (sequence == null) sequence = GetComponentInParent<ValveSequence>();
    }

    protected override void Interact()
    {
        EnemySound.Play(this, turnSound, volume);
        SetOpen(true);
        if (waterParticles != null) waterParticles.Emit(burstOnOpen);   // erster Schwall
        sequence.Turn(this);
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;

        if (spriteRenderer != null)
        {
            Sprite s = open ? openSprite : closedSprite;
            if (s != null) spriteRenderer.sprite = s;
        }

        if (waterParticles != null)
        {
            if (open && !waterParticles.isPlaying) waterParticles.Play();
            else if (!open) waterParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // Tropfen fallen noch fertig
        }
    }
}