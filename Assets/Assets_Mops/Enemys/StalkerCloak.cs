using UnityEngine;

/// <summary>
/// Tarnung vom Stalker: fast durchsichtig, solange er schleicht.
/// Sichtbar wird er kurz vor dem Angriff (Spieler nah), nach einem Treffer und neben Leuchtpilzen (GlowMushroom).
/// Laufen und Angreifen machen weiter EnemyFollow und EnemyMeleeAttack.
/// Script ausgeschaltet = ganz sichtbar (z.B. als Vorfuehr-Gegner im EnemyIntroRoom).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class StalkerCloak : MonoBehaviour
{
    [Header("Tarnung")]
    [Tooltip("Sichtbarkeit beim Schleichen. 0 = ganz unsichtbar, 1 = normal")]
    [Range(0f, 1f)][SerializeField] private float hiddenAlpha = 0.12f;
    [Tooltip("So stark schimmert er dabei")]
    [Range(0f, 0.3f)][SerializeField] private float shimmer = 0.05f;
    [SerializeField] private float shimmerSpeed = 5f;
    [Tooltip("Dauer vom Ein- und Ausblenden (Sekunden)")]
    [SerializeField] private float fadeTime = 0.2f;

    [Header("Wann sichtbar")]
    [Tooltip("Ab diesem Abstand zum Spieler. Etwas groesser als Attack Range, damit man reagieren kann")]
    [SerializeField] private float revealDistance = 3.4f;
    [Tooltip("So lange sichtbar nach einem Treffer (Sekunden)")]
    [SerializeField] private float hitRevealTime = 1.5f;

    [Header("Sound (optional)")]
    [SerializeField] private AudioClip clickSound;
    [Range(0f, 1f)][SerializeField] private float clickVolume = 0.7f;
    [Tooltip("Zeit zwischen zwei Klickern beim Schleichen (zufaellig zwischen X und Y)")]
    [SerializeField] private Vector2 clickInterval = new Vector2(3f, 5f);

    [Header("Tod (optional)")]
    [Tooltip("stalker_death_0 bis stalker_death_3")]
    [SerializeField] private Sprite[] deathFrames;
    [SerializeField] private float deathFrameTime = 0.09f;

    private SpriteRenderer sr;
    private EnemyLife life;
    private Canvas healthBar;
    private Transform player;
    private float alpha = 1f;
    private float revealedUntil;
    private float nextClick;
    private bool wasNear;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        life = GetComponent<EnemyLife>();
        if (life != null && life.healthFill != null)
            healthBar = life.healthFill.GetComponentInParent<Canvas>(true);
        if (life != null) life.OnDeath += SpawnDeathEffect;   // auch wenn die Tarnung gerade aus ist
    }

    private void OnEnable()
    {
        if (life != null) life.OnDamaged += OnHit;
        nextClick = Time.time + Random.Range(clickInterval.x, clickInterval.y);
    }

    private void OnDisable()
    {
        if (life != null) life.OnDamaged -= OnHit;
        SetAlpha(1f);
    }

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    private void OnHit(int damage) => revealedUntil = Time.time + hitRevealTime;

    private void Update()
    {
        bool near = player != null && Vector2.Distance(transform.position, player.position) <= revealDistance;
        bool visible = near || Time.time < revealedUntil || GlowMushroom.IsLit(transform.position);

        float target = visible
            ? 1f
            : Mathf.Clamp01(hiddenAlpha + Mathf.Sin(Time.time * shimmerSpeed) * shimmer);
        SetAlpha(Mathf.MoveTowards(alpha, target, Time.deltaTime / Mathf.Max(0.01f, fadeTime)));

        // Klicken: als Warnung, wenn er nah kommt, und ab und zu beim Schleichen
        if ((near && !wasNear) || (!visible && Time.time >= nextClick))
        {
            EnemySound.Play(this, clickSound, clickVolume);
            nextClick = Time.time + Random.Range(clickInterval.x, clickInterval.y);
        }
        wasNear = near;
    }

    private void SetAlpha(float a)
    {
        alpha = a;
        if (sr != null)
        {
            Color c = sr.color;
            c.a = a;
            sr.color = c;
        }
        if (healthBar != null) healthBar.enabled = a > 0.5f;   // Lebensbalken wuerde ihn verraten
    }

    private void SpawnDeathEffect()
    {
        if (deathFrames == null || deathFrames.Length == 0) return;

        GameObject go = new GameObject("StalkerDeath");
        go.transform.position = transform.position;
        go.transform.localScale = transform.localScale;   // gleiche Blickrichtung
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sortingLayerID = sr.sortingLayerID;
        r.sortingOrder = sr.sortingOrder - 1;
        go.AddComponent<StalkerDeathEffect>().Play(r, deathFrames, deathFrameTime);
    }
}

/// <summary>Spielt die Todes-Bilder ab und loescht sich danach. Wird nur von StalkerCloak erzeugt.</summary>
public class StalkerDeathEffect : MonoBehaviour
{
    private SpriteRenderer sr;
    private Sprite[] frames;
    private float frameTime;
    private float age;

    public void Play(SpriteRenderer target, Sprite[] sprites, float timePerFrame)
    {
        sr = target;
        frames = sprites;
        frameTime = Mathf.Max(0.01f, timePerFrame);
        sr.sprite = frames[0];
    }

    private void Update()
    {
        if (frames == null) return;

        age += Time.deltaTime;
        int i = (int)(age / frameTime);
        if (i >= frames.Length) Destroy(gameObject);
        else sr.sprite = frames[i];
    }
}