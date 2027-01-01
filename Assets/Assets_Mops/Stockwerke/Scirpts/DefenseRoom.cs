using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using System.Collections;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Verteidigungsraum "Samenbank" (Stock 3). Haengt am Terminal.
/// F am Terminal startet den Upload. Gegner kommen in Phasen nach Upload-Zeit.
/// Saboteure laufen zum Terminal: solange einer dort steht, pausiert der Upload und das Terminal verliert HP.
/// 100 % = EMP (alle Gegner fallen um), Exit geht auf. Terminal kaputt = Raum startet neu.
/// </summary>
public class DefenseRoom : InteractableBase, IEscapeInputBlocker
{
    [System.Serializable]
    public class SpawnPoint
    {
        public Transform point;
        [Tooltip("Optional: Tuer/Lueftung, die beim Spawnen kurz aufgeht")]
        public SpriteRenderer doorRenderer;
        public Sprite closedSprite;
        public Sprite openSprite;
    }

    [System.Serializable]
    public class SpawnGroup
    {
        public GameObject enemyPrefab;
        public int count = 1;
        [Tooltip("Indizes aus 'Spawn Points', werden abwechselnd benutzt")]
        public int[] spawnPointIndices = { 0 };
        [Tooltip("An = laeuft zum Terminal und sabotiert es. Aus = greift den Spieler an")]
        public bool saboteur = true;
        [Tooltip("1 = normal, 1.2 = 20 % schneller")]
        public float speedMultiplier = 1f;
        [Tooltip("Sekunden zwischen zwei Gegnern dieser Gruppe")]
        public float interval = 4f;
    }

    [System.Serializable]
    public class Phase
    {
        public string label = "A";
        [Tooltip("Ab dieser Upload-Zeit (Sekunden) startet die Phase")]
        public float startAtUploadSeconds;
        public SpawnGroup[] groups;
        [Tooltip("Wird beim Start der Phase eingeschaltet (z.B. Ranken-Sperre am West-Eingang)")]
        public GameObject[] activateOnStart;
        [Tooltip("Ryan-Zeilen zum Start der Phase (optional)")]
        public TutorialManager.CallLine[] callLines;
    }

    private enum State { Idle, Running, Done, Failed }

    [Header("Terminal")]
    [SerializeField] private SpriteRenderer terminalRenderer;
    [SerializeField] private Sprite readySprite;
    [SerializeField] private Sprite uploadSprite;
    [SerializeField] private Sprite damagedSprite;
    [SerializeField] private float uploadDuration = 90f;
    [SerializeField] private float maxTerminalHP = 100f;
    [Tooltip("HP pro Sekunde, die jeder Saboteur am Terminal abzieht")]
    [SerializeField] private float drainPerSaboteur = 5f;
    [Tooltip("Ab diesem Abstand zum Terminal gilt ein Saboteur als 'am Terminal'")]
    [SerializeField] private float saboteurRadius = 1.6f;
    [Tooltip("Bleibt mehr als dieser Anteil HP uebrig, gibt es die Bonus-Kiste")]
    [Range(0f, 1f)][SerializeField] private float bonusThreshold = 0.75f;

    [Header("Gegner")]
    [SerializeField] private SpawnPoint[] spawnPoints;
    [SerializeField] private Phase[] phases;
    [SerializeField] private int maxEnemiesAlive = 6;
    [Tooltip("So lange bleibt Tuer/Lueftung beim Spawnen offen")]
    [SerializeField] private float doorOpenTime = 1.2f;

    [Header("Raum")]
    [Tooltip("Wird beim Start eingeschaltet und nach dem Sieg wieder aus (z.B. Eingangstuer zu)")]
    [SerializeField] private GameObject[] closeDuringDefense;
    [Tooltip("Kiste, die nach dem Sieg erscheint (in der Szene inaktiv lassen)")]
    [SerializeField] private GameObject rewardChest;
    [Tooltip("Zusaetzliche Kiste bei genug Terminal-HP (in der Szene inaktiv lassen)")]
    [SerializeField] private GameObject bonusChest;
    [Tooltip("Alle Gegner in diesem Umkreis fallen beim EMP um")]
    [SerializeField] private float empRadius = 30f;

