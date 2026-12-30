using UnityEngine;

// Nur zum Testen: zeigt im Play-Modus zwei Buttons.
public class AchievementTest : MonoBehaviour
{
    void OnGUI()
    {
        if (GUI.Button(new Rect(10, 10, 160, 40), "Kill hinzufügen"))
            StatsManager.Instance.Add(StatType.Kills);

        if (GUI.Button(new Rect(10, 60, 160, 40), "Alles zurücksetzen"))
        {
            var data = StatsManager.Instance.Data;
            for (int i = 0; i < data.stats.Count; i++) data.stats[i] = 0;
            data.unlocked.Clear();
            StatsManager.Instance.Save();
        }
    }
}