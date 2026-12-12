using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance { get; private set; }

    [Header("Visual Root Panel (Only this gets disabled)")]
    [Tooltip("The child panel holding all visuals. Only THIS gets hidden so the AudioSource stays playing!")]
    public GameObject gameOverRootPanel;
    public Image blackFadeImage;

    [Header("Monster Flash")]
    public MonsterLampAI monsterLampAI;

    [Header("Shatter Overlays (3 Overlays)")]
    public RectTransform shatterOverlay1;
    public RectTransform shatterOverlay2;
    public RectTransform shatterOverlay3;

    [Header("1. Multi-Part Title Sequence")]
    public CanvasGroup[] titleParts;
    public float pauseBeforeTitle = 0.4f;
    public float titlePartFadeDuration = 0.35f;
    public float pauseBetweenTitleParts = 0.25f;

    [Header("2. Explanation Text & Buttons")]
    public CanvasGroup explanationCanvasGroup;
    public TextMeshProUGUI explanationTMP;
    public PauseMenuButton retryButton;
    public PauseMenuButton mainMenuButton;

    public float pauseBeforeExplanation = 0.35f;
    public float explanationFadeDuration = 0.4f;

    public float pauseBeforeButtons = 0.35f;
    public float buttonFadeDuration = 0.3f;
    public float buttonStaggerDelay = 0.15f;

    [Header("3. Content Sound Effects")]
    public AudioClip titleFirstPartSFX;
    public AudioClip explanationSFX;
    public AudioClip buttonFirstSFX;

    [Header("4. Death Sequence Shatter Timings")]
    public float fastBlackFadeDuration = 0.15f;
    public float shatter1ShakeDuration = 0.3f;
    public float shatter1ShakeIntensity = 18f;
    public AudioClip shatter1SFX;
    [Range(0.5f, 2f)] public float shatter1Pitch = 1.0f;

    [Header("5. Retry Sequence Timings")]
    public float contentFadeOutDuration = 0.25f;
    public float holdBeforeShatter2 = 0.3f;

    [Header("Retry - Shatter 2")]
    public float shatter2ShakeDuration = 0.3f;
    public float shatter2PauseDuration = 0.35f;
    public float shatter2ShakeIntensity = 22f;
    public AudioClip shatter2SFX;
    [Range(0.5f, 2f)] public float shatter2Pitch = 1.35f;

    [Header("Retry - Shatter 3")]
    public float shatter3ShakeDuration = 0.35f;
    public float shatter3PauseDuration = 0.4f;
    public float shatter3ShakeIntensity = 28f;
    public AudioClip shatter3SFX;
    [Range(0.5f, 2f)] public float shatter3Pitch = 1.6f;

    [Header("Retry - Final Climax")]
    public float preClimaxBlankHold = 0.3f;
    public AudioClip loudFinalShatterSFX;
    public float postClimaxBlankHold = 0.6f;
    public float sceneFadeInDuration = 0.5f;

    [Header("6. Scene Destination Settings")]
    public bool resetToStage1OnRetry = true;
    public string stage1SceneName = "Stage1";
    public string mainMenuSceneName = "MainMenu";

    [Header("Audio Output (Must NOT be inside GameOverRootPanel)")]
    [Tooltip("Dedicated AudioSource outside the Root Panel so it never cuts off when the panel hides.")]
    public AudioSource uiAudioSource;

    [Header("Menu Return Audio")]
    [Tooltip("Optional custom sound played when returning to Main Menu from Game Over.")]
    public AudioClip toMenuTransitionSFX;

    public bool IsGameOver { get; private set; } = false;

    private Vector2 origin1, origin2, origin3;
    private bool isRetrying = false;
    private Dictionary<string, int> monsterDeathCounts = new Dictionary<string, int>();

    

    private void Awake()
    {
        // 1. Keep the Canvas root alive across all scene transitions
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Configure 2D Audio
        if (uiAudioSource != null)
        {
            uiAudioSource.spatialBlend = 0f;
            uiAudioSource.playOnAwake = false;
        }

        if (shatterOverlay1 != null) origin1 = shatterOverlay1.anchoredPosition;
        if (shatterOverlay2 != null) origin2 = shatterOverlay2.anchoredPosition;
        if (shatterOverlay3 != null) origin3 = shatterOverlay3.anchoredPosition;

        // ONLY hide the visual child panel, keep the Canvas and AudioSource active!
        if (gameOverRootPanel != null) gameOverRootPanel.SetActive(false);
    }

    public void TriggerGameOver(IMonster killerEnemy = null)
    {
        if (IsGameOver) return;
        IsGameOver = true;

        if (monsterLampAI != null)
        {
            monsterLampAI.StopFlash();
        }
        MonsterLampAI.StopAllFlashes();

        Enemy.MuteAllEnemies();
        EnemyMovement.MuteAllPhantoms();

        if (PlayerMove.Instance != null)
        {
            Gun gun = PlayerMove.Instance.GetComponentInChildren<Gun>();
            if (gun != null) gun.ResetGun();
        }

        // ONLY enable the visual child panel
        if (gameOverRootPanel != null) gameOverRootPanel.SetActive(true);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        string textToDisplay = "You succumbed to the anomaly...";

        if (killerEnemy != null)
        {
            string id = string.IsNullOrEmpty(killerEnemy.MonsterID) ? "UnknownAnomaly" : killerEnemy.MonsterID;

            if (!monsterDeathCounts.ContainsKey(id))
            {
                monsterDeathCounts[id] = 0;
            }

            int deathCount = monsterDeathCounts[id];
            textToDisplay = killerEnemy.GetDeathExplanation(deathCount);

            monsterDeathCounts[id] = deathCount + 1;
        }

        if (explanationTMP != null)
        {
            explanationTMP.text = textToDisplay;
        }

        StartCoroutine(GameOverSequence());
    }

    private IEnumerator GameOverSequence()
    {
        if (blackFadeImage != null)
        {
            Color c = blackFadeImage.color;
            c.a = 0f;
            blackFadeImage.color = c;
        }

        if (shatterOverlay1 != null) shatterOverlay1.gameObject.SetActive(false);
        if (shatterOverlay2 != null) shatterOverlay2.gameObject.SetActive(false);
        if (shatterOverlay3 != null) shatterOverlay3.gameObject.SetActive(false);

        if (titleParts != null)
        {
            foreach (var part in titleParts)
            {
                if (part != null) part.alpha = 0f;
            }
        }

        if (explanationCanvasGroup != null) explanationCanvasGroup.alpha = 0f;
        if (retryButton != null) retryButton.InstantHide();
        if (mainMenuButton != null) mainMenuButton.InstantHide();

        // 1. Fast fade to black + Shatter 1
        StartCoroutine(FadeImageAlpha(blackFadeImage, 0f, 1f, fastBlackFadeDuration));
        if (shatterOverlay1 != null) shatterOverlay1.gameObject.SetActive(true);

        PlaySFX(shatter1SFX, shatter1Pitch);
        yield return StartCoroutine(ShakeRoutine(shatterOverlay1, origin1, shatter1ShakeDuration, shatter1ShakeIntensity));

        // 2. Title parts in sequence
        yield return new WaitForSecondsRealtime(pauseBeforeTitle);

        if (titleParts != null)
        {
            for (int i = 0; i < titleParts.Length; i++)
            {
                if (titleParts[i] != null)
                {
                    if (i == 0) PlaySFX(titleFirstPartSFX, 1f);

                    yield return StartCoroutine(FadeCanvasGroup(titleParts[i], 0f, 1f, titlePartFadeDuration));

                    if (i < titleParts.Length - 1)
                    {
                        yield return new WaitForSecondsRealtime(pauseBetweenTitleParts);
                    }
                }
            }
        }

        // 3. Explanation text
        yield return new WaitForSecondsRealtime(pauseBeforeExplanation);
        PlaySFX(explanationSFX, 1f);
        yield return StartCoroutine(FadeCanvasGroup(explanationCanvasGroup, 0f, 1f, explanationFadeDuration));

        // 4. Buttons in sequence
        yield return new WaitForSecondsRealtime(pauseBeforeButtons);

        if (retryButton != null)
        {
            PlaySFX(buttonFirstSFX, 1f);
            retryButton.FadeInOnly(buttonFadeDuration);
        }

        yield return new WaitForSecondsRealtime(buttonStaggerDelay);

        if (mainMenuButton != null)
        {
            mainMenuButton.FadeInOnly(buttonFadeDuration);
        }
    }

    public void OnClickRetry()
    {
        if (isRetrying) return;
        StartCoroutine(RetryRoutine());
    }

    private IEnumerator RetryRoutine()
    {
        isRetrying = true;

        if (retryButton != null) retryButton.GetComponent<CanvasGroup>().blocksRaycasts = false;
        if (mainMenuButton != null) mainMenuButton.GetComponent<CanvasGroup>().blocksRaycasts = false;

        // 1. Fade out content (Shatter 1 STAYS VISIBLE)
        if (titleParts != null)
        {
            foreach (var part in titleParts)
            {
                if (part != null) StartCoroutine(FadeCanvasGroup(part, 1f, 0f, contentFadeOutDuration));
            }
        }

        StartCoroutine(FadeCanvasGroup(explanationCanvasGroup, 1f, 0f, contentFadeOutDuration));
        if (retryButton != null) StartCoroutine(FadeCanvasGroup(retryButton.GetComponent<CanvasGroup>(), 1f, 0f, contentFadeOutDuration));
        if (mainMenuButton != null) StartCoroutine(FadeCanvasGroup(mainMenuButton.GetComponent<CanvasGroup>(), 1f, 0f, contentFadeOutDuration));

        yield return new WaitForSecondsRealtime(contentFadeOutDuration);

        // 2. Hold
        yield return new WaitForSecondsRealtime(holdBeforeShatter2);

        // 3. Shatter 2 (Shake + Pause)
        if (shatterOverlay1 != null) shatterOverlay1.gameObject.SetActive(false);
        if (shatterOverlay2 != null) shatterOverlay2.gameObject.SetActive(true);
        PlaySFX(shatter2SFX != null ? shatter2SFX : shatter1SFX, shatter2Pitch);
        yield return StartCoroutine(ShakeRoutine(shatterOverlay2, origin2, shatter2ShakeDuration, shatter2ShakeIntensity));

        yield return new WaitForSecondsRealtime(shatter2PauseDuration);
        if (shatterOverlay2 != null) shatterOverlay2.gameObject.SetActive(false);

        // 4. Shatter 3 (Shake + Pause)
        if (shatterOverlay3 != null) shatterOverlay3.gameObject.SetActive(true);
        PlaySFX(shatter3SFX != null ? shatter3SFX : shatter1SFX, shatter3Pitch);
        yield return StartCoroutine(ShakeRoutine(shatterOverlay3, origin3, shatter3ShakeDuration, shatter3ShakeIntensity));

        yield return new WaitForSecondsRealtime(shatter3PauseDuration);
        if (shatterOverlay3 != null) shatterOverlay3.gameObject.SetActive(false);

        // 5. Pre-climax blank silence
        yield return new WaitForSecondsRealtime(preClimaxBlankHold);

        // 6. Loud final shatter climax (Plays through separate AudioSource!)
        PlaySFX(loudFinalShatterSFX, 1.0f);

        // 7. Post-climax hold in solid black
        yield return new WaitForSecondsRealtime(postClimaxBlankHold);

        // 8. RELOAD SCENE
        string targetScene = resetToStage1OnRetry ? stage1SceneName : SceneManager.GetActiveScene().name;

        if (resetToStage1OnRetry && StageRandomizer.Instance != null)
        {
            if (CanvasManager.Instance != null) CanvasManager.Instance.UpdateStageCount(0);
            StageRandomizer.Instance.ResetStreak();
            StageRandomizer.Instance.LoadStage(targetScene);
        }
        else
        {
            SceneManager.LoadScene(targetScene);
        }

        // Buffer for player repositioning at spawn point
        yield return new WaitForSecondsRealtime(0.2f);

        // FIX: Ensure weapons and flashlight are enabled when fading into the new room!
        if (PlayerMove.Instance != null)
        {
            PlayerMove.Instance.SetWeaponAndLightActive(true);
        }

        // 9. Smoothly fade in from black into the room
        yield return StartCoroutine(FadeImageAlpha(blackFadeImage, 1f, 0f, sceneFadeInDuration));

        // 10. ONLY hide the visual panel! The AudioSource continues ringing out uninterrupted!
        if (gameOverRootPanel != null) gameOverRootPanel.SetActive(false);

        Time.timeScale = 1f;
        IsGameOver = false;
        isRetrying = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OnClickMainMenu()
    {
        if (isRetrying) return;
        if (StageTransitionManager.Instance != null && StageTransitionManager.Instance.IsTransitioning) return;

        // 1. Block further clicks immediately (keeps UI visible during fade)
        if (retryButton != null)
        {
            CanvasGroup cg = retryButton.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.blocksRaycasts = false;
                cg.interactable = false;
            }
        }
        if (mainMenuButton != null)
        {
            CanvasGroup cg = mainMenuButton.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.blocksRaycasts = false;
                cg.interactable = false;
            }
        }

        // 2. Keep gameOverRootPanel active! StageTransitionManager will hide it once black.
        if (StageTransitionManager.Instance != null)
        {
            StageTransitionManager.Instance.TransitionToMainMenu(mainMenuSceneName, toMenuTransitionSFX);
        }
        else
        {
            // Fallback if no transition manager exists
            HideAndResetUnderBlack();
            Time.timeScale = 1f;

            if (PlayerMove.Instance != null) Destroy(PlayerMove.Instance.gameObject);
            if (CanvasManager.Instance != null) Destroy(CanvasManager.Instance.gameObject);
            if (EnemyManager.Instance != null) Destroy(EnemyManager.Instance.gameObject);
            if (StageRandomizer.Instance != null) StageRandomizer.Instance.ResetStreak();

            string menu = !string.IsNullOrEmpty(mainMenuSceneName) ? mainMenuSceneName : "MainMenu";
            SceneManager.LoadScene(menu);
        }
    }

    // Called by StageTransitionManager once the black screen completely covers the view
    public void HideAndResetUnderBlack()
    {
        IsGameOver = false;
        isRetrying = false;
        if (gameOverRootPanel != null) gameOverRootPanel.SetActive(false);
    }

    private void PlaySFX(AudioClip clip, float pitch)
    {
        if (clip != null && uiAudioSource != null)
        {
            uiAudioSource.pitch = pitch;
            uiAudioSource.PlayOneShot(clip);
        }
    }

    private IEnumerator ShakeRoutine(RectTransform target, Vector2 origin, float duration, float intensity)
    {
        if (target == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            Vector2 offset = Random.insideUnitCircle * intensity;
            target.anchoredPosition = origin + offset;
            yield return null;
        }

        target.anchoredPosition = origin;
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float startAlpha, float targetAlpha, float duration)
    {
        if (cg == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            yield return null;
        }

        cg.alpha = targetAlpha;
    }

    private IEnumerator FadeImageAlpha(Image img, float startAlpha, float targetAlpha, float duration)
    {
        if (img == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            Color c = img.color;
            c.a = a;
            img.color = c;
            yield return null;
        }

        Color finalColor = img.color;
        finalColor.a = targetAlpha;
        img.color = finalColor;
    }
}