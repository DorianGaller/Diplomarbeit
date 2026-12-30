using UnityEngine;

// Neue Einträge immer HINTEN anhängen, sonst passen alte Spielstände nicht mehr.
public enum StatType { Kills, Deaths }

[CreateAssetMenu(menuName = "ESCyber/Achievement")]
public class AchievementDefinition : ScriptableObject
{
    public string id;           // eindeutig, z. B. "KILLS_5"
    public string title;
    [TextArea] public string description;
    public Sprite icon;
    public StatType stat;
    public int goal = 5;
}
