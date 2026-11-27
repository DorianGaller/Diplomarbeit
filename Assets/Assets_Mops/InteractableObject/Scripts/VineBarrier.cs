using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Dicke Ranken, die den Weg versperren (Sky Garden, Stock 3).
/// Schere in der Main Hand + Linksklick auf die Ranken -> mehrere Schnitte, dann verschwinden sie.
/// Wackeln + Blaetter bei jedem Schnitt, danach Ausblenden. Bleibt nach Speichern/Laden weg.
/// Aufbau wie WireInteraction (gleiche Hinweis-Objekte, gleiche Main-Hand-Suche).
/// </summary>
public class VineBarrier : MonoBehaviour
{
    [Header("Schneiden")]
    [SerializeField] private string requiredItemName = "Scissors";
    [SerializeField] private float interactionRange = 2.5f;
    [Tooltip("So oft muss geschnitten werden, bis die Ranken weg sind")]
    [SerializeField] private int cutsNeeded = 3;
    [Tooltip("Mindestzeit zwischen zwei Schnitten (Sekunden)")]
    [SerializeField] private float cutCooldown = 0.25f;

    [Header("Aussehen")]
    [Tooltip("Optional: Sprite pro Schnitt-Stufe (Element 0 = nach dem 1. Schnitt usw.). Leer = Sprite bleibt gleich")]
    [SerializeField] private Sprite[] stageSprites;
    [Tooltip("Optional: dieser SpriteRenderer bekommt die Stufen-Sprites. Leer = der erste im Objekt")]
    [SerializeField] private SpriteRenderer stageRenderer;
    [SerializeField] private float shakeStrength = 0.06f;
    [SerializeField] private float shakeTime = 0.15f;
    [SerializeField] private float fadeTime = 0.4f;
    [Tooltip("Optional: Partikel (Blaetter) bei jedem Schnitt")]
    [SerializeField] private ParticleSystem leafParticles;

    [Header("Hinweise (wie bei WireInteraction)")]
    [Tooltip("Erscheint in der Naehe mit Schere in der Hand, z.B. 'Linksklick: Ranken schneiden'")]
    [SerializeField] private GameObject interactionHint;
    [Tooltip("Erscheint in der Naehe ohne Schere, z.B. 'Du brauchst eine Schere'")]
    [SerializeField] private GameObject noToolHint;

    [Header("Sound (optional)")]
    [SerializeField] private AudioClip cutSound;
    [SerializeField] private AudioClip clearedSound;
    [Range(0f, 1f)][SerializeField] private float volume = 0.8f;

    [Header("Wenn weg (optional)")]
    [Tooltip("Z.B. Ryan-Anruf, Kamerafahrt oder ein Tor oeffnen")]
    [SerializeField] private UnityEvent onCleared;

    [Header("Main Hand (leer = wird automatisch gesucht)")]
    [SerializeField] private EquippedSlot mainHandSlot;

    private string saveId;
    private int cuts;
    private float lastCutTime = -10f;
    private bool cleared;
    private Transform player;
    private Camera cam;
    private Collider2D[] colliders;
    private SpriteRenderer[] renderers;
    private Vector3[] restPositions;

