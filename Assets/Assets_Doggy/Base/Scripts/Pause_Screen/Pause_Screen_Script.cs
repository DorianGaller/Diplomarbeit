using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Pause_Screen_Script : MonoBehaviour
{
    private static readonly Vector3 BaseReturnPosition = new Vector3(28.42051f, -25.47956f, 0f);
    private static string sceneForPlayerCleanup;
    private static int playerIndexForCleanup;

    [Header("Pause Screen")]
    [SerializeField] private GameObject pausePanel;

    [Header("Pause Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button baseSceneButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button achievementsButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Other Pause Screens")]
    [SerializeField] private GameObject settingsCanvas;
    [SerializeField] private GameObject achievementsCanvas;

    [Header("Screens That Handle Escape Before Pause")]
    [Tooltip("Assign animated screens such as the Workbench and Elevator canvas. Escape closes these first.")]
    [SerializeField] private GameObject[] screensThatHandleEscape;

    [Header("Scenes")]
    [SerializeField] private string baseSceneName = "BaseScene";
    [SerializeField] private string mainMenuSceneName = "Main_Menue";
    [SerializeField] private int persistentPlayerIndex = 0;

    private Canvas[] canvasesBeforePause;
    private bool[] canvasStatesBeforePause;
    private MonoBehaviour[] behavioursBeforePause;
    private bool[] behaviourStatesBeforePause;
    private Animator[] animatorsBeforePause;
    private float[] animatorSpeedsBeforePause;
    private ParticleSystem[] particlesBeforePause;
    private bool[] particleStatesBeforePause;
    private EventSystem[] eventSystemsBeforePause;
    private bool[] navigationStatesBeforePause;
    private bool audioWasPaused;
    private CursorLockMode cursorLockStateBeforePause;
    private bool cursorWasVisible;
    private bool isPaused;
    private GameObject activePausePage;
    private Canvas adjustedPageCanvas;
    private RectTransform adjustedPageCanvasRect;
    private Camera originalPageCanvasCamera;
    private RenderMode originalPageCanvasRenderMode;
    private float originalPageCanvasPlaneDistance;
    private Vector3 originalPageCanvasPosition;
    private Quaternion originalPageCanvasRotation;
    private Vector3 originalPageCanvasScale;
    private Vector2 originalPageCanvasSize;
    private Vector2 originalPageCanvasAnchorMin;
    private Vector2 originalPageCanvasAnchorMax;
    private Vector2 originalPageCanvasPivot;

    void Start()
    {
        AddButtonListener(resumeButton, ResumeGame, "Resume");
        AddButtonListener(baseSceneButton, ReturnToBaseScene, "Base Scene");
        AddButtonListener(settingsButton, OpenSettingsCanvas, "Settings");
        AddButtonListener(achievementsButton, OpenAchievementsCanvas, "Achievements");
        AddButtonListener(mainMenuButton, ReturnToMainMenu, "Main Menu");

        ClosePausePages();
        SetPaused(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused && activePausePage != pausePanel)
                ShowPausePage(pausePanel);
            else if (isPaused || !IsAnotherScreenOpen())
                TogglePause();
        }
    }

    public void TogglePause()
    {
        if (pausePanel == null)
        {
            Debug.LogError("Assign the pause panel in the Inspector.", this);
            return;
        }

        SetPaused(!isPaused);
    }

    public void ResumeGame()
    {
        SetPaused(false);
    }

    public void ReturnToBaseScene()
    {
        if (string.IsNullOrWhiteSpace(baseSceneName))
        {
            Debug.LogError("Set the scene name in the Inspector before loading it.", this);
            return;
        }

        DontDestroy persistentPlayer = GetComponentInParent<DontDestroy>();
        if (persistentPlayer == null)
        {
            Debug.LogError("The pause screen must be a child of the persistent player to return to base.", this);
            return;
        }

        DoorTransition.nextSpawnID = "";
        persistentPlayer.transform.position = BaseReturnPosition;
        Rigidbody2D playerBody = persistentPlayer.GetComponent<Rigidbody2D>();
        if (playerBody != null)
        {
            playerBody.position = BaseReturnPosition;
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
        }

        LoadScene(baseSceneName);
    }

    public void ReturnToMainMenu()
    {
        LoadScene(mainMenuSceneName, true);
    }

    public void OpenSettingsCanvas()
    {
        if (settingsCanvas == null)
        {
            Debug.LogError("Assign the settings canvas in the Inspector.", this);
            return;
        }

        ShowPausePage(settingsCanvas);
    }

    public void OpenAchievementsCanvas()
    {
        if (achievementsCanvas == null)
        {
            Debug.LogError("Assign the achievements canvas in the Inspector.", this);
            return;
        }

        ShowPausePage(achievementsCanvas);
    }

    private void SetPaused(bool paused)
    {
        if (pausePanel == null)
        {
            Debug.LogError("Assign the pause panel in the Inspector.", this);
            return;
        }

        if (paused)
        {
            if (isPaused)
                return;

            isPaused = true;
            ClosePausePages();
            pausePanel.SetActive(true);
            activePausePage = pausePanel;
            HideOtherCanvases();
            FreezeGame();
        }
        else
        {
            if (isPaused)
            {
                RestoreAdjustedCanvas();
                ClosePausePages();
                RestoreGame();
                RestoreCanvases();
            }

            isPaused = false;
            activePausePage = null;
            pausePanel.SetActive(false);
            Time.timeScale = 1f;
        }
    }

    private void AddButtonListener(Button button, UnityEngine.Events.UnityAction action, string buttonName)
    {
        if (button == null)
        {
            Debug.LogError("Assign the " + buttonName + " button in the Inspector.", this);
            return;
        }

        button.onClick.AddListener(action);
    }

    private void ShowPausePage(GameObject page)
    {
        if (!isPaused)
        {
            Debug.LogError("Open pause screens only while the game is paused.", this);
            return;
        }

        Canvas pageCanvas = page.GetComponentInParent<Canvas>(true);
        if (pageCanvas == null)
        {
            Debug.LogError("The selected pause screen must be inside a Canvas.", this);
            return;
        }

        RestoreAdjustedCanvas();

        pausePanel.SetActive(page == pausePanel);
        if (settingsCanvas != null)
            settingsCanvas.SetActive(page == settingsCanvas);
        if (achievementsCanvas != null)
            achievementsCanvas.SetActive(page == achievementsCanvas);

        page.SetActive(true);
        pageCanvas.enabled = true;
        SavePageCanvasTransform(pageCanvas);
        if (pageCanvas.renderMode == RenderMode.WorldSpace)
        {
            pageCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pageCanvas.worldCamera = null;

            adjustedPageCanvasRect.anchorMin = Vector2.zero;
            adjustedPageCanvasRect.anchorMax = Vector2.one;
            adjustedPageCanvasRect.pivot = new Vector2(0.5f, 0.5f);
            adjustedPageCanvasRect.offsetMin = Vector2.zero;
            adjustedPageCanvasRect.offsetMax = Vector2.zero;
            adjustedPageCanvasRect.localPosition = Vector3.zero;
            adjustedPageCanvasRect.localRotation = Quaternion.identity;
            adjustedPageCanvasRect.localScale = Vector3.one;
        }
        else if (pageCanvas.transform.localScale.sqrMagnitude < 0.000001f)
            pageCanvas.transform.localScale = Vector3.one;

        activePausePage = page;
    }

    private void SavePageCanvasTransform(Canvas canvas)
    {
        adjustedPageCanvas = canvas;
        adjustedPageCanvasRect = canvas.GetComponent<RectTransform>();
        originalPageCanvasCamera = canvas.worldCamera;
        originalPageCanvasRenderMode = canvas.renderMode;
        originalPageCanvasPlaneDistance = canvas.planeDistance;
        originalPageCanvasPosition = adjustedPageCanvasRect.localPosition;
        originalPageCanvasRotation = adjustedPageCanvasRect.localRotation;
        originalPageCanvasScale = adjustedPageCanvasRect.localScale;
        originalPageCanvasSize = adjustedPageCanvasRect.sizeDelta;
        originalPageCanvasAnchorMin = adjustedPageCanvasRect.anchorMin;
        originalPageCanvasAnchorMax = adjustedPageCanvasRect.anchorMax;
        originalPageCanvasPivot = adjustedPageCanvasRect.pivot;
    }

    private void RestoreAdjustedCanvas()
    {
        if (adjustedPageCanvasRect == null)
            return;

        if (adjustedPageCanvas != null)
        {
            adjustedPageCanvas.renderMode = originalPageCanvasRenderMode;
            adjustedPageCanvas.worldCamera = originalPageCanvasCamera;
            adjustedPageCanvas.planeDistance = originalPageCanvasPlaneDistance;
        }

        adjustedPageCanvasRect.localPosition = originalPageCanvasPosition;
        adjustedPageCanvasRect.localRotation = originalPageCanvasRotation;
        adjustedPageCanvasRect.localScale = originalPageCanvasScale;
        adjustedPageCanvasRect.sizeDelta = originalPageCanvasSize;
        adjustedPageCanvasRect.anchorMin = originalPageCanvasAnchorMin;
        adjustedPageCanvasRect.anchorMax = originalPageCanvasAnchorMax;
        adjustedPageCanvasRect.pivot = originalPageCanvasPivot;

        adjustedPageCanvas = null;
        adjustedPageCanvasRect = null;
    }

    private void ClosePausePages()
    {
        if (settingsCanvas != null)
            settingsCanvas.SetActive(false);
        if (achievementsCanvas != null)
            achievementsCanvas.SetActive(false);
    }

    private bool IsAnotherScreenOpen()
    {
        if (screensThatHandleEscape == null)
            return false;

        foreach (GameObject screen in screensThatHandleEscape)
        {
            if (screen != null && screen.activeInHierarchy)
                return true;
        }

        foreach (InventoryManager inventoryManager in FindObjectsByType<InventoryManager>())
        {
            if (inventoryManager.IsEscapeScreenOpen)
                return true;
        }

        return false;
    }

    private void FreezeGame()
    {
        Time.timeScale = 0f;

        audioWasPaused = AudioListener.pause;
        AudioListener.pause = true;

        cursorLockStateBeforePause = Cursor.lockState;
        cursorWasVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SaveAndDisableGameplayScripts();
        PauseAnimations();
        PauseParticles();
        DisableKeyboardNavigation();
    }

    private void SaveAndDisableGameplayScripts()
    {
        behavioursBeforePause = FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        behaviourStatesBeforePause = new bool[behavioursBeforePause.Length];

        for (int i = 0; i < behavioursBeforePause.Length; i++)
        {
            MonoBehaviour behaviour = behavioursBeforePause[i];
            behaviourStatesBeforePause[i] = behaviour.enabled;

            bool isPauseUi = behaviour == this
                || behaviour is EventSystem
                || behaviour is BaseInputModule
                || behaviour is BaseRaycaster
                || behaviour.transform == pausePanel.transform
                || behaviour.transform.IsChildOf(pausePanel.transform)
                || IsInside(behaviour.transform, settingsCanvas)
                || IsInside(behaviour.transform, achievementsCanvas);

            if (!isPauseUi)
                behaviour.enabled = false;
        }
    }

    private bool IsInside(Transform item, GameObject root)
    {
        return root != null
            && (item == root.transform || item.IsChildOf(root.transform));
    }

    private void PauseAnimations()
    {
        animatorsBeforePause = FindObjectsByType<Animator>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        animatorSpeedsBeforePause = new float[animatorsBeforePause.Length];

        for (int i = 0; i < animatorsBeforePause.Length; i++)
        {
            animatorSpeedsBeforePause[i] = animatorsBeforePause[i].speed;
            animatorsBeforePause[i].speed = 0f;
        }
    }

    private void PauseParticles()
    {
        particlesBeforePause = FindObjectsByType<ParticleSystem>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        particleStatesBeforePause = new bool[particlesBeforePause.Length];

        for (int i = 0; i < particlesBeforePause.Length; i++)
        {
            particleStatesBeforePause[i] = particlesBeforePause[i].isPlaying;
            particlesBeforePause[i].Pause(false);
        }
    }

    private void DisableKeyboardNavigation()
    {
        eventSystemsBeforePause = FindObjectsByType<EventSystem>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        navigationStatesBeforePause = new bool[eventSystemsBeforePause.Length];

        for (int i = 0; i < eventSystemsBeforePause.Length; i++)
        {
            navigationStatesBeforePause[i] = eventSystemsBeforePause[i].sendNavigationEvents;
            eventSystemsBeforePause[i].sendNavigationEvents = false;
        }
    }

    private void RestoreGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = audioWasPaused;
        Cursor.lockState = cursorLockStateBeforePause;
        Cursor.visible = cursorWasVisible;

        if (behavioursBeforePause != null)
        {
            for (int i = 0; i < behavioursBeforePause.Length; i++)
            {
                if (behavioursBeforePause[i] != null)
                    behavioursBeforePause[i].enabled = behaviourStatesBeforePause[i];
            }
        }

        if (animatorsBeforePause != null)
        {
            for (int i = 0; i < animatorsBeforePause.Length; i++)
            {
                if (animatorsBeforePause[i] != null)
                    animatorsBeforePause[i].speed = animatorSpeedsBeforePause[i];
            }
        }

        if (particlesBeforePause != null)
        {
            for (int i = 0; i < particlesBeforePause.Length; i++)
            {
                if (particlesBeforePause[i] != null && particleStatesBeforePause[i])
                    particlesBeforePause[i].Play(false);
            }
        }

        if (eventSystemsBeforePause != null)
        {
            for (int i = 0; i < eventSystemsBeforePause.Length; i++)
            {
                if (eventSystemsBeforePause[i] != null)
                    eventSystemsBeforePause[i].sendNavigationEvents = navigationStatesBeforePause[i];
            }
        }

        behavioursBeforePause = null;
        behaviourStatesBeforePause = null;
        animatorsBeforePause = null;
        animatorSpeedsBeforePause = null;
        particlesBeforePause = null;
        particleStatesBeforePause = null;
        eventSystemsBeforePause = null;
        navigationStatesBeforePause = null;
    }

    private void HideOtherCanvases()
    {
        Canvas pauseCanvas = pausePanel.GetComponentInParent<Canvas>(true);
        if (pauseCanvas == null)
        {
            Debug.LogError("The pause panel must be inside a Canvas.", this);
            return;
        }

        canvasesBeforePause = FindObjectsByType<Canvas>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        canvasStatesBeforePause = new bool[canvasesBeforePause.Length];

        for (int i = 0; i < canvasesBeforePause.Length; i++)
        {
            Canvas canvas = canvasesBeforePause[i];
            canvasStatesBeforePause[i] = canvas.enabled;

            if (canvas == pauseCanvas)
                canvas.enabled = true;
            else if (!canvas.transform.IsChildOf(pausePanel.transform))
                canvas.enabled = false;
        }
    }

    private void RestoreCanvases()
    {
        if (canvasesBeforePause == null)
            return;

        for (int i = 0; i < canvasesBeforePause.Length; i++)
        {
            if (canvasesBeforePause[i] != null)
                canvasesBeforePause[i].enabled = canvasStatesBeforePause[i];
        }

        canvasesBeforePause = null;
        canvasStatesBeforePause = null;
    }

    private void LoadScene(string sceneName, bool destroyPersistentPlayer = false)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("Set the scene name in the Inspector before loading it.", this);
            return;
        }

        SetPaused(false);

        if (destroyPersistentPlayer)
        {
            sceneForPlayerCleanup = sceneName;
            playerIndexForCleanup = persistentPlayerIndex;
            SceneManager.sceneLoaded -= OnSceneLoadedForPlayerCleanup;
            SceneManager.sceneLoaded += OnSceneLoadedForPlayerCleanup;
        }

        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    private static void OnSceneLoadedForPlayerCleanup(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != sceneForPlayerCleanup)
            return;

        SceneManager.sceneLoaded -= OnSceneLoadedForPlayerCleanup;
        sceneForPlayerCleanup = null;

        DontDestroy[] persistentObjects = FindObjectsByType<DontDestroy>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (DontDestroy persistentObject in persistentObjects)
        {
            if (persistentObject != null && persistentObject.objectIndex == playerIndexForCleanup)
            {
                persistentObject.gameObject.SetActive(false);
                Destroy(persistentObject.gameObject);
            }
        }
    }
}
