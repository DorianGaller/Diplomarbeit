using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Riesige Bluete: trifft sie der UV-Strahl, oeffnet sie sich und die Keycard darin wird sichtbar.
/// Braucht einen Collider2D (Trigger reicht), damit der Strahl weiss, welche Kacheln zur Bluete gehoeren.
/// Bleibt nach Speichern/Laden offen.
/// </summary>
public class UVBlossom : MonoBehaviour
{
    [Header("Aussehen")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite closedSprite;   // bluete_zu
    [SerializeField] private Sprite halfSprite;     // bluete_halb
    [SerializeField] private Sprite openSprite;     // bluete_offen
    [SerializeField] private float openTime = 0.6f;

    [Header("Inhalt")]
    [Tooltip("Keycard-Pickup (Item 'Key'), ist aus, bis die Bluete offen ist")]
    [SerializeField] private GameObject keycard;

    [Header("Sound / Event (optional)")]
    [SerializeField] private AudioClip openSound;
    [Range(0f, 1f)] [SerializeField] private float volume = 0.9f;
    [SerializeField] private UnityEvent onOpened;

    public bool IsOpen { get; private set; }

    private Collider2D area;
    private string saveId;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        area = GetComponent<Collider2D>();
        saveId = SaveSystem.GetObjectId(gameObject);

        bool open = SaveSystem.IsCleared(saveId);
        IsOpen = open;
        MirrorTile.Locked = open;
        SetSprite(open ? openSprite : closedSprite);
        if (keycard != null) keycard.SetActive(open);
    }

    /// <summary>Liegt dieser Punkt (Kachelmitte) auf der Bluete?</summary>
    public bool Covers(Vector3 point)
    {
        if (area != null) return area.OverlapPoint(point);
        return spriteRenderer != null && spriteRenderer.bounds.Contains(new Vector3(point.x, point.y, spriteRenderer.bounds.center.z));
    }

    public void OnLightHit()
    {
        if (IsOpen) return;
        IsOpen = true;
        MirrorTile.Locked = true;
        SaveSystem.MarkCleared(saveId);
        StartCoroutine(OpenRoutine());
    }

    private IEnumerator OpenRoutine()
    {
        EnemySound.Play(this, openSound, volume);
        SetSprite(halfSprite);
        yield return new WaitForSeconds(openTime * 0.5f);
        SetSprite(openSprite);

        // kleines Aufploppen
        Vector3 baseScale = transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, openTime * 0.5f))
        {
            transform.localScale = baseScale * (1f + Mathf.Sin(t * Mathf.PI) * 0.08f);
            yield return null;
        }
        transform.localScale = baseScale;

        if (keycard != null) keycard.SetActive(true);
        onOpened?.Invoke();
    }

    private void SetSprite(Sprite s)
    {
        if (spriteRenderer != null && s != null) spriteRenderer.sprite = s;
    }

    private void OnDestroy()
    {
        MirrorTile.Locked = false;   // naechste Szene: Spiegel wieder frei
    }
}