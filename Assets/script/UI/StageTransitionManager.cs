using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class StageTransitionManager : MonoBehaviour
{
    public static StageTransitionManager Instance { get; private set; }

    [Header("Scene Destination Settings")]
    [Tooltip("The exact name of Stage 1 to reset to on a wrong choice or restart.")]
    public string stage1SceneName = "Stage1";

    [Header("UI Canvas & Overlays")]
    public GameObject transitionRootCanvas;
    public Image blackFadeImage;
    public RectTransform defaultShatterOverlay;   // Shatter 1 (Common)
    public RectTransform correctShatter2Overlay;  // Shatter 2 (Correct)
    public RectTransform correctShatter3Overlay;  // Shatter 3 (Correct - Final)
    public RectTransform wrongShatterOverlay;     // Shatter 4 (Wrong - Final)

    [Header("1. Fade & Blank Hold Timings")]
    [Tooltip("How fast the screen fades to black at the very start.")]
    public float initialFadeToBlackDuration = 0.25f;

    [Tooltip("Quiet black hold AFTER the initial fade, BEFORE Shatter 1 strikes.")]
    public float initialBlankHold = 0.3f;

    [Tooltip("Quiet pause in pitch black AFTER the final shatter vanishes, BEFORE the climax sound hits.")]
    public float preClimaxBlankHold = 0.25f;

    [Tooltip("Black screen hold while the loud CORRECT glass explosion rings out.")]
    public float correctPostClimaxHold = 0.7f;

    [Tooltip("Black screen hold while the WRONG penalty sound lingers.")]
    public float wrongPostClimaxHold = 0.5f;

    [Tooltip("How fast the black screen fades away into the new room.")]
    public float sceneFadeInDuration = 0.5f;

    [Header("2. Shatter 1 - Default (Common)")]
    public float defaultShakeDuration = 0.25f;
    public float defaultShatterPauseDuration = 0.35f;
    public float defaultShakeIntensity = 12f;
    public AudioClip defaultShatterSFX;
    [Range(0.5f, 2.0f)] public float defaultShatterPitch = 1.0f;

    [Header("3. Correct - Shatter 2")]
    public float correct2ShakeDuration = 0.3f;
    public float correct2PauseDuration = 0.35f;
    public float correct2ShakeIntensity = 20f;
    public AudioClip correct2SFX;
    [Range(0.5f, 2.0f)] public float correct2Pitch = 1.35f;

    [Header("4. Correct - Shatter 3 (Final Correct)")]
    public float correct3ShakeDuration = 0.35f;
    public float correct3PauseDuration = 0.4f;
    public float correct3ShakeIntensity = 28f;
    public AudioClip correct3SFX;
    [Range(0.5f, 2.0f)] public float correct3Pitch = 1.6f;

    [Header("5. Correct - Final Climax Audio")]
    public AudioClip loudFinalShatterSFX;

    [Header("6. Wrong - Shatter 2 (Final Wrong)")]
    public float wrongShakeDuration = 0.35f;
    public float wrongPauseDuration = 0.4f;
    public float wrongShakeIntensity = 18f;
    public AudioClip wrong2SFX;
    [Range(0.5f, 2.0f)] public float wrong2Pitch = 1.15f;

    [Header("7. Wrong - Final Climax Audio")]
    public AudioClip wrongPenaltySFX;

    [Header("8. Main Menu Return Settings")]
    [Tooltip("Audio played when returning to the Main Menu from Pause or Game Over.")]
    public AudioClip menuReturnSFX;

    [Tooltip("How fast the screen fades to black over the pause or game over menu.")]
    public float menuFadeOutDuration = 0.4f;
    [Tooltip("1. Initial pause in pure black BEFORE the sound begins.")]
    public float menuInitialDelay = 0.3f;
    [Tooltip("2. If true, automatically waits for the entire audio clip to finish playing.")]
    public bool waitForAudioToFinish = true;
    [Tooltip("Fallback sound duration if no audio clip is assigned.")]
    public float fallbackAudioDuration = 1.0f;
    [Tooltip("3. Follow-up pause in pure black AFTER the audio finishes before loading the Main Menu.")]
    public float menuFollowUpDelay = 0.4f;

    [Tooltip("How fast the black screen fades away to reveal the Main Menu.")]
    public float menuFadeInDuration = 0.5f;

    [Header("Audio Output")]
    public AudioSource transitionAudioSource;

    public bool IsTransitioning { get; private set; } = false;

    private Vector2 defaultOrigin, correct2Origin, correct3Origin, wrongOrigin;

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
            return;
        }

        if (defaultShatterOverlay != null) defaultOrigin = defaultShatterOverlay.anchoredPosition;
        if (correctShatter2Overlay != null) correct2Origin = correctShatter2Overlay.anchoredPosition;
        if (correctShatter3Overlay != null) correct3Origin = correctShatter3Overlay.anchoredPosition;
        if (wrongShatterOverlay != null) wrongOrigin = wrongShatterOverlay.anchoredPosition;

        HideAllOverlays();
        if (transitionRootCanvas != null) transitionRootCanvas.SetActive(false);
    }

    private void HideAllOverlays()
    {
        if (defaultShatterOverlay != null) defaultShatterOverlay.gameObject.SetActive(false);
        if (correctShatter2Overlay != null) correctShatter2Overlay.gameObject.SetActive(false);
        if (correctShatter3Overlay != null) correctShatter3Overlay.gameObject.SetActive(false);
        if (wrongShatterOverlay != null) wrongShatterOverlay.gameObject.SetActive(false);
    }

    public void StartTransition(bool isCorrect, AudioClip doorEnterSFX = null)
    {
        if (IsTransitioning) return;
        StartCoroutine(TransitionRoutine(isCorrect, doorEnterSFX));
    }

    private IEnumerator TransitionRoutine(bool isCorrect, AudioClip doorEnterSFX = null)
    {
        IsTransitioning = true;

        // 1. Freeze game time and show canvas
        Time.timeScale = 0f;
        if (transitionRootCanvas != null) transitionRootCanvas.SetActive(true);
        HideAllOverlays();

        // 2. Play the unique door / closet sound right as the player presses E!
        if (doorEnterSFX != null)
        {
            PlaySFX(doorEnterSFX, 1.0f);
        }

        // 3. Initial fade to solid black
        yield return StartCoroutine(FadeBlackImage(0f, 1f, initialFadeToBlackDuration));

        // 4. Initial quiet blank hold
        yield return new WaitForSecondsRealtime(initialBlankHold);

        if (PlayerMove.Instance != null)
        {
            Gun gun = PlayerMove.Instance.GetComponentInChildren<Gun>();
            if (gun != null) gun.ResetGun();
        }

        // 4. SHATTER 1 (Default / Common)
        if (defaultShatterOverlay != null) defaultShatterOverlay.gameObject.SetActive(true);
        PlaySFX(defaultShatterSFX, defaultShatterPitch);
        yield return StartCoroutine(ShakeRoutine(defaultShatterOverlay, defaultOrigin, defaultShakeDuration, defaultShakeIntensity));

        // Pause on Shatter 1
        yield return new WaitForSecondsRealtime(defaultShatterPauseDuration);
        if (defaultShatterOverlay != null) defaultShatterOverlay.gameObject.SetActive(false);

        // 5. BRANCHING: CORRECT vs WRONG
        if (isCorrect)
        {
            // --- CORRECT BRANCH ---
            if (correctShatter2Overlay != null) correctShatter2Overlay.gameObject.SetActive(true);
            AudioClip clip2 = correct2SFX != null ? correct2SFX : defaultShatterSFX;
            PlaySFX(clip2, correct2Pitch);
            yield return StartCoroutine(ShakeRoutine(correctShatter2Overlay, correct2Origin, correct2ShakeDuration, correct2ShakeIntensity));

            yield return new WaitForSecondsRealtime(correct2PauseDuration);
            if (correctShatter2Overlay != null) correctShatter2Overlay.gameObject.SetActive(false);

            if (correctShatter3Overlay != null) correctShatter3Overlay.gameObject.SetActive(true);
            PlaySFX(correct3SFX, correct3Pitch);
            yield return StartCoroutine(ShakeRoutine(correctShatter3Overlay, correct3Origin, correct3ShakeDuration, correct3ShakeIntensity));

            yield return new WaitForSecondsRealtime(correct3PauseDuration);
            if (correctShatter3Overlay != null) correctShatter3Overlay.gameObject.SetActive(false);

            yield return new WaitForSecondsRealtime(preClimaxBlankHold);
            PlaySFX(loudFinalShatterSFX, 1.0f);
            yield return new WaitForSecondsRealtime(correctPostClimaxHold);

            // Load next random room
            if (StageRandomizer.Instance != null)
            {
                StageRandomizer.Instance.LoadRandomStage();
            }
        }
        else
        {
            // --- WRONG BRANCH (Also used by Pause Menu Restart) ---
            if (wrongShatterOverlay != null) wrongShatterOverlay.gameObject.SetActive(true);
            AudioClip clipWrong = wrong2SFX != null ? wrong2SFX : defaultShatterSFX;
            PlaySFX(clipWrong, wrong2Pitch);
            yield return StartCoroutine(ShakeRoutine(wrongShatterOverlay, wrongOrigin, wrongShakeDuration, wrongShakeIntensity));

            yield return new WaitForSecondsRealtime(wrongPauseDuration);
            if (wrongShatterOverlay != null) wrongShatterOverlay.gameObject.SetActive(false);

            yield return new WaitForSecondsRealtime(preClimaxBlankHold);
            PlaySFX(wrongPenaltySFX, 1.0f);
            yield return new WaitForSecondsRealtime(wrongPostClimaxHold);

            // Reset streak to 0 and load Stage 1!
            if (StageRandomizer.Instance != null)
            {
                // FIX: Physically resets the internal counter in StageRandomizer!
                StageRandomizer.Instance.ResetStreak();
                StageRandomizer.Instance.LoadStage(stage1SceneName);
            }
            else
            {
                SceneManager.LoadScene(stage1SceneName);
            }
        }

        // 6. Buffer for player spawn repositioning
        yield return new WaitForSecondsRealtime(0.15f);

        // FIX: Re-bind to the active camera before fade-in
        RebindCamera();

        // 7. Fade back in into Stage 1
        yield return StartCoroutine(FadeBlackImage(1f, 0f, sceneFadeInDuration));

        // 8. Restore time and controls
        if (transitionRootCanvas != null) transitionRootCanvas.SetActive(false);
        Time.timeScale = 1f;
        IsTransitioning = false;
    }

    private void PlaySFX(AudioClip clip, float pitch)
    {
        if (clip != null && transitionAudioSource != null)
        {
            transitionAudioSource.pitch = pitch;
            transitionAudioSource.PlayOneShot(clip);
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

    private IEnumerator FadeBlackImage(float startAlpha, float targetAlpha, float duration)
    {
        if (blackFadeImage == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            Color c = blackFadeImage.color;
            c.a = a;
            blackFadeImage.color = c;
            yield return null;
        }

        Color finalColor = blackFadeImage.color;
        finalColor.a = targetAlpha;
        blackFadeImage.color = finalColor;
    }

    // Starts the game from Main Menu using the full Correct Transition sequence
    public void StartGameFromMenu(string targetSceneName, AudioClip startSound = null)
    {
        if (IsTransitioning) return;
        StartCoroutine(GameStartRoutine(targetSceneName, startSound));
    }

    private IEnumerator GameStartRoutine(string targetSceneName, AudioClip startSound)
    {
        IsTransitioning = true;
        Time.timeScale = 0f;

        if (transitionRootCanvas != null) transitionRootCanvas.SetActive(true);
        HideAllOverlays();

        if (startSound != null)
        {
            PlaySFX(startSound, 1.0f);
        }

        // 1. Initial fade to solid black
        yield return StartCoroutine(FadeBlackImage(0f, 1f, initialFadeToBlackDuration));

        // 2. Initial quiet blank hold
        yield return new WaitForSecondsRealtime(initialBlankHold);

        // 3. SHATTER 1 (Default)
        if (defaultShatterOverlay != null) defaultShatterOverlay.gameObject.SetActive(true);
        PlaySFX(defaultShatterSFX, defaultShatterPitch);
        yield return StartCoroutine(ShakeRoutine(defaultShatterOverlay, defaultOrigin, defaultShakeDuration, defaultShakeIntensity));

        yield return new WaitForSecondsRealtime(defaultShatterPauseDuration);
        if (defaultShatterOverlay != null) defaultShatterOverlay.gameObject.SetActive(false);

        // 4. SHATTER 2 (Correct)
        if (correctShatter2Overlay != null) correctShatter2Overlay.gameObject.SetActive(true);
        AudioClip clip2 = correct2SFX != null ? correct2SFX : defaultShatterSFX;
        PlaySFX(clip2, correct2Pitch);
        yield return StartCoroutine(ShakeRoutine(correctShatter2Overlay, correct2Origin, correct2ShakeDuration, correct2ShakeIntensity));

        yield return new WaitForSecondsRealtime(correct2PauseDuration);
        if (correctShatter2Overlay != null) correctShatter2Overlay.gameObject.SetActive(false);

        // 5. SHATTER 3 (Correct - Final)
        if (correctShatter3Overlay != null) correctShatter3Overlay.gameObject.SetActive(true);
        PlaySFX(correct3SFX, correct3Pitch);
        yield return StartCoroutine(ShakeRoutine(correctShatter3Overlay, correct3Origin, correct3ShakeDuration, correct3ShakeIntensity));

        yield return new WaitForSecondsRealtime(correct3PauseDuration);
        if (correctShatter3Overlay != null) correctShatter3Overlay.gameObject.SetActive(false);

        // 6. Pre-climax blank silence
        yield return new WaitForSecondsRealtime(preClimaxBlankHold);

        // 7. Loud glass explosion climax
        PlaySFX(loudFinalShatterSFX, 1.0f);

        yield return new WaitForSecondsRealtime(correctPostClimaxHold);

        // 8. LOAD STAGE 1 DIRECTLY
        if (StageRandomizer.Instance != null)
        {
            StageRandomizer.Instance.LoadStage(targetSceneName);
        }
        else
        {
            SceneManager.LoadScene(targetSceneName);
        }

        // Buffer for player repositioning at spawn point
        yield return new WaitForSecondsRealtime(0.2f);

        // FIX: Re-bind to the new Player Camera so post-processing applies before fading in!
        RebindCamera();

        // 9. Smoothly fade in from black into Stage 1!
        yield return StartCoroutine(FadeBlackImage(1f, 0f, sceneFadeInDuration));

        if (transitionRootCanvas != null) transitionRootCanvas.SetActive(false);
        Time.timeScale = 1f;
        IsTransitioning = false;
    }

    // Smoothly fades to black, plays audio, cleans up player, and fades into Main Menu
    public void TransitionToMainMenu(string menuSceneName, AudioClip customSFX = null)
    {
        if (IsTransitioning) return;
        StartCoroutine(ReturnToMenuRoutine(menuSceneName, customSFX));
    }

    private IEnumerator ReturnToMenuRoutine(string menuSceneName, AudioClip customSFX)
    {
        IsTransitioning = true;

        if (transitionRootCanvas != null) transitionRootCanvas.SetActive(true);
        HideAllOverlays();

        // 1. Smoothly fade to solid black over the pause or game over menu
        yield return StartCoroutine(FadeBlackImage(0f, 1f, menuFadeOutDuration));

        // FIX: Screen is now 100% solid black—safely hide Game Over & Pause UI underneath!
        if (GameOverManager.Instance != null)
        {
            GameOverManager.Instance.HideAndResetUnderBlack();
        }
        if (PauseManager.Instance != null && PauseManager.Instance.pauseRootPanel != null)
        {
            PauseManager.Instance.pauseRootPanel.SetActive(false);
        }

        // 2. INITIAL DELAY (Silent breath in pure black)
        if (menuInitialDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(menuInitialDelay);
        }

        // 3. PLAY SOUND FULLY
        AudioClip sfx = customSFX != null ? customSFX : menuReturnSFX;
        if (sfx != null)
        {
            PlaySFX(sfx, 1.0f);
        }

        float soundWait = 0f;
        if (sfx != null && waitForAudioToFinish)
        {
            soundWait = sfx.length;
        }
        else
        {
            soundWait = fallbackAudioDuration;
        }

        if (soundWait > 0f)
        {
            yield return new WaitForSecondsRealtime(soundWait);
        }

        // 4. FOLLOW-UP DELAY (Quiet hold after the audio echoes out)
        if (menuFollowUpDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(menuFollowUpDelay);
        }

        // 5. LOAD MAIN MENU ASYNCHRONOUSLY
        Time.timeScale = 1f;
        string targetScene = !string.IsNullOrEmpty(menuSceneName) ? menuSceneName : "MainMenu";

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(targetScene);
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // 6. Clean up in-game singletons now that Main Menu is active
        if (PlayerMove.Instance != null) Destroy(PlayerMove.Instance.gameObject);
        if (CanvasManager.Instance != null) Destroy(CanvasManager.Instance.gameObject);
        if (EnemyManager.Instance != null) Destroy(EnemyManager.Instance.gameObject);
        if (StageRandomizer.Instance != null) StageRandomizer.Instance.ResetStreak();

        // Automatically adapts depth to the Main Menu camera without clipping
        RebindCamera();

        // 7. Free cursor for the title screen
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        yield return new WaitForSecondsRealtime(0.15f);

        // 8. Smoothly fade in from black to reveal the Main Menu
        yield return StartCoroutine(FadeBlackImage(1f, 0f, menuFadeInDuration));

        if (transitionRootCanvas != null) transitionRootCanvas.SetActive(false);
        IsTransitioning = false;
    }

    // Forces the transition canvas to latch onto the active camera
    public void RebindCamera()
    {
        Canvas transCanvas = transitionRootCanvas != null ? transitionRootCanvas.GetComponent<Canvas>() : GetComponent<Canvas>();
        if (transCanvas != null && transCanvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            Camera cam = Camera.main;
            if (cam == null && PlayerMove.Instance != null && PlayerMove.Instance.cameraTransform != null)
            {
                cam = PlayerMove.Instance.cameraTransform.GetComponent<Camera>();
            }

            if (cam != null)
            {
                transCanvas.worldCamera = cam;

                // DYNAMIC DEPTH: Adapts to either 0.01 (player) or 0.3 (menu) near clip planes
                transCanvas.planeDistance = Mathf.Max(0.18f, cam.nearClipPlane + 0.05f);
            }
        }
    }
}