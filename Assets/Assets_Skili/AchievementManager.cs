using System;
using System.Collections.Generic;
using UnityEngine;

public class AchievementManager : MonoBehaviour
{
    public List<AchievementDefinition> achievements;
    public event Action<AchievementDefinition> Unlocked;

    void Start() => StatsManager.Instance.StatChanged += Check;

    void OnDestroy()
    {
        if (StatsManager.Instance != null) StatsManager.Instance.StatChanged -= Check;
    }

    public bool IsUnlocked(AchievementDefinition a) =>
        StatsManager.Instance.Data.unlocked.Contains(a.id);

    void Check(StatType type, int value)
    {
        foreach (var a in achievements)
        {
            if (a.stat != type || value < a.goal || IsUnlocked(a)) continue;

            StatsManager.Instance.Data.unlocked.Add(a.id);
            StatsManager.Instance.Save();
            Unlocked?.Invoke(a);
            // Später hier: Steam-Achievement mit a.id freischalten
        }
    }
}
