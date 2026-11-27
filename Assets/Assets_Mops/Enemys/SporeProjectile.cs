using UnityEngine;

/// <summary>
/// Sporen-Kugel vom Spore-Pod. Fliegt im Bogen zu der Stelle, an der der Spieler beim
/// Abschuss stand (man kann ausweichen), und hinterlaesst dort eine Giftwolke.
/// </summary>
public class SporeProjectile : MonoBehaviour
{
    [Tooltip("Flugzeit bis zum Aufschlag in Sekunden")]
    public float flightTime = 0.8f;
    [Tooltip("Hoehe des Bogens (nur Optik)")]
    public float arcHeight = 1.2f;
    public float spinSpeed = 360f;
    public GameObject poisonCloudPrefab;

    private Vector3 start, target;
    private float t;
    private bool launched;

    public void Launch(Vector3 targetPosition)
    {
        start = transform.position;
        target = targetPosition;
        target.z = start.z;
        launched = true;
    }

    void Update()
    {
        if (!launched) return;

        t += Time.deltaTime / Mathf.Max(0.05f, flightTime);
        float u = Mathf.Clamp01(t);

        Vector3 pos = Vector3.Lerp(start, target, u);
        pos.y += Mathf.Sin(u * Mathf.PI) * arcHeight;
        transform.position = pos;
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        if (u >= 1f)
        {
            if (poisonCloudPrefab != null)
                Instantiate(poisonCloudPrefab, target, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}