using System.Collections;
using UnityEngine;

/// <summary>
/// Spore-Pod (Stock 3): sieht aus wie ein normaler Pflanzkuebel.
/// Kommt der Spieler nah, klappt er auf, schiesst Sporen-Kugeln (Giftwolke am Boden)
/// und klappt wieder zu. Zugeklappt ist er unverwundbar und der Lebensbalken versteckt.
/// Animator: "IsOpen" (Bool), "Shoot" (Trigger).
/// </summary>
[RequireComponent(typeof(EnemyLife))]
public class SporePod : MonoBehaviour
{
    [Header("Erkennen")]
    public float detectRange = 6f;
    [Tooltip("Layer, der die Sicht blockiert (Waende). Leer = sieht durch alles")]
    public LayerMask obstacleLayer;

    [Header("Schiessen")]
    public GameObject sporePrefab;
    [Tooltip("Startpunkt der Kugel (Maul). Leer = Mitte des Pods")]
    public Transform shootPoint;
    public int shotsPerOpen = 2;
    public float shotInterval = 0.9f;
    [Tooltip("Zeit vom Schuss-Trigger bis die Kugel rauskommt (Frame 2 der Schuss-Animation)")]
    public float shotDelay = 0.12f;

    [Header("Timing")]
    [Tooltip("Dauer der Aufklapp-Animation (4 Frames bei 12 fps)")]
    public float openTime = 0.35f;
    [Tooltip("Dauer der Zuklapp-Animation (3 Frames bei 12 fps)")]
    public float closeTime = 0.25f;
    [Tooltip("So lange bleibt er zu (und unverwundbar), bevor er wieder aufklappen kann")]
    public float hiddenCooldown = 2.5f;

    [Header("Tarnung")]
    [Tooltip("Lebensbalken (Canvas) – wird nur im offenen Zustand gezeigt")]
    public GameObject healthBar;

    [Header("Sound (optional)")]
    public AudioClip openSound;
    public AudioClip shootSound;
    [Range(0f, 1f)] public float volume = 0.7f;

    private EnemyLife life;
    private Animator animator;
    private Transform player;

    void Start()
    {
        life = GetComponent<EnemyLife>();
        animator = GetComponent<Animator>();

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        SetHidden(true);
        StartCoroutine(Loop());
    }

    private IEnumerator Loop()
    {
        while (true)
        {
            while (!PlayerVisible())
                yield return null;

            // Aufklappen
            SetBool("IsOpen", true);
            EnemySound.Play(this, openSound, volume);
            yield return new WaitForSeconds(openTime);
            SetHidden(false);

            // Schiessen
            for (int i = 0; i < shotsPerOpen; i++)
            {
                SetTrigger("Shoot");
                yield return new WaitForSeconds(shotDelay);
                Fire();
                yield return new WaitForSeconds(Mathf.Max(0f, shotInterval - shotDelay));
            }

            // Zuklappen
            SetBool("IsOpen", false);
            yield return new WaitForSeconds(closeTime);
            SetHidden(true);

            yield return new WaitForSeconds(hiddenCooldown);
        }
    }

    private void Fire()
    {
        if (sporePrefab == null || player == null) return;

        Vector3 from = shootPoint != null ? shootPoint.position : transform.position;
        GameObject spore = Instantiate(sporePrefab, from, Quaternion.identity);
        EnemySound.Play(this, shootSound, volume);

        SporeProjectile proj = spore.GetComponent<SporeProjectile>();
        if (proj != null) proj.Launch(player.position);
    }

    private void SetHidden(bool hidden)
    {
        life.invulnerable = hidden;
        if (healthBar != null) healthBar.SetActive(!hidden);
    }

    private bool PlayerVisible()
    {
        if (player == null) return false;

        float dist = Vector2.Distance(transform.position, player.position);
        if (dist > detectRange) return false;
        if (obstacleLayer.value == 0) return true;

        Vector2 dir = (player.position - transform.position) / Mathf.Max(dist, 0.001f);
        return !Physics2D.Raycast(transform.position, dir, dist, obstacleLayer);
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
        Gizmos.color = new Color(0.7f, 0.3f, 1f);
        Gizmos.DrawWireSphere(transform.position, detectRange);
    }
}