using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Drei Ventile muessen in der Reihenfolge vom Bewaesserungsplan aufgedreht werden.
/// Richtig -> Wasser laeuft, die Ranken-Bruecke waechst. Falsch -> Rasensprenger-Alarm, Gaertner kommt, Ventile gehen wieder zu.
/// Bleibt nach Speichern/Laden geloest.
/// </summary>
public class ValveSequence : MonoBehaviour
{
    [Header("Reihenfolge (wie auf dem Schild: 1. Farn, 2. Rose, 3. Kaktus)")]
    [SerializeField] private Valve[] correctOrder;

    [Header("Wenn geloest")]
    [SerializeField] private VineBridge bridge;
    [SerializeField] private AudioClip solvedSound;
    [Tooltip("Z.B. Ryan-Anruf oder weitere Effekte")]
    [SerializeField] private UnityEvent onSolved;

    [Header("Falsche Reihenfolge")]
    [SerializeField] private AudioClip wrongSound;
    [Tooltip("Werden kurz eingeschaltet, z.B. Rasensprenger mit Wasser-Partikeln")]
    [SerializeField] private GameObject[] alarmObjects;
    [SerializeField] private float alarmTime = 2f;
    [Tooltip("Diese Gegner werden alarmiert und kommen zum Spieler (Gaertner-Bot)")]
    [SerializeField] private EnemyPatrol[] alertEnemies;
    [Tooltip("So lange bleiben die falsch geoeffneten Ventile offen, bevor sie zugehen")]
    [SerializeField] private float resetDelay = 0.8f;

    [Range(0f, 1f)] [SerializeField] private float volume = 0.9f;

    public bool IsSolved { get; private set; }
    public bool IsResetting { get; private set; }

    private string saveId;
    private int progress;

    private void Awake()
    {
        saveId = SaveSystem.GetObjectId(gameObject);
        if (SaveSystem.IsCleared(saveId))
            IsSolved = true;
    }

    private void Start()
    {
        foreach (GameObject go in alarmObjects)
            if (go != null) go.SetActive(false);

        foreach (Valve v in correctOrder)
            if (v != null) v.SetOpen(IsSolved);

        if (IsSolved && bridge != null)
            bridge.SetGrownInstant();
    }

    public void Turn(Valve valve)
    {
        if (IsSolved || IsResetting) return;

        if (progress < correctOrder.Length && correctOrder[progress] == valve)
        {
            progress++;
            if (progress >= correctOrder.Length) Solve();
            return;
        }

        StartCoroutine(Fail());
    }

    private void Solve()
    {
        IsSolved = true;
        SaveSystem.MarkCleared(saveId);
        EnemySound.Play(this, solvedSound, volume);
        if (bridge != null) bridge.Grow();
        onSolved?.Invoke();
    }

    private IEnumerator Fail()
    {
        IsResetting = true;
        EnemySound.Play(this, wrongSound, volume);

        foreach (GameObject go in alarmObjects)
            if (go != null) go.SetActive(true);

        foreach (EnemyPatrol e in alertEnemies)
            if (e != null) e.isAlerted = true;   // Gaertner jagt los, verliert dich nach Lose Sight Time wieder

        yield return new WaitForSeconds(resetDelay);

        progress = 0;
        foreach (Valve v in correctOrder)
            if (v != null) v.SetOpen(false);
        IsResetting = false;

        yield return new WaitForSeconds(Mathf.Max(0f, alarmTime - resetDelay));

        foreach (GameObject go in alarmObjects)
            if (go != null) go.SetActive(false);
    }
}