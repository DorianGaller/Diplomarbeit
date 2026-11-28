using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Basis fuer kleine Objekte im Sky Garden, die man mit F benutzt (Ventile, Spiegel).
/// Nur das naechste Objekt in Reichweite reagiert, damit F nie zwei Dinge gleichzeitig ausloest.
/// Der Hinweis wird im Player-UI angezeigt ("Player UI/InfoTextPlayer/InteractText"), wie bei den Raetsel-Stationen.
/// </summary>
public abstract class GardenInteractable : MonoBehaviour
{
    [Header("Interaktion")]
    [SerializeField] protected float interactionRange = 1.6f;
    [SerializeField] protected KeyCode interactionKey = KeyCode.F;
    [SerializeField] protected string promptText = "Press F";

    // naechstes Objekt in Reichweite in diesem Frame
    private static GardenInteractable closest;
    private static float closestDist;
    private static int closestFrame = -1;
    // wer zeigt gerade den Hinweis
    private static GardenInteractable shownBy;
    private static TMP_Text sharedPrompt;

    protected Transform player;

    /// <summary>False = gerade nicht benutzbar (z.B. Ventil schon offen).</summary>
    protected virtual bool CanInteract => true;

    /// <summary>Wird bei F aufgerufen, wenn dieses Objekt das naechste in Reichweite ist.</summary>
    protected abstract void Interact();

    protected virtual void Start()
    {
        StartCoroutine(FindPlayerNextFrame());
    }

    // Einen Frame warten, bis DontDestroy-Duplikate vom Spieler weg sind
    private IEnumerator FindPlayerNextFrame()
    {
        yield return null;
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
    }

    protected virtual void Update()
    {
        if (player == null || !CanInteract) return;

        float d = Vector2.Distance(transform.position, player.position);
        if (d > interactionRange) return;

        if (closestFrame != Time.frameCount || d < closestDist)
        {
            closest = this;
            closestDist = d;
            closestFrame = Time.frameCount;
        }
    }

    protected virtual void LateUpdate()
    {
        bool isClosest = closestFrame == Time.frameCount && closest == this;

        if (isClosest)
        {
            ShowPrompt(promptText);
            if (Input.GetKeyDown(interactionKey))
                Interact();
        }
        else if (shownBy == this)
        {
            HidePrompt();
        }
    }

    protected virtual void OnDisable()
    {
        if (shownBy == this) HidePrompt();
    }

    // ── Hinweis im Player-UI ──────────────────────────────

    private void ShowPrompt(string text)
    {
        TMP_Text t = GetPrompt();
        if (t == null) return;
        t.text = text;
        t.gameObject.SetActive(true);
        shownBy = this;
    }

    private void HidePrompt()
    {
        TMP_Text t = GetPrompt();
        if (t != null) t.gameObject.SetActive(false);
        shownBy = null;
    }

    private TMP_Text GetPrompt()
    {
        if (sharedPrompt != null) return sharedPrompt;
        if (player == null) return null;

        foreach (TMP_Text t in player.GetComponentsInChildren<TMP_Text>(true))
            if (t.name == "InteractText") return sharedPrompt = t;

        return null;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.9f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}