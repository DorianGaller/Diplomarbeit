using UnityEngine;

/// <summary>
/// Pruner-Drohne (Stock 3): fliegt ueber Hecken und Waende, kreist um den Spieler
/// und stoesst nach kurzem Ausholen (Visier rot) im Sturzflug zu.
/// Braucht: EnemyLife, Animator (Parameter "Charging" Bool, "Dive" Trigger),
/// Rigidbody2D Kinematic + Collider mit Is Trigger, damit Waende sie nicht aufhalten.
/// </summary>
[RequireComponent(typeof(EnemyLife))]
public class PrunerDrone : MonoBehaviour
{
    [Header("Fliegen")]
    public float flySpeed = 3.5f;
    [Tooltip("Abstand, in dem sie um den Spieler kreist")]
    public float orbitRadius = 3.5f;
    [Tooltip("Grad pro Sekunde beim Kreisen")]
    public float orbitSpeed = 70f;

    [Header("Sturzflug")]
    [Tooltip("Zufaellige Pause zwischen zwei Sturzfluegen (min, max)")]
    public Vector2 diveCooldown = new Vector2(2f, 3.5f);
    [Tooltip("Ausholen vor dem Sturzflug – Zeit zum Ausweichen")]
    public float chargeTime = 0.5f;
    public float diveSpeed = 12f;
    [Tooltip("So weit fliegt sie ueber den Zielpunkt hinaus")]
    public float overshoot = 1.5f;
    public int damage = 12;
    public float hitRadius = 0.7f;
    public float recoverTime = 0.4f;

    [Header("Sound (optional)")]
    public AudioClip chargeSound;
    public AudioClip diveSound;
    [Range(0f, 1f)] public float volume = 0.7f;

    private enum State { Approach, Orbit, Charge, Dive, Recover }
    private State state = State.Approach;

    private Transform player;
    private Animator animator;
    private float timer;
    private float nextDive;
    private float orbitAngle;
    private int orbitDir = 1;
    private Vector3 diveTarget;
    private bool hasHit;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        animator = GetComponent<Animator>();
        orbitDir = Random.value < 0.5f ? 1 : -1;
        nextDive = Random.Range(diveCooldown.x, diveCooldown.y);
    }

    void Update()
    {
        if (player == null) return;
        timer += Time.deltaTime;

        switch (state)
        {
            case State.Approach: Approach(); break;
            case State.Orbit: Orbit(); break;
            case State.Charge: Charge(); break;
            case State.Dive: Dive(); break;
            case State.Recover: Recover(); break;
        }
    }

    // ── Zustaende ─────────────────────────────────────────

    private void Approach()
    {
        Vector2 fromPlayer = transform.position - player.position;
        if (fromPlayer.sqrMagnitude < 0.01f) fromPlayer = Vector2.right;

        Vector3 target = player.position + (Vector3)(fromPlayer.normalized * orbitRadius);
        MoveTo(target, flySpeed);
        Face(player.position.x - transform.position.x);

        if (fromPlayer.magnitude <= orbitRadius + 0.5f)
        {
            orbitAngle = Mathf.Atan2(fromPlayer.y, fromPlayer.x) * Mathf.Rad2Deg;
            state = State.Orbit;
        }
    }

    private void Orbit()
    {
        orbitAngle += orbitSpeed * orbitDir * Time.deltaTime;
        float rad = orbitAngle * Mathf.Deg2Rad;
        Vector3 target = player.position + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * orbitRadius;
        MoveTo(target, flySpeed * 1.2f);
        Face(player.position.x - transform.position.x);

        // Spieler zu weit weg -> wieder hinfliegen
        if (Vector2.Distance(transform.position, player.position) > orbitRadius * 2f)
            state = State.Approach;

        nextDive -= Time.deltaTime;
        if (nextDive <= 0f)
        {
            state = State.Charge;
            timer = 0f;
            SetBool("Charging", true);
            EnemySound.Play(this, chargeSound, volume);
        }
    }

    private void Charge()
    {
        Face(player.position.x - transform.position.x);
        if (timer < chargeTime) return;

        Vector3 dir = (player.position - transform.position).normalized;
        diveTarget = player.position + dir * overshoot;
        diveTarget.z = transform.position.z;
        hasHit = false;

        SetBool("Charging", false);
        SetTrigger("Dive");
        EnemySound.Play(this, diveSound, volume);
        state = State.Dive;
        timer = 0f;
    }

    private void Dive()
    {
        Face(diveTarget.x - transform.position.x);
        transform.position = Vector3.MoveTowards(transform.position, diveTarget, diveSpeed * Time.deltaTime);

        if (!hasHit && Vector2.Distance(transform.position, player.position) <= hitRadius)
        {
            hasHit = true;
            PlayerLife life = player.GetComponent<PlayerLife>();
            if (life != null) life.TakeDamage(damage);
        }

        if ((transform.position - diveTarget).sqrMagnitude < 0.01f || timer > 1.5f)
        {
            state = State.Recover;
            timer = 0f;
        }
    }

    private void Recover()
    {
        // kurz in der Luft stehen bleiben, dann weiter kreisen
        if (timer < recoverTime) return;

        Vector2 fromPlayer = transform.position - player.position;
        orbitAngle = Mathf.Atan2(fromPlayer.y, fromPlayer.x) * Mathf.Rad2Deg;
        if (Random.value < 0.4f) orbitDir = -orbitDir;
        nextDive = Random.Range(diveCooldown.x, diveCooldown.y);
        state = State.Approach;
    }

    // ── Helfer ────────────────────────────────────────────

    private void MoveTo(Vector3 target, float speed)
    {
        target.z = transform.position.z;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }

    // Wie die anderen Gegner: nach rechts = positive Scale, nach links = negative
    private void Face(float dx)
    {
        if (Mathf.Abs(dx) < 0.05f) return;
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * (dx < 0 ? -1 : 1);
        transform.localScale = s;
    }

    private void SetBool(string name, bool value)
    {
        if (HasParameter(name, AnimatorControllerParameterType.Bool)) animator.SetBool(name, value);
    }

    private void SetTrigger(string name)
    {
        if (HasParameter(name, AnimatorControllerParameterType.Trigger)) animator.SetTrigger(name);
    }

    private bool HasParameter(string name, AnimatorControllerParameterType type)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return false;
        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.name == name && p.type == type) return true;
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}