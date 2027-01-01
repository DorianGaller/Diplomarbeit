using UnityEngine;

/// <summary>
/// Wurzeltor zwischen den Kammern (Wurzelhalle, Stock 3).
/// Zu, bis der Spawner bei "Open When Cleared" geschafft ist.
/// Mit "Close While Fighting" waechst es hinter dem Spieler wieder zu, solange dieser Kampf laeuft.
/// Collider und Layer werden beim Hinzufuegen automatisch eingestellt.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class RootGate : MonoBehaviour
{
    [Header("Ausloeser")]
    [Tooltip("Tor geht auf, wenn dieser Spawner alle Wellen geschafft hat")]
    [SerializeField] private EnemySpawn openWhenCleared;
    [Tooltip("Optional: Tor ist wieder zu, solange dieser Kampf laeuft (Spawner der naechsten Kammer)")]
    [SerializeField] private EnemySpawn closeWhileFighting;
    [Tooltip("Wartezeit vor dem Aufgehen, damit die Kamera schon hinschaut (wie Camera Pan Duration)")]
    [SerializeField] private float openDelay = 1f;

    [Header("Bilder")]
    [Tooltip("wurzeltor_0 (zu) bis wurzeltor_4 (offen)")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float frameTime = 0.12f;

    [Header("Sound (optional)")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [Range(0f, 1f)][SerializeField] private float volume = 0.8f;

    private SpriteRenderer sr;
    private BoxCollider2D box;
    private Transform player;

    private bool unlocked;      // Kampf davor geschafft (bleibt so, auch wenn der Raum beim Verlassen zurueckgesetzt wird)
    private bool fightDone;     // Kampf danach geschafft
    private bool open;
    private bool started;
    private float openTimer;
    private float frame;        // 0 = zu, frames.Length - 1 = offen

    // Laeuft im Editor beim Hinzufuegen vom Script
    private void Reset()
    {
        GetComponent<BoxCollider2D>().size = new Vector2(1f, 5f);
        int layer = LayerMask.NameToLayer("Tilemap");
        if (layer >= 0) gameObject.layer = layer;
        GetComponent<SpriteRenderer>().sortingOrder = 20;
    }

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
    }

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    private void Update()
    {
        if (openWhenCleared != null && openWhenCleared.IsCleared) unlocked = true;
        if (closeWhileFighting != null && closeWhileFighting.IsCleared) fightDone = true;

        bool fighting = closeWhileFighting != null && closeWhileFighting.IsRunning && !fightDone;
        bool wantOpen = unlocked && !fighting;

        // Erster Frame: laut Spielstand schon offen -> ohne Animation und Ton
        if (!started)
        {
            started = true;
            open = wantOpen;
            frame = open ? LastFrame : 0f;
            box.enabled = !open;
            Show();
            return;
        }

        if (wantOpen && !open)
        {
            openTimer += Time.deltaTime;
            if (openTimer >= openDelay) SetOpen(true);
        }
        else if (!wantOpen && open && !PlayerInGate())   // nie auf dem Spieler zuwachsen
        {
            SetOpen(false);
        }

        float target = open ? LastFrame : 0f;
        if (!Mathf.Approximately(frame, target))
        {
            frame = Mathf.MoveTowards(frame, target, Time.deltaTime / Mathf.Max(0.01f, frameTime));
            Show();
            if (open && Mathf.Approximately(frame, target)) box.enabled = false;   // erst ganz offen durchlassen
        }
    }

    private float LastFrame => frames != null && frames.Length > 0 ? frames.Length - 1 : 0f;

    private void SetOpen(bool value)
    {
        open = value;
        openTimer = 0f;
        if (!open) box.enabled = true;               // beim Zuwachsen sofort dicht
        else if (LastFrame <= 0f) box.enabled = false;
        EnemySound.Play(this, open ? openSound : closeSound, volume);
    }

    private void Show()
    {
        if (frames == null || frames.Length == 0) return;
        Sprite s = frames[Mathf.Clamp(Mathf.RoundToInt(frame), 0, frames.Length - 1)];
        if (s != null) sr.sprite = s;
    }

    // Collider ist bei offenem Tor aus, deshalb selbst rechnen
    private bool PlayerInGate()
    {
        if (player == null) return false;
        Vector2 local = (Vector2)transform.InverseTransformPoint(player.position) - box.offset;
        return Mathf.Abs(local.x) < box.size.x * 0.5f + 1f && Mathf.Abs(local.y) < box.size.y * 0.5f + 1f;
    }
}