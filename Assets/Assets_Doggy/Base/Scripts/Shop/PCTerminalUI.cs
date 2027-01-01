using UnityEngine;

public class PCTerminalUI : MonoBehaviour, IEscapePriorityHandler
{
    [Header("Root")]
    public GameObject terminalRoot;

    [Header("Screens")]
    public GameObject desktopScreen;
    public GameObject[] appPanels;

    [Header("Optional")]
    public MonoBehaviour playerMovementToDisable;

    private bool isOpen;

    void Start() => Close();

    public void Toggle()
    {
        if (isOpen) Close();
        else Open();
    }

    public void Open()
    {
        isOpen = true;
        terminalRoot.SetActive(true);
        ShowDesktop();
        if (playerMovementToDisable != null) playerMovementToDisable.enabled = false;
    }

    public void Close()
    {
        isOpen = false;
        terminalRoot.SetActive(false);
        if (playerMovementToDisable != null) playerMovementToDisable.enabled = true;
    }

    public void ShowDesktop()
    {
        CloseAllApps();
        desktopScreen.SetActive(true);
    }

    public void OpenApp(int index)
    {
        desktopScreen.SetActive(false);
        CloseAllApps();
        if (index >= 0 && index < appPanels.Length)
            appPanels[index].SetActive(true);
    }

    private void CloseAllApps()
    {
        foreach (var panel in appPanels)
            if (panel != null) panel.SetActive(false);
    }

    public bool HandleEscape()
    {
        if (!isOpen)
            return false;

        foreach (GameObject panel in appPanels)
        {
            if (panel != null && panel.activeSelf)
            {
                ShowDesktop();
                return true;
            }
        }

        Close();
        return true;
    }
}