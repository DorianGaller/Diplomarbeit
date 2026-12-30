using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class AchievementSaveData
{
    public List<int> stats = new List<int>();
    public List<string> unlocked = new List<string>();
}

[DefaultExecutionOrder(-100)]
public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance { get; private set; }
    public event Action<StatType, int> StatChanged;
    public AchievementSaveData Data { get; private set; }

    string FilePath => Path.Combine(Application.persistentDataPath, "stats.json");

    void Awake()
    {
        if (Instance != null)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public int Get(StatType type) => Data.stats[(int)type];

    public void Add(StatType type, int amount = 1)
    {
        Data.stats[(int)type] += amount;
        StatChanged?.Invoke(type, Get(type));
    }

    public void Save() => File.WriteAllText(FilePath, JsonUtility.ToJson(Data));

    void Load()
    {
        Data = File.Exists(FilePath)
            ? JsonUtility.FromJson<AchievementSaveData>(File.ReadAllText(FilePath))
            : new AchievementSaveData();

        // Liste auffüllen, falls neue Statistiken dazugekommen sind
        while (Data.stats.Count < Enum.GetValues(typeof(StatType)).Length)
            Data.stats.Add(0);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Save();
    void OnApplicationQuit() => Save();
}
