using System.Text;
using TMPro;
using UnityEngine;

// Gehört auf das Statistik-Panel im Hauptmenü.
public class StatsMenu : MonoBehaviour
{
    public TMP_Text output;

    void OnEnable()
    {
        var stats = StatsManager.Instance;
        if (stats == null) return;

        var manager = stats.GetComponent<AchievementManager>();
        var text = new StringBuilder();
        text.AppendLine($"Kills: {stats.Get(StatType.Kills)}");
        text.AppendLine($"Tode: {stats.Get(StatType.Deaths)}");
        text.AppendLine();

        foreach (var a in manager.achievements)
        {
            string status = manager.IsUnlocked(a)
                ? "freigeschaltet"
                : $"{Mathf.Min(stats.Get(a.stat), a.goal)}/{a.goal}";
            text.AppendLine($"{a.title}: {status}");
        }
        output.text = text.ToString();
    }
}