    [Header("Exit (wie beim Enemy Spawner)")]
    [SerializeField] private Tilemap exitTilemap;
    [SerializeField] private Transform exitWorldPosition;
    [SerializeField] private int exitWidth = 3;
    [SerializeField] private int exitHeight = 2;
    [SerializeField] private Transform cameraPanTarget;
    [SerializeField] private float cameraPanDuration = 1f;
    [SerializeField] private float exitZoomSize = 6f;
    [SerializeField] private float cameraHoldTime = 1.5f;

    [Header("UI")]
    [SerializeField] private GameObject uiRoot;
    [SerializeField] private TMP_Text uploadText;
    [Tooltip("Image Type = Filled, Fill Method = Horizontal")]
    [SerializeField] private Image uploadFill;
    [Tooltip("Image Type = Filled, Fill Method = Horizontal")]
    [SerializeField] private Image hpFill;
    [SerializeField] private TMP_Text disturbedText;
    [SerializeField] private Color hpColor = new Color(0.39f, 0.67f, 0.31f);
    [SerializeField] private Color hpLowColor = new Color(0.88f, 0.35f, 0.29f);

    [Header("Ryan (TutorialManager der Szene)")]
    [SerializeField] private TutorialManager callManager;
    [SerializeField] private TutorialManager.CallLine[] firstDisturbLines;
    [SerializeField] private TutorialManager.CallLine[] halfwayLines;
    [SerializeField] private TutorialManager.CallLine[] successLines;
    [SerializeField] private TutorialManager.CallLine[] failLines;

    [Header("Sound")]
    [SerializeField] private AudioClip uploadLoop;
    [SerializeField] private AudioClip alarmClip;
    [SerializeField] private AudioClip empClip;
    [SerializeField] private AudioClip successJingle;
    [SerializeField] private AudioClip failClip;
    [Range(0f, 1f)][SerializeField] private float volume = 0.8f;

    [Header("EMP-Effekt")]
    [SerializeField] private Sprite empSprite;
    [SerializeField] private float empDuration = 0.7f;
    [SerializeField] private float empMaxScale = 12f;

    private State state = State.Idle;
    private float progress;
    private float terminalHP;
    private bool contested;
    private bool disturbHintPlayed;
    private bool halfwayPlayed;
    private float alarmCooldown;
    private string saveId;
    private AudioSource loopSource;
    private Camera mainCamera;
    private readonly List<(GameObject go, bool saboteur)> enemies = new List<(GameObject, bool)>();
    private readonly Queue<TutorialManager.CallLine[]> callQueue = new Queue<TutorialManager.CallLine[]>();
    private bool callRunning;
    private bool exitCameraPanActive;
    public bool BlocksEscapeInput => exitCameraPanActive;

    protected override void Start()
    {
        base.Start();
        mainCamera = Camera.main;
        saveId = SaveSystem.GetObjectId(gameObject);
        terminalHP = maxTerminalHP;

        if (uiRoot != null) uiRoot.SetActive(false);
        if (rewardChest != null) rewardChest.SetActive(false);
        if (bonusChest != null) bonusChest.SetActive(false);
        SetTerminalSprite(readySprite);

        // Schon geschafft (Speicherstand): Exit offen, Kisten da, kein Start mehr
        if (SaveSystem.IsCleared(saveId))
        {
            state = State.Done;
            SetCanInteract(false);
            RemoveExitTiles();
            if (rewardChest != null) rewardChest.SetActive(true);
            if (bonusChest != null && SaveSystem.IsCleared(saveId + "#bonus")) bonusChest.SetActive(true);
        }
    }

        protected override bool ShouldShowPrompt() => state == State.Idle;

    // ── F-Hinweis (wie bei den Raetsel-Stationen) ───────────
    private TMP_Text sharedPrompt;
    private bool promptShown;

    protected override void Update()
    {
        base.Update();

        bool show = playerInRange && state == State.Idle;
        if (show == promptShown) return;

        if (sharedPrompt == null && player != null)
            foreach (TMP_Text t in player.GetComponentsInChildren<TMP_Text>(true))
                if (t.name == "InteractText") sharedPrompt = t;
        if (sharedPrompt == null) return;

        sharedPrompt.text = promptText;
        sharedPrompt.gameObject.SetActive(show);
        promptShown = show;
    }

    protected override void OnInteractPressed()
    {
        if (state == State.Idle)
            StartCoroutine(RunDefense());
    }

