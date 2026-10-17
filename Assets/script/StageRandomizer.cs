using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class StageRandomizer : MonoBehaviour
{
    public static StageRandomizer Instance;

    [Header("Default Scene (Penalty / Reset to Stage 1)")]
    [Tooltip("The name of Stage 1 to reset to when the player takes the wrong door.")]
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

    public void LoadStage(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("[StageRandomizer] Scene name is empty!");
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.LogError($"[StageRandomizer] Scene '{sceneName}' cannot be loaded! Add it to Build Settings.");
        }
    }

    // 1. Right Door -> Increment streak + Random Stage
    public void LoadRandomStage()
    {
        currentStreak++;

        if (CanvasManager.Instance != null)
        {
            CanvasManager.Instance.UpdateStageCount(currentStreak);
        }

        if (stageSceneNames == null || stageSceneNames.Count == 0)
        {
            Debug.LogWarning("[StageRandomizer] Stage pool is empty! Loading default.");
            LoadWrongStagePenalty();
            return;
        }

        int randomIndex = Random.Range(0, stageSceneNames.Count);
        LoadStage(stageSceneNames[randomIndex]);
    }

    // 2. Wrong Door -> Reset streak to 0 + Return to Stage 1
    public void LoadWrongStagePenalty()
    {
        currentStreak = 0;

        if (CanvasManager.Instance != null)
        {
            CanvasManager.Instance.UpdateStageCount(currentStreak);
        }

        LoadStage(defaultStageName);
    }
}