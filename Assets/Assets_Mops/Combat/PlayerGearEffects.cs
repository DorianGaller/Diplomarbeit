using UnityEngine;

/// <summary>
/// Sonder-Effekte von Ausruestung, die nicht ueber normale Stats laufen (Sky Garden, Stock 3).
/// - Filtermaske:        poisonImmune   -> Sporen-/Giftwolken machen keinen Schaden
/// - Bio-Gel-Implantat:  regenAmount    -> heilt langsam, aber nur ausserhalb vom Kampf
///
/// Muss NICHT von Hand auf den Spieler gelegt werden: EquipmentSO.EquipItem() haengt es
/// bei Bedarf selbst an den Spieler (Get()). Da der Spieler in jeder Szene neu ist,
/// startet das Script pro Szene frisch und wird beim Laden des Spielstands wieder gesetzt.
/// </summary>
[RequireComponent(typeof(PlayerLife))]
public class PlayerGearEffects : MonoBehaviour
{
    [Header("Filtermaske")]
    public bool poisonImmune;

    [Header("Bio-Gel-Implantat")]
    [Tooltip("HP pro Heil-Tick. 0 = keine Heilung")]
    public int regenAmount;
    [Tooltip("Sekunden zwischen zwei Heil-Ticks")]
    public float regenInterval = 3f;
    [Tooltip("So lange darf man keinen Schaden bekommen haben, bevor geheilt wird")]
    public float outOfCombatDelay = 5f;
    [Tooltip("Lebt ein Gegner in diesem Umkreis, gilt man als im Kampf")]
    public float enemyCheckRadius = 8f;

    private PlayerLife life;
    private int lastHP;
    private float sinceDamage;
    private float regenTimer;
    private float enemyCheckTimer;
    private bool enemyNearby;

    /// <summary>Holt das Script vom Spieler und haengt es an, falls es noch fehlt.</summary>
    public static PlayerGearEffects Get()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return null;

        PlayerGearEffects gear = player.GetComponent<PlayerGearEffects>();
        if (gear == null) gear = player.AddComponent<PlayerGearEffects>();
        return gear;
    }

    /// <summary>Fuer PoisonCloud: traegt dieser Spieler gerade eine Filtermaske?</summary>
    public static bool IsPoisonImmune(Component player)
    {
        if (player == null) return false;
        PlayerGearEffects gear = player.GetComponent<PlayerGearEffects>();
        return gear != null && gear.poisonImmune;
    }

    private void Awake()
    {
        life = GetComponent<PlayerLife>();
    }

    private void OnEnable()
    {
        regenTimer = 0f;
        sinceDamage = 0f;
        if (life != null) lastHP = life.CurrentHP;
    }

    private void Update()
    {
        if (life == null || regenAmount <= 0) return;

        int hp = life.CurrentHP;
        if (hp < lastHP) sinceDamage = 0f;          // gerade getroffen -> Kampf
        else sinceDamage += Time.deltaTime;
        lastHP = hp;

        // Gegner in der Naehe nur 2x pro Sekunde suchen (spart Leistung)
        enemyCheckTimer -= Time.deltaTime;
        if (enemyCheckTimer <= 0f)
        {
            enemyCheckTimer = 0.5f;
            enemyNearby = EnemyInRange();
        }

        bool inCombat = sinceDamage < outOfCombatDelay || enemyNearby;
        if (inCombat || hp <= 0 || hp >= life.maxHP)
        {
            regenTimer = 0f;
            return;
        }

        regenTimer += Time.deltaTime;
        if (regenTimer >= regenInterval)
        {
            regenTimer -= regenInterval;
            life.Heal(regenAmount);
            lastHP = life.CurrentHP;                   // Heilen ist kein Schaden
        }
    }

    private bool EnemyInRange()
    {
        float r2 = enemyCheckRadius * enemyCheckRadius;
        foreach (EnemyLife enemy in FindObjectsByType<EnemyLife>())
            if (enemy != null && enemy.isActiveAndEnabled &&
                ((Vector2)(enemy.transform.position - transform.position)).sqrMagnitude <= r2)
                return true;
        return false;
    }
}