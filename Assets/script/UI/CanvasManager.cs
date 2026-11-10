using UnityEngine;
using TMPro;

public class CanvasManager : MonoBehaviour
{
    private static CanvasManager _instance;
    public static CanvasManager Instance => _instance;

    [Header("1. Anomaly Progression UI")]
    [Tooltip("Text displaying how many stages/anomalies have been passed.")]
    [SerializeField] private TextMeshProUGUI stageCountText;

    [Header("2. Ammunition UI")]
    [Tooltip("Text displaying current ammo.")]
    [SerializeField] private TextMeshProUGUI ammoText;

    [Header("3. Interaction Prompt UI")]
    [Tooltip("The UI GameObject/Panel that appears when near a door.")]
    [SerializeField] private GameObject interactPromptPanel;

    [Tooltip("The text inside the panel (e.g., 'Press E to proceed').")]
    [SerializeField] private TextMeshProUGUI interactPromptText;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // Hide prompt by default
        SetInteractPrompt(false);

        // Sync streak from StageRandomizer on start
        if (StageRandomizer.Instance != null)
        {
            UpdateStageCount(StageRandomizer.Instance.CurrentStreak);
        }
        else
        {
            UpdateStageCount(0);
        }
    }

    // ==========================================
    // 1. STAGES PASSED
    // ==========================================
    public void UpdateStageCount(int count)
    {
        if (stageCountText != null)
        {
            stageCountText.text = "Loop: " + count;
        }
    }

    // ==========================================
    // 2. AMMUNITION
    // ==========================================
    public void updateAmmo(int ammoValue)
    {
        if (ammoText != null)
        {
            ammoText.text = "Ammo: " + ammoValue;
        }
    }

    // ==========================================
    // 3. INTERACTION PROMPT
    // ==========================================
    public void SetInteractPrompt(bool show, string message = "Press [E] to proceed")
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

    // =========================================================================
    // BACKWARD COMPATIBILITY STUBS
    // (These do nothing, but prevent compile errors in PlayerHealth & Inventory)
    // =========================================================================
    public void updateHealth(int healthValue) { }
    public void updateArmor(int armorValue) { }
    public void UpdateKeys(string keyColor) { }
    public void ClearKeys() { }
}