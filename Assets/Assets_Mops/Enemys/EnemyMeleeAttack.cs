using System.Collections;
using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour
{
    public Transform player;

    [Header("Attack Settings")]
    public float attackRange = 1.2f;   // wie nah der Gegner sein muss um zuzuschlagen
    public int damage = 15;
    public float attackInterval = 1f;  // Zeit zwischen zwei Treffern
    private float attackTimer;

    [Header("Animation")]
    [Tooltip("Zeit vom Start der Animation bis zum Treffer-Frame. Gaertner 0.33. 0 = Schaden sofort")]
    public float hitDelay = 0.33f;
    [Tooltip("Beim Treffer darf der Spieler so viel weiter weg sein als Attack Range")]
    public float hitRangeTolerance = 0.4f;

    [Header("Sound")]
    public AudioClip attackSound;
    [Range(0f, 1f)] public float attackVolume = 0.7f;

    private EnemyAnimator enemyAnimator;
    private bool attacking;

    void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player").transform;

        enemyAnimator = GetComponent<EnemyAnimator>();
    }

    void Update()
    {
        if (player == null || attacking) return;

        attackTimer += Time.deltaTime;

        if (attackTimer >= attackInterval)
        {
            float distance = Vector2.Distance(transform.position, player.position);

            if (distance <= attackRange)
            {
                Attack();
                attackTimer = 0f;
            }
        }
    }

    private void Attack()
    {
        // Ohne Animation (oder hitDelay 0) wie bisher sofort treffen
        if (enemyAnimator == null || hitDelay <= 0f)
        {
            DealDamage();
            return;
        }

        enemyAnimator.TriggerAttack();
        StartCoroutine(HitAfterDelay());
    }

    private IEnumerator HitAfterDelay()
    {
        attacking = true;
        yield return new WaitForSeconds(hitDelay);

        // Spieler kann noch ausweichen, solange die Schere unterwegs ist
        if (player != null &&
            Vector2.Distance(transform.position, player.position) <= attackRange + hitRangeTolerance)
            DealDamage();

        attacking = false;
    }

    private void DealDamage()
    {
        EnemySound.Play(this, attackSound, attackVolume);
        PlayerLife playerLife = player.GetComponent<PlayerLife>();
        if (playerLife != null)
            playerLife.TakeDamage(damage);
    }

    void OnDisable()
    {
        attacking = false;
    }
}