    // ── Ablauf ──────────────────────────────────────────────

    private IEnumerator RunDefense()
    {
        state = State.Running;
        SetCanInteract(false);
        SetObjects(closeDuringDefense, true);
        if (uiRoot != null) uiRoot.SetActive(true);
        SetTerminalSprite(uploadSprite);
        StartLoop();

        progress = 0f;
        terminalHP = maxTerminalHP;
        int nextPhase = 0;

        while (progress < uploadDuration)
        {
            while (phases != null && nextPhase < phases.Length && progress >= phases[nextPhase].startAtUploadSeconds)
                StartPhase(phases[nextPhase++]);

            int saboteursAtTerminal = CountSaboteursAtTerminal();
            contested = saboteursAtTerminal > 0;

            if (contested)
            {
                terminalHP -= saboteursAtTerminal * drainPerSaboteur * Time.deltaTime;
                if (!disturbHintPlayed) { disturbHintPlayed = true; QueueCall(firstDisturbLines); }

                alarmCooldown -= Time.deltaTime;
                if (alarmCooldown <= 0f)
                {
                    PlayOneShot(alarmClip);
                    alarmCooldown = 2f;
                }
            }
            else
            {
                progress += Time.deltaTime;
                alarmCooldown = 0f;
            }

            if (!halfwayPlayed && progress >= uploadDuration * 0.5f)
            {
                halfwayPlayed = true;
                QueueCall(halfwayLines);
            }

            UpdateUI();
            UpdateTerminalFlash();

            if (terminalHP <= 0f)
            {
                yield return Fail();
                yield break;
            }

            yield return null;
        }

        yield return Success();
    }

    private void StartPhase(Phase phase)
    {
        SetObjects(phase.activateOnStart, true);
        QueueCall(phase.callLines);

        if (phase.groups == null) return;
        foreach (SpawnGroup group in phase.groups)
            if (group != null && group.enemyPrefab != null && group.count > 0)
                StartCoroutine(SpawnGroupRoutine(group));
    }

    private IEnumerator SpawnGroupRoutine(SpawnGroup group)
    {
        for (int i = 0; i < group.count; i++)
        {
            while (state == State.Running && AliveCount() >= maxEnemiesAlive)
                yield return null;
            if (state != State.Running) yield break;

            int[] idx = group.spawnPointIndices;
            int pointIndex = (idx != null && idx.Length > 0) ? idx[i % idx.Length] : 0;
            if (spawnPoints == null || pointIndex < 0 || pointIndex >= spawnPoints.Length || spawnPoints[pointIndex].point == null)
            {
                Debug.LogWarning($"DefenseRoom: Spawn Point {pointIndex} fehlt!", this);
                yield break;
            }

            SpawnPoint sp = spawnPoints[pointIndex];
            StartCoroutine(OpenDoorBriefly(sp));
            Spawn(group, sp.point.position);

            yield return new WaitForSeconds(Mathf.Max(0.1f, group.interval));
        }
    }

    private void Spawn(SpawnGroup group, Vector3 position)
    {
        GameObject go = Instantiate(group.enemyPrefab, position, Quaternion.identity);
        enemies.Add((go, group.saboteur));
        EnemySpawn.NotifyEnemySpawned(go);   // Modifier & Co. wie bei normalen Wellen

        EnemyLife life = go.GetComponent<EnemyLife>();
        if (life != null)
            life.OnDeath += () => enemies.RemoveAll(e => e.go == go);

        EnemyChase chase = go.GetComponent<EnemyChase>();
        EnemyFollow follow = go.GetComponent<EnemyFollow>();

        if (chase != null) chase.moveSpeed *= group.speedMultiplier;
        if (follow != null) follow.speed *= group.speedMultiplier;

        if (group.saboteur)
        {
            if (chase != null) chase.targetOverride = transform;
            if (follow != null) follow.player = transform;   // vor Start() gesetzt, wird dort nicht ueberschrieben
        }
    }

    private IEnumerator OpenDoorBriefly(SpawnPoint sp)
    {
        if (sp.doorRenderer == null || sp.openSprite == null) yield break;
        sp.doorRenderer.sprite = sp.openSprite;
        yield return new WaitForSeconds(doorOpenTime);
        if (sp.closedSprite != null) sp.doorRenderer.sprite = sp.closedSprite;
    }

