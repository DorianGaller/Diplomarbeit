using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Leuchtpilz in der Wurzelhalle: Im Lichtkreis ist der Stalker sichtbar.
/// Lichtkreis = Kind-Objekt mit dem Sprite wurzel_pilzlicht (Groesse stellt das Script ein).
/// </summary>
public class GlowMushroom : MonoBehaviour
{
    private static readonly List<GlowMushroom> all = new List<GlowMushroom>();

    [Tooltip("In diesem Umkreis wird der Stalker sichtbar")]
    [SerializeField] private float radius = 2.8f;
    [Tooltip("SpriteRenderer vom Lichtkreis (wurzel_pilzlicht)")]
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private float pulseSpeed = 1.5f;

    private float baseAlpha = 1f;

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);

    private void Start()
    {
        if (glow == null || glow.sprite == null) return;

        baseAlpha = glow.color.a;
        float spriteRadius = glow.sprite.bounds.extents.x * Mathf.Abs(transform.lossyScale.x);
        if (spriteRadius > 0.01f)
            glow.transform.localScale = Vector3.one * (radius / spriteRadius);
    }

    private void Update()
    {
        if (glow == null) return;

        Color c = glow.color;
        c.a = baseAlpha * (0.85f + 0.15f * Mathf.Sin(Time.time * pulseSpeed + transform.position.x));
        glow.color = c;
    }

    public static bool IsLit(Vector2 position)
    {
        foreach (GlowMushroom m in all)
            if (Vector2.Distance(position, m.transform.position) <= m.radius)
                return true;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}