    private void Awake()
    {
        // Spielstand ist beim Laden der Szene schon da -> schon geschnitten? Dann gleich weg
        saveId = SaveSystem.GetObjectId(gameObject);
        if (SaveSystem.IsCleared(saveId))
        {
            cleared = true;
            gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        colliders = GetComponentsInChildren<Collider2D>(true);
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        restPositions = new Vector3[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            restPositions[i] = renderers[i].transform.localPosition;
        if (stageRenderer == null && renderers.Length > 0)
            stageRenderer = renderers[0];

        if (interactionHint != null) interactionHint.SetActive(false);
        if (noToolHint != null) noToolHint.SetActive(false);

        StartCoroutine(InitNextFrame());
    }

    // Einen Frame warten, bis DontDestroy-Duplikate vom Spieler weg sind
    private IEnumerator InitNextFrame()
    {
        yield return null;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
        else Debug.LogError("VineBarrier: Kein GameObject mit Tag 'Player' gefunden!");

        if (mainHandSlot == null)
            mainHandSlot = FindMainHandSlot();
    }

    private void Update()
    {
        if (cleared || player == null) return;

        bool inRange = Vector2.Distance(ClosestPoint(player.position), player.position) <= interactionRange;
        bool hasTool = HasRequiredItem();

        if (interactionHint != null) interactionHint.SetActive(inRange && hasTool);
        if (noToolHint != null) noToolHint.SetActive(inRange && !hasTool);

        if (inRange && hasTool && Input.GetMouseButtonDown(0) && IsMouseOver()
            && Time.time - lastCutTime >= cutCooldown)
            Cut();
    }

    private void Cut()
    {
        lastCutTime = Time.time;
        cuts++;

        EnemySound.Play(this, cutSound, volume);
        if (leafParticles != null) leafParticles.Emit(30);

        if (cuts >= cutsNeeded)
        {
            StartCoroutine(ClearRoutine());
            return;
        }

        int stage = cuts - 1;
        if (stageRenderer != null && stageSprites != null && stage < stageSprites.Length && stageSprites[stage] != null)
            stageRenderer.sprite = stageSprites[stage];

        StopCoroutine(nameof(Shake));
        StartCoroutine(nameof(Shake));
    }

    private IEnumerator Shake()
    {
        for (float t = 0f; t < shakeTime; t += Time.deltaTime)
        {
            float s = shakeStrength * (1f - t / shakeTime);
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null)
                    renderers[i].transform.localPosition = restPositions[i] + (Vector3)(Random.insideUnitCircle * s);
            yield return null;
        }
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].transform.localPosition = restPositions[i];
    }

    private IEnumerator ClearRoutine()
    {
        cleared = true;
        SaveSystem.MarkCleared(saveId);

        if (interactionHint != null) interactionHint.SetActive(false);
        if (noToolHint != null) noToolHint.SetActive(false);

        foreach (Collider2D c in colliders)
            if (c != null) c.enabled = false;   // Weg sofort frei

        EnemySound.Play(this, clearedSound, volume);
        onCleared?.Invoke();
        if (leafParticles != null) leafParticles.Emit(50);

        Color[] start = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) start[i] = renderers[i].color;

        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            float k = 1f - t / fadeTime;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = start[i];
                c.a = start[i].a * k;
                renderers[i].color = c;
                renderers[i].transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k);
            }
            yield return null;
        }

        // Partikel sollen noch fertig fliegen -> nur unsichtbar machen statt sofort zerstoeren
        foreach (SpriteRenderer r in renderers)
            if (r != null) r.enabled = false;
        Destroy(gameObject, leafParticles != null ? 2f : 0f);
    }

    // ── Hilfen ────────────────────────────────────────────

    /// <summary>Naechster Punkt der Ranken zum Spieler (bei breiten Ranken zaehlt der Rand, nicht die Mitte).</summary>
    private Vector2 ClosestPoint(Vector2 pos)
    {
        Vector2 best = transform.position;
        float bestDist = float.MaxValue;
        foreach (Collider2D c in colliders)
        {
            if (c == null || !c.enabled) continue;
            Vector2 p = c.ClosestPoint(pos);
            float d = (p - pos).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = p; }
        }
        return best;
    }

    private bool IsMouseOver()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return false;

        Vector2 mouse = cam.ScreenToWorldPoint(Input.mousePosition);

        foreach (Collider2D c in colliders)
            if (c != null && c.enabled && c.OverlapPoint(mouse))
                return true;

        foreach (SpriteRenderer r in renderers)
            if (r != null && r.bounds.Contains(new Vector3(mouse.x, mouse.y, r.bounds.center.z)))
                return true;

        return false;
    }

    private bool HasRequiredItem()
    {
        if (mainHandSlot == null) return false;

        var field = typeof(EquippedSlot).GetField(
            "itemName",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        return field != null && (field.GetValue(mainHandSlot) as string) == requiredItemName;
    }

    private static EquippedSlot FindMainHandSlot()
    {
        EquippedSlot[] allSlots = FindObjectsByType<EquippedSlot>(FindObjectsInactive.Include);

        var itemTypeField = typeof(EquippedSlot).GetField(
            "itemType",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        foreach (EquippedSlot slot in allSlots)
            if (itemTypeField != null && itemTypeField.GetValue(slot) is ItemType type && type == ItemType.mainHand)
                return slot;

        Debug.LogError("VineBarrier: MainHand EquippedSlot nicht gefunden! Bitte im Inspector zuweisen.");
        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.3f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}