    private int CountSaboteursAtTerminal()
    {
        enemies.RemoveAll(e => e.go == null);
        int n = 0;
        foreach (var e in enemies)
            if (e.saboteur && Vector2.Distance(e.go.transform.position, transform.position) <= saboteurRadius)
                n++;
        return n;
    }

    private int AliveCount()
    {
        enemies.RemoveAll(e => e.go == null);
        return enemies.Count;
    }

    // ── Sieg / Niederlage ───────────────────────────────────

    private IEnumerator Success()
    {
        state = State.Done;
        contested = false;
        progress = uploadDuration;
        UpdateUI();
        StopLoop();
        if (terminalRenderer != null) terminalRenderer.color = Color.white;
        SetTerminalSprite(readySprite);

        PlayOneShot(empClip);
        StartCoroutine(EmpEffect());
        KillEnemiesInRadius();

        bool bonus = terminalHP / maxTerminalHP >= bonusThreshold;
        SaveSystem.MarkCleared(saveId);
        if (bonus) SaveSystem.MarkCleared(saveId + "#bonus");

        if (rewardChest != null) rewardChest.SetActive(true);
        if (bonus && bonusChest != null) bonusChest.SetActive(true);
        SetObjects(closeDuringDefense, false);

        yield return new WaitForSeconds(0.8f);
        PlayOneShot(successJingle);
        QueueCall(successLines);

        yield return PanCameraToExit();

        yield return new WaitForSeconds(2f);
        if (uiRoot != null) uiRoot.SetActive(false);
    }

    private IEnumerator Fail()
    {
        state = State.Failed;
        StopLoop();
        if (terminalRenderer != null) terminalRenderer.color = Color.white;
        SetTerminalSprite(damagedSprite);
        PlayOneShot(failClip);
        QueueCall(failLines);
        if (disturbedText != null) disturbedText.text = "TERMINAL DESTROYED";

        yield return new WaitForSeconds(3.5f);

        string scene = SceneManager.GetActiveScene().name;
        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.TransitionToScene(scene);
        else
            SceneManager.LoadScene(scene);
    }

    private void KillEnemiesInRadius()
    {
        foreach (EnemyLife life in FindObjectsByType<EnemyLife>(FindObjectsSortMode.None))
        {
            if (life == null || Vector2.Distance(life.transform.position, transform.position) > empRadius) continue;
            life.invulnerable = false;
            life.TakeDamage(999999);
        }
        enemies.Clear();
    }

