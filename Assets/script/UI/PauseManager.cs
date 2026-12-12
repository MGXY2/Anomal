using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }

    [Header("Keybind")]
    public KeyCode pauseKey = KeyCode.Escape;

    [Header("Scene Destination Settings")]
    [Tooltip("The exact name of Stage 1 to reset to when clicking Restart.")]
    public string stage1SceneName = "Stage1";
    public string mainMenuSceneName = "Main Menu";

    [Header("UI References")]
    public GameObject pauseRootPanel;
    public Image blackDimmerImage;
    public RectTransform shatterOverlay;

    [Header("Buttons")]
    public PauseMenuButton resumeButton;
    public PauseMenuButton[] menuButtons;

    [Header("1. Open Transition Settings")]
    public float openDimDuration = 0.3f;
    public float openShakeDuration = 0.25f;
    public float openShakeIntensity = 15f;
    public float buttonSlideDuration = 0.25f;
    public float buttonStaggerDelay = 0.08f;

    [Header("2. Close Transition Settings")]
    public float closeFadeDuration = 0.25f;
    public float closeShakeDuration = 0.6f;
    public float closeShakeIntensity = 12f;

    [Header("3. Dimmer Settings")]
    [Range(0f, 1f)]
    public float dimAlpha = 0.75f;

    [Header("4. Audio")]
    public AudioSource uiAudioSource;
    public AudioClip shatterSFX;
    public AudioClip unpauseSFX;
    public AudioClip buttonSlideSFX;
    public AudioClip buttonHoverSFX;
    public AudioClip buttonClickSFX;

    [Header("Menu Return Audio")]
    [Tooltip("Optional custom sound played when quitting to Main Menu.")]
    public AudioClip toMenuTransitionSFX;

    public bool IsPaused { get; private set; } = false;

    private Vector2 originalShatterPos;
    private Coroutine activeTransition;
    private bool isClosing = false;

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

        if (shatterOverlay != null)
        {
            originalShatterPos = shatterOverlay.anchoredPosition;
        }

        if (pauseRootPanel != null)
        {
            pauseRootPanel.SetActive(false);
        }
    }

    void Update()
    {
        // FIX 1: Immediately block opening pause menu during jumpscare, transitions, or Game Over!
        if (PlayerMove.isJumpscareActive) return;
        if (StageTransitionManager.Instance != null && StageTransitionManager.Instance.IsTransitioning) return;
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver) return;

        if (Input.GetKeyDown(pauseKey))
        {
            if (isClosing) return;

            if (IsPaused)
            {
                if (resumeButton != null)
                {
                    resumeButton.OnPointerClick(null);
                }
                else
                {
                    ResumeGame();
                }
            }
            else
            {
                PauseGame();
            }
        }

        if (Input.GetKeyUp(pauseKey) && !IsPaused)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void PauseGame()
    {
        if (IsPaused || isClosing) return;

        // Double check against jumpscare, transitions, and death
        if (PlayerMove.isJumpscareActive) return;
        if (StageTransitionManager.Instance != null && StageTransitionManager.Instance.IsTransitioning) return;
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver) return;

        IsPaused = true;
        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (activeTransition != null) StopCoroutine(activeTransition);
        activeTransition = StartCoroutine(PauseSequence());
    }

    public void ResumeGame()
    {
        if (!IsPaused || isClosing) return;

        IsPaused = false;
        isClosing = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (activeTransition != null) StopCoroutine(activeTransition);
        activeTransition = StartCoroutine(UnpauseSequence());
    }

    private IEnumerator PauseSequence()
    {
        pauseRootPanel.SetActive(true);

        if (blackDimmerImage != null)
        {
            Color c = blackDimmerImage.color;
            c.a = 0f;
            blackDimmerImage.color = c;
        }

        if (shatterOverlay != null) shatterOverlay.gameObject.SetActive(true);

        foreach (var btn in menuButtons)
        {
            if (btn != null) btn.InstantHide();
        }

        if (uiAudioSource != null && shatterSFX != null)
        {
            uiAudioSource.pitch = 1f;
            uiAudioSource.PlayOneShot(shatterSFX);
        }

        StartCoroutine(ShakeShatterRoutine(openShakeDuration, openShakeIntensity));
        StartCoroutine(FadeDimmer(0f, dimAlpha, openDimDuration));

        bool playedWhoosh = false;

        for (int i = 0; i < menuButtons.Length; i++)
        {
            if (menuButtons[i] == null) continue;

            if (!playedWhoosh && uiAudioSource != null && buttonSlideSFX != null)
            {
                uiAudioSource.pitch = 1f;
                uiAudioSource.PlayOneShot(buttonSlideSFX);
                playedWhoosh = true;
            }

            menuButtons[i].AnimateIn(buttonSlideDuration);

            float delayTimer = 0f;
            while (delayTimer < buttonStaggerDelay)
            {
                delayTimer += Time.unscaledDeltaTime;
                yield return null;
            }
        }
    }

    private IEnumerator UnpauseSequence()
    {
        foreach (var btn in menuButtons)
        {
            if (btn == null) continue;
            CanvasGroup cg = btn.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.blocksRaycasts = false;
                cg.interactable = false;
            }
        }

        if (uiAudioSource != null)
        {
            if (unpauseSFX != null)
            {
                uiAudioSource.pitch = 1f;
                uiAudioSource.PlayOneShot(unpauseSFX);
            }
            else if (shatterSFX != null)
            {
                uiAudioSource.pitch = -1.2f;
                uiAudioSource.time = shatterSFX.length - 0.05f;
                uiAudioSource.clip = shatterSFX;
                uiAudioSource.Play();
            }
        }

        StartCoroutine(ShakeShatterRoutine(closeShakeDuration, closeShakeIntensity));

        float totalCloseTime = Mathf.Max(closeFadeDuration, closeShakeDuration);
        float fadeTime = Mathf.Min(closeFadeDuration, totalCloseTime);
        float delayBeforeFade = totalCloseTime - fadeTime;

        float elapsed = 0f;
        while (elapsed < delayBeforeFade)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        float fadeElapsed = 0f;
        Color initialDimmer = blackDimmerImage != null ? blackDimmerImage.color : Color.clear;

        while (fadeElapsed < fadeTime)
        {
            fadeElapsed += Time.unscaledDeltaTime;
            float t = fadeElapsed / fadeTime;

            if (blackDimmerImage != null)
            {
                Color c = blackDimmerImage.color;
                c.a = Mathf.Lerp(initialDimmer.a, 0f, t);
                blackDimmerImage.color = c;
            }

            foreach (var btn in menuButtons)
            {
                if (btn == null) continue;
                CanvasGroup cg = btn.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = Mathf.Lerp(1f, 0f, t);
            }

            yield return null;
        }

        if (shatterOverlay != null) shatterOverlay.gameObject.SetActive(false);
        pauseRootPanel.SetActive(false);

        Time.timeScale = 1f;
        isClosing = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private IEnumerator ShakeShatterRoutine(float duration, float intensity)
    {
        if (shatterOverlay == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            Vector2 randomOffset = Random.insideUnitCircle * intensity;
            shatterOverlay.anchoredPosition = originalShatterPos + randomOffset;
            yield return null;
        }

        shatterOverlay.anchoredPosition = originalShatterPos;
    }

    private IEnumerator FadeDimmer(float startA, float targetA, float duration)
    {
        if (blackDimmerImage == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(startA, targetA, elapsed / duration);
            Color c = blackDimmerImage.color;
            c.a = a;
            blackDimmerImage.color = c;
            yield return null;
        }

        Color finalColor = blackDimmerImage.color;
        finalColor.a = targetA;
        blackDimmerImage.color = finalColor;
    }

    // --- BUTTON ACTIONS ---
    public void OnClickResume()
    {
        ResumeGame();
    }

    public void OnClickRestart()
    {
        IsPaused = false;
        isClosing = false;

        if (StageRandomizer.Instance != null)
        {
            StageRandomizer.Instance.ResetStreak();
        }

        foreach (var btn in menuButtons)
        {
            if (btn != null)
            {
                CanvasGroup cg = btn.GetComponent<CanvasGroup>();
                if (cg != null) cg.blocksRaycasts = false;
            }
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        StartCoroutine(HidePausePanelUnderBlack(0.3f));

        if (StageTransitionManager.Instance != null)
        {
            StageTransitionManager.Instance.stage1SceneName = stage1SceneName;
            StageTransitionManager.Instance.StartTransition(false);
        }
        else if (StageRandomizer.Instance != null)
        {
            StageRandomizer.Instance.LoadStage(stage1SceneName);
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(stage1SceneName);
        }
    }

    private IEnumerator HidePausePanelUnderBlack(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (pauseRootPanel != null) pauseRootPanel.SetActive(false);
    }

    // Returns to the Main Menu and cleans up in-game singletons
    public void OnClickMainMenu()
    {
        IsPaused = false;
        isClosing = false;

        // 1. Block button clicks immediately
        foreach (var btn in menuButtons)
        {
            if (btn != null)
            {
                CanvasGroup cg = btn.GetComponent<CanvasGroup>();
                if (cg != null) cg.blocksRaycasts = false;
            }
        }

        // 2. FIX: Do NOT abruptly pop off! Hide smoothly UNDER the black fade
        StartCoroutine(HidePausePanelUnderBlack(0.35f));

        // 3. Trigger the transition
        if (StageTransitionManager.Instance != null)
        {
            StageTransitionManager.Instance.TransitionToMainMenu(mainMenuSceneName, toMenuTransitionSFX);
        }
        else
        {
            CleanupGameplaySingletons();
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    // Quits game (both in standalone build and Unity Editor)
    public void OnClickQuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void CleanupGameplaySingletons()
    {
        if (PlayerMove.Instance != null) Destroy(PlayerMove.Instance.gameObject);
        if (CanvasManager.Instance != null) Destroy(CanvasManager.Instance.gameObject);
        if (EnemyManager.Instance != null) Destroy(EnemyManager.Instance.gameObject);
        if (StageRandomizer.Instance != null) StageRandomizer.Instance.ResetStreak();
    }
}