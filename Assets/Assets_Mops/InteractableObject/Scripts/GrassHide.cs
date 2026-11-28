using UnityEngine;

/// <summary>
/// Kommt auf die Gras-Tilemap (Tilemap Collider 2D mit Is Trigger).
/// Steht der Spieler im Gras, wird er halb durchsichtig (weich ein-/ausgeblendet).
/// Setzt die Durchsichtigkeit jedes Frame neu, damit z.B. das rote Aufblitzen beim Treffer sie nicht zuruecksetzt.
/// Laeuft der Spieler durchs Gras, raschelt es (zufaelliger Sound, leicht verschiedene Tonhoehe).
/// </summary>
public class GrassHide : MonoBehaviour
{
    [Tooltip("Durchsichtigkeit im Gras (1 = normal, 0 = unsichtbar)")]
    [Range(0f, 1f)] [SerializeField] private float hiddenAlpha = 0.5f;
    [Tooltip("Wie schnell ein-/ausgeblendet wird (Alpha pro Sekunde)")]
    [SerializeField] private float fadeSpeed = 4f;

    [Header("Rascheln (optional)")]
    [Tooltip("Zufaellig einer davon, solange man durchs Gras laeuft (gras_rascheln_1..3)")]
    [SerializeField] private AudioClip[] rustleSounds;
    [Range(0f, 1f)] [SerializeField] private float rustleVolume = 0.6f;
    [Tooltip("Abstand zwischen zwei Raschel-Geraeuschen beim Laufen (Sekunden)")]
    [SerializeField] private float rustleInterval = 0.3f;
    [Tooltip("Erst ab dieser Geschwindigkeit raschelt es (Einheiten pro Sekunde), Stehen ist leise")]
    [SerializeField] private float minMoveSpeed = 0.5f;

    /// <summary>True, solange der Spieler in irgendeinem Gras steht (z.B. fuer spaetere Gegner-Logik).</summary>
    public static bool PlayerInGrass { get; private set; }

    private Transform player;
    private int contacts;          // mehrere Gras-Collider gleichzeitig moeglich
    private float alpha = 1f;

    private AudioSource rustleSource;
    private Vector3 lastPos;
    private float rustleTimer;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        player = other.transform;
        contacts++;
        PlayerInGrass = true;

        if (contacts == 1)
        {
            lastPos = player.position;
            PlayRustle();                  // beim Reinlaufen sofort einmal
            rustleTimer = rustleInterval;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        contacts = Mathf.Max(0, contacts - 1);
        if (contacts == 0) PlayerInGrass = false;
    }

    private void LateUpdate()
    {
        if (player == null) return;

        UpdateRustle();

        float target = contacts > 0 ? hiddenAlpha : 1f;
        if (contacts == 0 && Mathf.Approximately(alpha, 1f)) return;   // fertig eingeblendet -> nichts mehr anfassen

        alpha = Mathf.MoveTowards(alpha, target, fadeSpeed * Time.deltaTime);
        ApplyAlpha(alpha);
    }

    // ── Rascheln ──────────────────────────────────────────

    private void UpdateRustle()
    {
        if (contacts == 0) return;

        float speed = Vector2.Distance(player.position, lastPos) / Mathf.Max(Time.deltaTime, 0.0001f);
        lastPos = player.position;
        rustleTimer -= Time.deltaTime;

        if (speed >= minMoveSpeed && rustleTimer <= 0f)
        {
            PlayRustle();
            rustleTimer = rustleInterval * Random.Range(0.85f, 1.15f);
        }
    }

    private void PlayRustle()
    {
        if (rustleSounds == null || rustleSounds.Length == 0) return;

        AudioClip clip = rustleSounds[Random.Range(0, rustleSounds.Length)];
        if (clip == null) return;

        if (rustleSource == null)
        {
            rustleSource = gameObject.AddComponent<AudioSource>();
            rustleSource.playOnAwake = false;
            rustleSource.spatialBlend = 0f;   // 2D, gleich laut wie die anderen Spieler-Sounds
        }
        rustleSource.pitch = Random.Range(0.9f, 1.12f);
        rustleSource.PlayOneShot(clip, rustleVolume);
    }

    // ── Durchsichtigkeit ──────────────────────────────────

    private void ApplyAlpha(float a)
    {
        if (player == null) return;
        // Alle Sprites am Spieler (auch eine gehaltene Waffe), Farbe bleibt, nur Alpha aendert sich
        foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>())
        {
            Color c = sr.color;
            c.a = a;
            sr.color = c;
        }
    }

    // Szenenwechsel/Objekt aus, waehrend der Spieler im Gras steht -> wieder voll sichtbar
    private void OnDisable()
    {
        if (contacts > 0) PlayerInGrass = false;
        contacts = 0;
        alpha = 1f;
        ApplyAlpha(1f);
    }
}