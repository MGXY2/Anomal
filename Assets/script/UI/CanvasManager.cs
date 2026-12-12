using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class CanvasManager : MonoBehaviour
{
    private static CanvasManager _instance;
    public static CanvasManager Instance => _instance;

    [Header("1. Anomaly Progression UI")]
    [SerializeField] private TextMeshProUGUI stageCountText;

    [Header("2. Ammunition UI")]
    [SerializeField] private TextMeshProUGUI ammoText;

    [Header("3. Interaction Prompt UI")]
    [SerializeField] private GameObject interactPromptPanel;
    [SerializeField] private TextMeshProUGUI interactPromptText;

    private CanvasGroup hudCanvasGroup;
    private Coroutine hudFadeCoroutine;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        // Auto-attach CanvasGroup so the entire gameplay HUD can fade cleanly
        hudCanvasGroup = GetComponent<CanvasGroup>();
        if (hudCanvasGroup == null)
        {
            hudCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Restore full HUD visibility when entering any new stage or retrying
        ShowHUDInstant();
    }

    private void Start()
    {
        SetInteractPrompt(false);

        if (StageRandomizer.Instance != null)
        {
            UpdateStageCount(StageRandomizer.Instance.CurrentStreak);
        }
        else
        {
            UpdateStageCount(0);
        }
    }

    // Quickly fades out all gameplay HUD during jumpscare
    public void FadeOutHUD(float duration = 0.18f)
    {
        if (hudFadeCoroutine != null) StopCoroutine(hudFadeCoroutine);
        hudFadeCoroutine = StartCoroutine(FadeOutHUDRoutine(duration));
    }

    public void ShowHUDInstant()
    {
        if (hudFadeCoroutine != null)
        {
            StopCoroutine(hudFadeCoroutine);
            hudFadeCoroutine = null;
        }

        if (hudCanvasGroup != null)
        {
            hudCanvasGroup.alpha = 1f;
        }
    }

    private IEnumerator FadeOutHUDRoutine(float duration)
    {
        if (hudCanvasGroup == null) yield break;

        float startAlpha = hudCanvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            hudCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / duration);
            yield return null;
        }

        hudCanvasGroup.alpha = 0f;
        hudFadeCoroutine = null;
    }

    public void UpdateStageCount(int count)
    {
        if (stageCountText != null)
        {
            stageCountText.text = "Stages Passed: " + count;
        }
    }

    public void updateAmmo(int ammoValue)
    {
        if (ammoText != null)
        {
            ammoText.text = "Ammo: " + ammoValue;
        }
    }

    public void SetInteractPrompt(bool show, string message = "Press E to proceed")
    {
        if (interactPromptPanel != null)
        {
            interactPromptPanel.SetActive(show);
        }

        if (interactPromptText != null && show)
        {
            interactPromptText.text = message;
        }
    }

    // Backward-compatibility stubs
    public void updateHealth(int healthValue) { }
    public void updateArmor(int armorValue) { }
    public void UpdateKeys(string keyColor) { }
    public void ClearKeys() { }
}