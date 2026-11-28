using System.Collections;
using UnityEngine;

/// <summary>
/// Ranken-Bruecke ueber den Graben. Waechst von unten nach oben, wenn die Ventile richtig gedreht sind.
/// Aufbau: dieses Objekt sitzt an der UNTEREN Kante der Bruecke, die Bruecke (Tilemap oder Sprites) ist ein Kind darueber.
/// Kamera faehrt kurz hin, damit man sieht, was passiert.
/// </summary>
public class VineBridge : MonoBehaviour
{
    [Header("Bruecke")]
    [Tooltip("Wird beim Wachsen in Y von 0 auf 1 skaliert. Leer = dieses Objekt")]
    [SerializeField] private Transform growRoot;
    [Tooltip("Diese Collider sperren den Weg, solange keine Bruecke da ist (z.B. Tilemap Graben_Bruecke)")]
    [SerializeField] private Collider2D[] blockingColliders;
    [SerializeField] private float growTime = 1.2f;
    [SerializeField] private AudioClip growSound;
    [Range(0f, 1f)] [SerializeField] private float volume = 0.9f;

    [Header("Kamerafahrt")]
    [SerializeField] private bool cameraPan = true;
    [SerializeField] private float panDuration = 0.8f;
    [Tooltip("Orthographic Size waehrend der Fahrt. 0 = nicht zoomen")]
    [SerializeField] private float panZoom = 6f;
    [SerializeField] private float holdAfterGrow = 0.6f;

    private bool grown;

    private void Awake()
    {
        if (growRoot == null) growRoot = transform;
        if (!grown) SetScaleY(0f);
    }

    /// <summary>Beim Laden eines Spielstands: sofort fertig, ohne Animation.</summary>
    public void SetGrownInstant()
    {
        grown = true;
        if (growRoot == null) growRoot = transform;
        SetScaleY(1f);
        SetBlocking(false);
    }

    public void Grow()
    {
        if (grown) return;
        grown = true;
        StartCoroutine(GrowRoutine());
    }

    private IEnumerator GrowRoutine()
    {
        Camera cam = Camera.main;
        bool pan = cameraPan && cam != null;
        Vector3 localStart = Vector3.zero;
        float startSize = 0f;

        if (pan)
        {
            localStart = cam.transform.localPosition;   // Kamera haengt am Spieler
            startSize = cam.orthographicSize;
            SetPlayerLocked(true);
            Vector3 to = new Vector3(growRoot.position.x, growRoot.position.y + 1f, cam.transform.position.z);
            yield return Move(cam, cam.transform.position, to, startSize, panZoom > 0f ? panZoom : startSize);
        }

        EnemySound.Play(this, growSound, volume);
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, growTime))
        {
            // leichtes Ueberschwingen am Ende, wie eine wachsende Pflanze
            float e = Mathf.SmoothStep(0f, 1f, t);
            SetScaleY(e + Mathf.Sin(e * Mathf.PI) * 0.08f);
            yield return null;
        }
        SetScaleY(1f);
        SetBlocking(false);

        if (pan)
        {
            yield return new WaitForSeconds(holdAfterGrow);
            Transform camT = cam.transform;
            Vector3 back = camT.parent != null ? camT.parent.TransformPoint(localStart) : camT.position;
            yield return Move(cam, camT.position, back, cam.orthographicSize, startSize);
            camT.localPosition = localStart;
            cam.orthographicSize = startSize;
            SetPlayerLocked(false);
        }
    }

    private void SetScaleY(float y)
    {
        Vector3 s = growRoot.localScale;
        s.y = Mathf.Max(0.0001f, y);
        growRoot.localScale = s;
    }

    private void SetBlocking(bool block)
    {
        foreach (Collider2D c in blockingColliders)
            if (c != null) c.enabled = block;
    }

    private IEnumerator Move(Camera cam, Vector3 from, Vector3 to, float sizeFrom, float sizeTo)
    {
        float duration = Mathf.Max(0.01f, panDuration);
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            cam.transform.position = Vector3.Lerp(from, to, e);
            if (cam.orthographic) cam.orthographicSize = Mathf.Lerp(sizeFrom, sizeTo, e);
            yield return null;
        }
        cam.transform.position = to;
        if (cam.orthographic) cam.orthographicSize = sizeTo;
    }

    private void SetPlayerLocked(bool locked)
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;

        PlayerMovement movement = p.GetComponentInChildren<PlayerMovement>();
        if (movement != null) movement.SetMovementInputLocked(locked);

        InteractKeys keys = p.GetComponentInChildren<InteractKeys>();
        if (keys != null) keys.EnableShooting(!locked);
    }
}