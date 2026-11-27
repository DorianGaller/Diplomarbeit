using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// UV-Lampe: schickt einen Strahl Kachel fuer Kachel los. Spiegel lenken ihn um 90 Grad um,
/// Waende (Collider auf den Block Layers, keine Trigger) halten ihn auf. Trifft er die Bluete, oeffnet sie sich.
/// Der Strahl wird aus SpriteRenderern (Draw Mode Tiled) mit dem Sprite uv_strahl gebaut.
/// </summary>
public class LightBeam : MonoBehaviour
{
    [Header("Strahl")]
    [Tooltip("Richtung, in die die Lampe leuchtet (1,0 = nach rechts)")]
    [SerializeField] private Vector2Int direction = Vector2Int.right;
    [SerializeField] private Sprite beamSprite;
    [Tooltip("Collider auf diesen Layern halten den Strahl auf (Waende, Hecken). Trigger wie das hohe Gras zaehlen nicht")]
    [SerializeField] private LayerMask blockLayers;
    [SerializeField] private int maxCells = 80;
    [Tooltip("Optional: gleiches Grid wie der Boden. Leer = Kacheln mit Groesse 1 ab (0,0)")]
    [SerializeField] private Grid grid;

    [Header("Darstellung")]
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = 6;
    [Tooltip("Dicke des Strahls in Kacheln (1 = so wie das Sprite gezeichnet ist)")]
    [SerializeField] private float thickness = 1f;

    [Header("Ziel")]
    [SerializeField] private UVBlossom target;

    private readonly List<SpriteRenderer> segments = new List<SpriteRenderer>();
    private readonly List<Collider2D> hits = new List<Collider2D>();
    private ContactFilter2D wallFilter;

    private void OnEnable() { MirrorTile.Changed += Recalculate; }
    private void OnDisable() { MirrorTile.Changed -= Recalculate; }

    private IEnumerator Start()
    {
        wallFilter = new ContactFilter2D();
        wallFilter.SetLayerMask(blockLayers);
        wallFilter.useTriggers = false;

        yield return null;   // Spiegel haben sich in OnEnable angemeldet
        Recalculate();
    }

    public void Recalculate()
    {
        List<Vector3> points = new List<Vector3>();
        Vector2Int dir = direction;
        Vector3Int cell = ToCell(transform.position);
        points.Add(CellCenter(cell) + (Vector3)(Vector2)dir * 0.5f);   // Start an der Linse
        bool hitTarget = false;

        for (int i = 0; i < maxCells; i++)
        {
            cell += new Vector3Int(dir.x, dir.y, 0);
            Vector3 center = CellCenter(cell);

            MirrorTile mirror = MirrorAt(cell);
            if (mirror != null)
            {
                points.Add(center);
                dir = mirror.Reflect(dir);
                continue;
            }

            if (target != null && target.Covers(center))
            {
                points.Add(center);
                hitTarget = true;
                break;
            }

            if (Blocked(center))
            {
                points.Add(center - (Vector3)(Vector2)dir * 0.5f);   // endet an der Wandkante
                break;
            }

            if (i == maxCells - 1) points.Add(center);
        }

        Draw(points);
        if (hitTarget) target.OnLightHit();
    }

    // ── Hilfen ────────────────────────────────────────────

    private MirrorTile MirrorAt(Vector3Int cell)
    {
        foreach (MirrorTile m in MirrorTile.All)
            if (m != null && m.Cell == cell) return m;
        return null;
    }

    private bool Blocked(Vector3 center)
    {
        hits.Clear();
        Physics2D.OverlapPoint(center, wallFilter, hits);
        foreach (Collider2D c in hits)
        {
            if (c == null) continue;
            if (c.GetComponentInParent<MirrorTile>() != null) continue;   // Spiegel selbst blockt nicht
            if (c.transform.IsChildOf(transform)) continue;                 // Lampe selbst blockt nicht
            return true;
        }
        return false;
    }

    private Vector3Int ToCell(Vector3 world) =>
        grid != null ? grid.WorldToCell(world) : Vector3Int.FloorToInt(world);

    private Vector3 CellCenter(Vector3Int cell)
    {
        Vector3 c = grid != null ? grid.GetCellCenterWorld(cell) : new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
        c.z = transform.position.z;
        return c;
    }

    private void Draw(List<Vector3> points)
    {
        int needed = Mathf.Max(0, points.Count - 1);
        while (segments.Count < needed)
        {
            GameObject go = new GameObject("Strahl " + segments.Count);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = beamSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = sortingOrder;
            segments.Add(sr);
        }

        for (int i = 0; i < segments.Count; i++)
        {
            SpriteRenderer sr = segments[i];
            bool on = i < needed;
            sr.gameObject.SetActive(on);
            if (!on) continue;

            Vector3 a = points[i], b = points[i + 1];
            Vector3 d = b - a;
            float len = d.magnitude;
            sr.transform.position = (a + b) * 0.5f;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one;
            sr.size = new Vector2(Mathf.Max(0.01f, len), thickness);
        }
    }
}