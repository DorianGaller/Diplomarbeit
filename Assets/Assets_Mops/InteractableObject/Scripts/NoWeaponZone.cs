using UnityEngine;

/// <summary>
/// Kommt einmal in eine Szene (z.B. Escape Room): Dort koennen keine Waffen in die Main Hand.
/// Egal wie eine Waffe dort landet (Klick, Ziehen, Spielstand laden, aus dem letzten Raum mitgebracht):
/// sie kommt sofort zurueck ins Inventar. Werkzeuge wie Schere oder Keycard gehen weiter.
/// Waffe = Item, das in der ItemDatabase eine WeaponSO hat (Pistol, CY-K-47, S-N1-P3R ...).
/// </summary>
public class NoWeaponZone : MonoBehaviour
{
    [Header("Hinweis (optional)")]
    [Tooltip("Wird kurz eingeblendet, z.B. ein Text 'No weapons in here'")]
    [SerializeField] private GameObject blockedHint;
    [SerializeField] private float hintTime = 2f;
    [SerializeField] private AudioClip blockedSound;
    [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;

    private EquippedSlot mainHand;
    private float searchTimer;
    private float hintTimer;

    private void Start()
    {
        if (blockedHint != null) blockedHint.SetActive(false);
    }

    private void Update()
    {
        if (hintTimer > 0f)
        {
            hintTimer -= Time.deltaTime;
            if (hintTimer <= 0f && blockedHint != null) blockedHint.SetActive(false);
        }

        if (mainHand == null)
        {
            // Inventar kommt evtl. erst einen Frame spaeter (DontDestroy) -> alle 0,5 s suchen
            searchTimer -= Time.deltaTime;
            if (searchTimer > 0f) return;
            searchTimer = 0.5f;
            mainHand = FindMainHand();
            if (mainHand == null) return;
        }

        if (!mainHand.HasItem()) return;

        string item = mainHand.GetItemName();
        if (string.IsNullOrEmpty(item) || !ItemDatabase.IsWeapon(item)) return;

        mainHand.UnEquipGear();   // zurueck ins Inventar, kann nicht schiessen

        if (blockedHint != null)
        {
            blockedHint.SetActive(true);
            hintTimer = hintTime;
        }
        if (blockedSound != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(blockedSound, Camera.main.transform.position, volume);
    }

    private static EquippedSlot FindMainHand()
    {
        foreach (EquippedSlot slot in FindObjectsByType<EquippedSlot>(FindObjectsInactive.Include))
            if (slot.GetItemType() == ItemType.mainHand)
                return slot;
        return null;
    }
}