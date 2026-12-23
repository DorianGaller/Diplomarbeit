using UnityEngine;

/// <summary>
/// Alarm bei einem Fehler im Raetselraum: spawnt Prefabs (Sporen-Wolken, Drohnen ...) an festen Punkten.
/// Wird von ClimateStation und GeneStation ausgeloest, wenn deren Fenster zugeht.
/// </summary>
public class PuzzleAlarm : MonoBehaviour
{
    [Tooltip("Was spawnt. Bei weniger Prefabs als Punkten geht es wieder von vorne los")]
    [SerializeField] private GameObject[] prefabs;
    [Tooltip("An jedem Punkt spawnt genau ein Prefab")]
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("Nach so vielen Alarmen spawnt nichts mehr")]
    [SerializeField] private int maxAlarms = 3;

    [Header("Sound (optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip alarmClip;

    private int alarms;

    public void Trigger()
    {
        if (alarms >= maxAlarms || prefabs == null || prefabs.Length == 0 || spawnPoints == null) return;
        alarms++;

        if (alarmClip != null)
        {
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.PlayOneShot(alarmClip);
        }

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            GameObject prefab = prefabs[i % prefabs.Length];
            if (prefab != null && spawnPoints[i] != null)
                Instantiate(prefab, spawnPoints[i].position, Quaternion.identity);
        }
    }
}