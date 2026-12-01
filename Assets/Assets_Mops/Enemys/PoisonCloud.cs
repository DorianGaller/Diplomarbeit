using UnityEngine;

/// <summary>
/// Giftwolke: Schaden ueber Zeit, solange der Spieler drin steht. Verschwindet nach lifeTime.
/// Braucht einen Collider2D (wird automatisch zum Trigger) und einen SpriteRenderer.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PoisonCloud : MonoBehaviour
{
    /// <summary>Fuer spaeter (z.B. Filtermaske): true = Wolken machen keinen Schaden.</summary>
    public static bool PlayerImmune;

    [Header("Schaden")]
    public int damagePerTick = 4;
    public float tickInterval = 0.5f;

    [Header("Dauer")]
    public float lifeTime = 3f;
    public float fadeIn = 0.2f;
    public float fadeOut = 0.6f;

    [Header("Animation (optional)")]
    [Tooltip("Die 3 Frames aus Poison_Cloud_Animation_v1")]
    public Sprite[] frames;
    public float frameRate = 6f;

    private SpriteRenderer sr;
    private PlayerLife inside;
    private float age;
    private float tick;
    private float baseAlpha = 1f;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseAlpha = sr.color.a;
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerLife life = other.GetComponentInParent<PlayerLife>();
        if (life != null) inside = life;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        PlayerLife life = other.GetComponentInParent<PlayerLife>();
        if (life != null && life == inside) inside = null;
    }

    void Update()
    {
        age += Time.deltaTime;

        if (sr != null)
        {
            if (frames != null && frames.Length > 0)
                sr.sprite = frames[(int)(age * frameRate) % frames.Length];

            float a = 1f;
            if (age < fadeIn) a = age / fadeIn;
            else if (age > lifeTime - fadeOut) a = Mathf.Clamp01((lifeTime - age) / fadeOut);
            Color c = sr.color;
            c.a = baseAlpha * a;
            sr.color = c;
        }

        if (inside != null && !PlayerImmune && !PlayerGearEffects.IsPoisonImmune(inside))
        {
            tick += Time.deltaTime;
            if (tick >= tickInterval)
            {
                tick = 0f;
                inside.TakeDamage(damagePerTick);
            }
        }

        if (age >= lifeTime)
            Destroy(gameObject);
    }
}