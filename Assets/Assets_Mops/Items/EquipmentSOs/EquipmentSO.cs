using UnityEngine;

[CreateAssetMenu]
public class EquipmentSO : ScriptableObject
{
    public string itemName;
    public int attack, defense, agility, health, weight;   // NEU: weight

    [Header("Main Hand Anzeige")]
    [Tooltip("Groesse des Items in der Hand (1 = normal, 0.5 = halb so gross, 2 = doppelt so gross)")]
    [Min(0.01f)] public float heldScale = 1f;
    [Header("Schutz gegen Hacker")]
    [Tooltip("1 = keine Wirkung, 0.5 = Hack dauert halb so lang, 0 = immun (z.B. Firewall-Modul)")]
    [Range(0f, 1f)] public float hackDurationMultiplier = 1f;


    [Header("Sky Garden (Stock 3)")]
    [Tooltip("Sporen- und Giftwolken machen keinen Schaden (z.B. Filtermaske)")]
    public bool poisonImmune;
    [Tooltip("Heilt so viele HP pro Tick, nur ausserhalb vom Kampf. 0 = aus (z.B. Bio-Gel-Implantat)")]
    public int regenAmount;
    [Tooltip("Sekunden zwischen zwei Heil-Ticks")]
    [Min(0.1f)] public float regenInterval = 3f;

    [SerializeField]
    private Sprite itemSprite;

    public void PreviewEquipment()
    {
        GameObject.Find("StatManager").GetComponent<PlayerStats>().
            PreviewStats(attack, defense, agility, health, weight, itemSprite);   // NEU
    }


    public void EquipItem()
    {
        PlayerStats playerStats = GameObject.Find("StatManager").GetComponent<PlayerStats>();
        playerStats.attack += attack;
        playerStats.defense += defense;
        playerStats.agility += agility;
        playerStats.health += health;
        playerStats.weight += weight;   // NEU

        if (hackDurationMultiplier < 1f)
            SetHackProtection(hackDurationMultiplier);


        ApplyGearEffects(true);

        playerStats.UpdateEquipmentStats();
    }

    public void UnequipItem()
    {
        PlayerStats playerStats = GameObject.Find("StatManager").GetComponent<PlayerStats>();
        playerStats.attack -= attack;
        playerStats.defense -= defense;
        playerStats.agility -= agility;
        playerStats.health -= health;
        playerStats.weight -= weight;   // NEU
        if (hackDurationMultiplier < 1f)
            SetHackProtection(1f);

        ApplyGearEffects(false);

        playerStats.UpdateEquipmentStats();
    }

    // Filtermaske / Bio-Gel-Implantat an- bzw. ausschalten
    private void ApplyGearEffects(bool equip)
    {
        if (!poisonImmune && regenAmount <= 0) return;

        PlayerGearEffects gear = PlayerGearEffects.Get();
        if (gear == null) return;

        if (poisonImmune)
            gear.poisonImmune = equip;

        if (regenAmount > 0)
        {
            gear.regenAmount = equip ? regenAmount : 0;
            gear.regenInterval = regenInterval;
        }
    }


    private static void SetHackProtection(float multiplier)
    {
        GameObject player = GameObject.FindWithTag("Player");
        PlayerControlHack hack = player != null ? player.GetComponentInChildren<PlayerControlHack>() : null;
        if (hack != null) hack.hackDurationMultiplier = multiplier;
    }
}