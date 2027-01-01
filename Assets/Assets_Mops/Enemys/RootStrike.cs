using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Wurzeln schlagen aus dem Boden: erst Warnkreis, dann Schlag. Trifft Spieler UND Roboter.
/// Ein leeres Objekt pro Kammer. Laeuft nur, waehrend in der Kammer Gegner leben.
/// Fuer den Boss: Spawner leer lassen und StrikeAt(...) bzw. StrikeRow(...) selbst aufrufen.
/// </summary>
public class RootStrike : MonoBehaviour
{
    public enum Pattern { NearPlayer, RowFromCenter }

    [Header("Ablauf")]
    [Tooltip("Spawner der Kammer. Leer = keine automatischen Schlaege")]
    [SerializeField] private EnemySpawn enemySpawn;
    [Tooltip("NearPlayer = einer nahe beim Spieler. RowFromCenter = Reihe von diesem Objekt in Richtung Spieler")]
    [SerializeField] private Pattern pattern = Pattern.NearPlayer;
    [Tooltip("Zeit zwischen zwei Angriffen (Sekunden)")]
    [SerializeField] private float interval = 4f;
    [Tooltip("So lange sieht man den Warnkreis vorher (Sekunden)")]
    [SerializeField] private float warnTime = 1f;

    [Header("Treffer")]
    [SerializeField] private int damage = 15;
    [SerializeField] private float radius = 1.2f;
    [SerializeField] private bool hitsEnemies = true;

    [Header("NearPlayer")]
    [Tooltip("So weit darf der Kreis neben dem Spieler liegen")]
    [SerializeField] private float maxOffset = 1f;

    [Header("RowFromCenter")]
    [SerializeField] private int rowCount = 3;
    [Tooltip("Abstand vom Mittelpunkt bis zum ersten Kreis")]
    [SerializeField] private float rowStart = 4f;
    [SerializeField] private float rowSpacing = 2.3f;
    [Tooltip("Zeitversatz von Kreis zu Kreis (Sekunden)")]
    [SerializeField] private float rowDelay = 0.2f;

    [Header("Bilder")]
    [SerializeField] private Sprite warningSprite;
    [Tooltip("wurzelschlag_0 bis wurzelschlag_3")]
    [SerializeField] private Sprite[] strikeFrames;
    [SerializeField] private float frameTime = 0.05f;
    [Tooltip("So lange bleiben die Wurzeln oben (Sekunden)")]
    [SerializeField] private float holdTime = 0.35f;
    [SerializeField] private int warningSortingOrder = 5;
    [SerializeField] private int strikeSortingOrder = 100;

    [Header("Sound (optional)")]
    [SerializeField] private AudioClip strikeSound;
    [Range(0f, 1f)][SerializeField] private float volume = 0.8f;

    private Transform player;
    private int wallMask;
    private float timer;

    private void Awake() => wallMask = LayerMask.GetMask("Tilemap");

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    private void Update()
    {
        if (player == null || enemySpawn == null || !enemySpawn.WaveRunning)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer < interval) return;
        timer = 0f;

        if (pattern == Pattern.NearPlayer) StrikeNear(player.position);
        else StrikeRow(transform.position, player.position - transform.position);
    }

    /// <summary>Ein Schlag nahe bei dieser Stelle (nicht in Waenden).</summary>
    public void StrikeNear(Vector2 position)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 p = position + Random.insideUnitCircle * maxOffset;
            if (IsWall(p)) continue;
            StrikeAt(p);
            return;
        }
        StrikeAt(position);
    }

    /// <summary>Mehrere Schlaege hintereinander in einer Linie.</summary>
    public void StrikeRow(Vector2 from, Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.01f) direction = Vector2.down;
        direction.Normalize();

        for (int i = 0; i < rowCount; i++)
        {
            Vector2 p = from + direction * (rowStart + rowSpacing * i);
            if (!IsWall(p)) StrikeAt(p, rowDelay * i);
        }
    }

    /// <summary>Ein Schlag genau hier: Warnkreis, dann Wurzeln.</summary>
    public void StrikeAt(Vector2 position, float delay = 0f) => StartCoroutine(StrikeRoutine(position, delay));

    private bool IsWall(Vector2 p)
    {
        foreach (Collider2D col in Physics2D.OverlapCircleAll(p, 0.5f, wallMask))
            if (!col.isTrigger) return true;
        return false;
    }

    private IEnumerator StrikeRoutine(Vector2 position, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        // 1. Warnkreis, blinkt zum Schluss schneller
        SpriteRenderer warning = CreateSprite("RootWarning", warningSprite, position, warningSortingOrder);
        if (warningSprite != null)
            warning.transform.localScale = Vector3.one * (radius / Mathf.Max(0.01f, warningSprite.bounds.extents.x));

        for (float t = 0f; t < warnTime; t += Time.deltaTime)
        {
            float k = t / warnTime;
            float blink = 0.5f + 0.5f * Mathf.Sin(k * k * 40f);
            warning.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.45f, 1f, blink) * Mathf.Clamp01(k * 6f));
            yield return null;
        }
        Destroy(warning.gameObject);

        // 2. Wurzeln schiessen hoch, Treffer sofort
        SpriteRenderer root = CreateSprite("RootStrike", null, position, strikeSortingOrder);
        EnemySound.Play(root, strikeSound, volume);
        DealDamage(position);

        int count = strikeFrames != null ? strikeFrames.Length : 0;
        for (int i = 0; i < count; i++)
        {
            root.sprite = strikeFrames[i];
            yield return new WaitForSeconds(frameTime);
        }
        yield return new WaitForSeconds(holdTime);

        // 3. Zurueck in den Boden
        for (int i = count - 1; i >= 0; i--)
        {
            root.sprite = strikeFrames[i];
            yield return new WaitForSeconds(frameTime);
        }
        root.sprite = null;
        Destroy(root.gameObject, 1f);   // Sound noch ausklingen lassen
    }

    private void DealDamage(Vector2 position)
    {
        HashSet<Component> hit = new HashSet<Component>();   // jeden nur einmal treffen

        // Etwas kleiner als der Warnkreis: nur streifen zaehlt nicht
        foreach (Collider2D col in Physics2D.OverlapCircleAll(position, radius * 0.8f))
        {
            PlayerLife playerLife = col.isTrigger ? null : col.GetComponentInParent<PlayerLife>();
            if (playerLife != null)
            {
                if (hit.Add(playerLife)) playerLife.TakeDamage(damage);
                continue;
            }

            if (!hitsEnemies) continue;
            EnemyLife enemy = col.GetComponentInParent<EnemyLife>();
            if (enemy != null && hit.Add(enemy)) enemy.TakeDamage(damage);
        }
    }

    // Als Kind, damit beim Ausschalten/Loeschen nichts liegen bleibt
    private SpriteRenderer CreateSprite(string objectName, Sprite sprite, Vector2 position, int order)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(transform, true);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = order;
        return r;
    }

    private void OnDrawGizmosSelected()
    {
        if (pattern != Pattern.RowFromCenter) return;
        Gizmos.color = Color.magenta;
        for (int i = 0; i < rowCount; i++)
            Gizmos.DrawWireSphere(transform.position, rowStart + rowSpacing * i);
    }
}