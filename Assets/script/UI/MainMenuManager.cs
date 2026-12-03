using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    public static MainMenuManager Instance { get; private set; }

    [Header("Scene Routing")]
    [Tooltip("The exact name of Stage 1 to load when clicking Play.")]
    public string firstStageSceneName = "Stage1";

    [Header("Audio")]
    public AudioSource uiAudioSource;
    public AudioClip buttonHoverSFX;
    public AudioClip buttonClickSFX;
    [Tooltip("Optional sound played right as the Play button is pressed (e.g. cinematic drum hit or chime).")]
    public AudioClip gameStartSFX;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (uiAudioSource == null) uiAudioSource = GetComponent<AudioSource>();
        if (uiAudioSource != null)
        {
            uiAudioSource.spatialBlend = 0f; // 2D Audio
            uiAudioSource.playOnAwake = false;
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // --- PLAY BUTTON: TRIGGERS CORRECT TRANSITION ---
    public void OnClickPlay()
    {
        // 1. Reset anomaly loop streak
        if (StageRandomizer.Instance != null)
        {
            StageRandomizer.Instance.ResetStreak();
        }

        // 2. Play the Correct Shatter Transition into Stage 1!
        if (StageTransitionManager.Instance != null)
        {
            StageTransitionManager.Instance.StartGameFromMenu(firstStageSceneName, gameStartSFX);
        }
        else
        {
            // Fallback if transition manager isn't present
            SceneManager.LoadScene(firstStageSceneName);
        }
    }

    // --- QUIT BUTTON ---
    public void OnClickQuit()
    {
        Debug.Log("[MainMenu] Quitting game...");

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}