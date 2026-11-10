using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class StageRandomizer : MonoBehaviour
{
    public static StageRandomizer Instance;

    [Header("Default Scene (Penalty / Reset to Stage 1)")]
    [Tooltip("The exact name of Stage 1 to reset to when the player takes the wrong door.")]
    [SerializeField] private string defaultStageName = "Stage1";

    [Header("Random Pool of Stages")]
    [Tooltip("List of scene names the player can be sent to when choosing the correct door.")]
    [SerializeField] private List<string> stageSceneNames = new List<string>();

    [Header("Anomaly Progress Tracking")]
    [SerializeField] private int currentStreak = 0;
    public int CurrentStreak => currentStreak;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Loads a scene by its name
    public void LoadStage(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("[StageRandomizer] Scene name is empty or not set!");
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.LogError($"[StageRandomizer] Scene '{sceneName}' cannot be loaded! Make sure it is added to File -> Build Settings.");
        }
    }

    // --- RESET THE LOOP STREAK TO 0 ---
    public void ResetStreak()
    {
        currentStreak = 0;

        // Reset ammo pity count on loop reset
        AmmoSpawnerGroup.consecutiveNoAmmoScenes = 0;

        if (CanvasManager.Instance != null)
        {
            CanvasManager.Instance.UpdateStageCount(currentStreak);
        }
    }

    // 1. Right Door: Pick a random stage from the pool and increment streak
    public void LoadRandomStage()
    {
        currentStreak++;

        if (CanvasManager.Instance != null)
        {
            CanvasManager.Instance.UpdateStageCount(currentStreak);
        }

        if (stageSceneNames == null || stageSceneNames.Count == 0)
        {
            Debug.LogWarning("[StageRandomizer] Stage scene pool is empty! Loading default stage instead.");
            LoadWrongStagePenalty();
            return;
        }

        int randomIndex = Random.Range(0, stageSceneNames.Count);
        string chosenScene = stageSceneNames[randomIndex];

        LoadStage(chosenScene);
    }

    // 2. Wrong Door: Reset streak and return to Stage 1
    public void LoadWrongStagePenalty()
    {
        ResetStreak();
        LoadStage(defaultStageName);
    }
}