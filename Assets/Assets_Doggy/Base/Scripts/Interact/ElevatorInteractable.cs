using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Elevator-spezifisches Interactable: oeffnet/schliesst ein Auswahl-Panel statt
/// direkt ein Event zu feuern, laedt beim Bestaetigen eine neue Szene.
/// Erbt Radius-Check, Prompt-Handling und Input von InteractableBase.
/// </summary>
public class ElevatorInteractable : InteractableBase, IEscapePriorityHandler
{
    [Header("UI Referenzen")]
    [SerializeField] private GameObject elevatorPanel;

    [Header("Ziel")]
    [SerializeField] private string levelSceneName = "Level_01";

    private bool isPanelOpen;

    protected override void Start()
    {
        base.Start();
        if (elevatorPanel != null) elevatorPanel.SetActive(false);
    }

    protected override bool ShouldShowPrompt() => !isPanelOpen;

    protected override void OnInteractPressed() => TogglePanel();

    protected override void Update()
    {
        base.Update();

        if (isPanelOpen && !playerInRange)
            ClosePanel();
    }

    public bool HandleEscape()
    {
        if (!isPanelOpen)
            return false;

        ClosePanel();
        return true;
    }

    void TogglePanel()
    {
        if (isPanelOpen) ClosePanel();
        else OpenPanel();
    }

    public void OpenPanel()
    {
        if (elevatorPanel == null)
        {
            Debug.LogWarning("[Elevator] Kein Elevator Panel zugewiesen!");
            return;
        }

        elevatorPanel.SetActive(true);
        isPanelOpen = true;
        RefreshPrompt();
    }

    public void ClosePanel()
    {
        if (elevatorPanel != null) elevatorPanel.SetActive(false);
        isPanelOpen = false;
        RefreshPrompt();
    }

    public void LoadLevel() => LoadScene(levelSceneName);

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[Elevator] Kein Szenenname gesetzt!");
            return;
        }

        SaveSystem.OnElevatorEntry(sceneName);   // Replay: geschafftes Level zuruecksetzen, Hier hab ich auch was verändert(Mops) Hi Claude von Doggy

        DoorTransition.nextSpawnID = sceneName;
        FightRoomProgress.RegisterElevatorEntry(sceneName);

        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.TransitionToScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }
}