    private IEnumerator EmpEffect()
    {
        if (empSprite == null) yield break;

        GameObject ring = new GameObject("EMP");
        ring.transform.position = transform.position;
        SpriteRenderer sr = ring.AddComponent<SpriteRenderer>();
        sr.sprite = empSprite;
        sr.sortingOrder = 500;

        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, empDuration))
        {
            float s = Mathf.Lerp(0.5f, empMaxScale, t);
            ring.transform.localScale = new Vector3(s, s, 1f);
            sr.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        Destroy(ring);
    }

    // ── Exit + Kamerafahrt (gleiches Vorgehen wie EnemySpawn) ──

    private IEnumerator PanCameraToExit()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null || exitWorldPosition == null)
        {
            RemoveExitTiles();
            yield break;
        }

        exitCameraPanActive = true;
        SetPlayerLocked(true);
        Transform camT = mainCamera.transform;
        Vector3 localStart = camT.localPosition;   // Kamera haengt am Spieler
        float startSize = mainCamera.orthographicSize;
        Transform target = cameraPanTarget != null ? cameraPanTarget : exitWorldPosition;

        try
        {
            Vector3 from = camT.position;
            Vector3 to = new Vector3(target.position.x, target.position.y, from.z);
            yield return MoveCamera(from, to, startSize, exitZoomSize > 0f ? exitZoomSize : startSize);

            RemoveExitTiles();
            yield return new WaitForSeconds(cameraHoldTime);

            Vector3 back = camT.parent != null ? camT.parent.TransformPoint(localStart) : from;
            yield return MoveCamera(camT.position, back, mainCamera.orthographicSize, startSize);
        }
        finally
        {
            if (mainCamera != null)
            {
                camT.localPosition = localStart;
                mainCamera.orthographicSize = startSize;
            }

            SetPlayerLocked(false);
            exitCameraPanActive = false;
        }
    }

    private IEnumerator MoveCamera(Vector3 from, Vector3 to, float sizeFrom, float sizeTo)
    {
        float duration = Mathf.Max(0.01f, cameraPanDuration);
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            mainCamera.transform.position = Vector3.Lerp(from, to, e);
            if (mainCamera.orthographic) mainCamera.orthographicSize = Mathf.Lerp(sizeFrom, sizeTo, e);
            yield return null;
        }
        mainCamera.transform.position = to;
        if (mainCamera.orthographic) mainCamera.orthographicSize = sizeTo;
    }

    private void RemoveExitTiles()
    {
        if (exitTilemap == null || exitWorldPosition == null) return;
        Vector3Int center = exitTilemap.WorldToCell(exitWorldPosition.position);
        for (int x = 0; x < exitWidth; x++)
            for (int y = 0; y < exitHeight; y++)
                exitTilemap.SetTile(new Vector3Int(center.x + x, center.y + y, center.z), null);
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

    // ── Anzeige, Sound, Anrufe ──────────────────────────────

    private void UpdateUI()
    {
        float p = Mathf.Clamp01(progress / Mathf.Max(0.01f, uploadDuration));
        float hp = Mathf.Clamp01(terminalHP / Mathf.Max(0.01f, maxTerminalHP));

        if (uploadText != null) uploadText.text = "UPLOAD " + Mathf.FloorToInt(p * 100f) + " %";
        if (uploadFill != null) uploadFill.fillAmount = p;
        if (hpFill != null)
        {
            hpFill.fillAmount = hp;
            bool low = hp < 0.3f;
            float blink = low ? Mathf.PingPong(Time.time * 4f, 1f) : 0f;
            hpFill.color = Color.Lerp(low ? hpLowColor : hpColor, Color.white, blink * 0.5f);
        }
        if (disturbedText != null)
        {
            disturbedText.gameObject.SetActive(contested);
            if (contested)
            {
                disturbedText.text = "UPLOAD DISRUPTED";
                Color c = disturbedText.color;
                c.a = 0.4f + 0.6f * Mathf.PingPong(Time.time * 3f, 1f);
                disturbedText.color = c;
            }
        }
    }

    private void UpdateTerminalFlash()
    {
        if (terminalRenderer == null) return;
        terminalRenderer.color = contested
            ? Color.Lerp(Color.white, new Color(1f, 0.45f, 0.4f), Mathf.PingPong(Time.time * 4f, 1f))
            : Color.white;
    }

    private void SetTerminalSprite(Sprite s)
    {
        if (terminalRenderer != null && s != null) terminalRenderer.sprite = s;
    }

    private void SetObjects(GameObject[] objects, bool active)
    {
        if (objects == null) return;
        foreach (GameObject o in objects)
            if (o != null) o.SetActive(active);
    }

    private void StartLoop()
    {
        if (uploadLoop == null) return;
        if (loopSource == null)
        {
            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.playOnAwake = false;
            loopSource.loop = true;
            loopSource.spatialBlend = 0f;
        }
        loopSource.clip = uploadLoop;
        loopSource.volume = volume * 0.6f;
        loopSource.Play();
    }

    private void StopLoop()
    {
        if (loopSource != null) loopSource.Stop();
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (clip != null) EnemySound.GetSource(this).PlayOneShot(clip, volume);
    }

    // Anrufe nacheinander abspielen, nicht uebereinander
    private void QueueCall(TutorialManager.CallLine[] lines)
    {
        if (callManager == null || lines == null || lines.Length == 0) return;
        callQueue.Enqueue(lines);
        if (!callRunning) StartCoroutine(CallLoop());
    }

    private IEnumerator CallLoop()
    {
        callRunning = true;
        while (callQueue.Count > 0)
            yield return callManager.PlayPart(callQueue.Dequeue(), false, false, false);
        callRunning = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, saboteurRadius);
        Gizmos.color = new Color(0.25f, 0.9f, 0.8f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, empRadius);
        if (spawnPoints == null) return;
        Gizmos.color = Color.yellow;
        foreach (SpawnPoint sp in spawnPoints)
            if (sp != null && sp.point != null)
                Gizmos.DrawWireCube(sp.point.position, Vector3.one * 0.6f);
    }
}