using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drehbarer Spiegel fuer den UV-Strahl (F = umklappen zwischen "/" und "\").
/// Steht genau in der Mitte einer Kachel. Der LightBeam fragt die Spiegel ueber ihre Kachel ab.
/// </summary>
public class MirrorTile : GardenInteractable
{
    [Header("Spiegel")]
    [Tooltip("An = \"/\" (unten links nach oben rechts), Aus = \"\\\"")]
    [SerializeField] private bool slashRight = true;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite slashRightSprite;   // spiegel_schraeg_rechts  "/"
    [SerializeField] private Sprite slashLeftSprite;    // spiegel_schraeg_links   "\"
    [Tooltip("Optional: gleiches Grid wie der Boden. Leer = Kacheln mit Groesse 1 ab (0,0)")]
    [SerializeField] private Grid grid;

    [Header("Sound (optional)")]
    [SerializeField] private AudioClip turnSound;
    [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;

    public static readonly List<MirrorTile> All = new List<MirrorTile>();
    /// <summary>Wird gefeuert, wenn ein Spiegel gedreht wurde -> Strahl neu berechnen.</summary>
    public static event System.Action Changed;
    /// <summary>Nach dem Loesen (Bluete offen) lassen sich die Spiegel nicht mehr drehen.</summary>
    public static bool Locked;

    public Vector3Int Cell => grid != null ? grid.WorldToCell(transform.position)
                                           : Vector3Int.FloorToInt(transform.position);

    protected override bool CanInteract => !Locked;

    private void Reset()
    {
        promptText = "Press F to turn the mirror";
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        ApplySprite();
    }

    private void OnEnable() { All.Add(this); }

    protected override void OnDisable()
    {
        base.OnDisable();
        All.Remove(this);
    }

    protected override void Interact()
    {
        slashRight = !slashRight;
        ApplySprite();
        EnemySound.Play(this, turnSound, volume);
        Changed?.Invoke();
    }

    /// <summary>Neue Richtung des Strahls nach dem Spiegel.</summary>
    public Vector2Int Reflect(Vector2Int dir)
    {
        // "/" : rechts->oben, oben->rechts, links->unten, unten->links
        // "\" : rechts->unten, unten->rechts, links->oben, oben->links
        return slashRight ? new Vector2Int(dir.y, dir.x) : new Vector2Int(-dir.y, -dir.x);
    }

    private void ApplySprite()
    {
        if (spriteRenderer == null) return;
        Sprite s = slashRight ? slashRightSprite : slashLeftSprite;
        if (s != null) spriteRenderer.sprite = s;
    }
}