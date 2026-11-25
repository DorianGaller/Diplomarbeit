using UnityEngine;

/// <summary>
/// Kommt auf die Gras-Tilemap (Tilemap Collider 2D mit Is Trigger).
/// Steht der Spieler im Gras, wird er halb durchsichtig (weich ein-/ausgeblendet).
/// Setzt die Durchsichtigkeit jedes Frame neu, damit z.B. das rote Aufblitzen beim Treffer sie nicht zuruecksetzt.
/// </summary>
public class GrassHide : MonoBehaviour
{
    [Tooltip("Durchsichtigkeit im Gras (1 = normal, 0 = unsichtbar)")]
    [Range(0f, 1f)] [SerializeField] private float hiddenAlpha = 0.5f;
    [Tooltip("Wie schnell ein-/ausgeblendet wird (Alpha pro Sekunde)")]
    [SerializeField] private float fadeSpeed = 4f;

    /// <summary>True, solange der Spieler in irgendeinem Gras steht (z.B. fuer spaetere Gegner-Logik).</summary>
    public static bool PlayerInGrass { get; private set; }

    private Transform player;
    private int contacts;          // mehrere Gras-Collider gleichzeitig moeglich
    private float alpha = 1f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        player = other.transform;
        contacts++;
        PlayerInGrass = true;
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

        float target = contacts > 0 ? hiddenAlpha : 1f;
        if (contacts == 0 && Mathf.Approximately(alpha, 1f)) return;   // fertig eingeblendet -> nichts mehr anfassen

        alpha = Mathf.MoveTowards(alpha, target, fadeSpeed * Time.deltaTime);
        ApplyAlpha(alpha);
    }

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