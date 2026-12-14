using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StageRandomizer : MonoBehaviour
{
    public static StageRandomizer Instance { get; private set; }

    [Header("Default Scene (Wrong Door / Reset)")]
    [SerializeField] private string defaultStageName = "Stage1";

    [Header("Stage Registry")]
    private readonly List<StageDefinition> stages = new List<StageDefinition>
    {
        // CHANGED
        new StageDefinition { sceneName = "Changed1", stageType = StageType.Changed },
        new StageDefinition { sceneName = "Changed2", stageType = StageType.Changed },
        new StageDefinition { sceneName = "Changed3", stageType = StageType.Changed },

        // MISSING
        new StageDefinition { sceneName = "Missing1", stageType = StageType.Missing },
        new StageDefinition { sceneName = "Missing2", stageType = StageType.Missing },
        new StageDefinition { sceneName = "Missing3", stageType = StageType.Missing },

        // NORMAL
        new StageDefinition { sceneName = "Normal", stageType = StageType.Normal },

        // EXTRA
        new StageDefinition { sceneName = "Xtra1", stageType = StageType.Extra, requiredAmmo = 5 },
        new StageDefinition { sceneName = "Xtra2", stageType = StageType.Extra, requiredAmmo = 3 },
        new StageDefinition { sceneName = "Xtra3", stageType = StageType.Extra, requiredAmmo = 5 },
        new StageDefinition { sceneName = "Xtra4", stageType = StageType.Extra, requiredAmmo = 8 },
        new StageDefinition { sceneName = "Xtra5", stageType = StageType.Extra, requiredAmmo = 3 },
    };

    [Header("Loop / Ammo Accounting (Read Only)")]
    [SerializeField] private int totalAmmoGiven;
    [SerializeField] private int totalAmmoTaken;
    [SerializeField] private int ammoTakenThisLoop;
    [SerializeField] private int ammoAvailable;
    [SerializeField] private int currentStreak;

    [Header("Punishment")]
    [Min(0)]
    [SerializeField] private int punishmentAmmoThreshold = 5;
    [Min(0)]
    [SerializeField] private int punishmentAmmoTakenTarget = 2;

    private readonly HashSet<string> punishedExtraStageNames = new HashSet<string>();
    private bool startingAmmoRegistered;
    private bool isLoadingStage;

    public int TotalAmmoGiven => totalAmmoGiven;
    public int TotalAmmoTaken => totalAmmoTaken;
    public int AmmoAvailable => Mathf.Max(0, totalAmmoGiven - totalAmmoTaken);
    public int CurrentStreak => currentStreak;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            RecalculateAmmoAvailable();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>Register the player's initial magazine once for the whole run.</summary>
    public void RegisterStartingAmmo(int amount)
    {
        if (startingAmmoRegistered) return;
        startingAmmoRegistered = true;
        RegisterAmmoGiven(amount);
        Debug.Log($"[StageRandomizer] Starting ammo registered: {amount}. Available: {AmmoAvailable}");
    }

    public void RegisterAmmoGiven(int actualAmount)
    {
        if (actualAmount <= 0) return;
        totalAmmoGiven += actualAmount;
        RecalculateAmmoAvailable();
        Debug.Log($"[StageRandomizer] Ammo given +{actualAmount}. Given={totalAmmoGiven}, Taken={totalAmmoTaken}, Available={AmmoAvailable}");
    }

    public void RegisterAmmoTaken(int amount)
    {
        if (amount <= 0) return;
        totalAmmoTaken += amount;
        ammoTakenThisLoop += amount;
        RecalculateAmmoAvailable();
        Debug.Log($"[StageRandomizer] Ammo taken +{amount}. Given={totalAmmoGiven}, Taken={totalAmmoTaken}, Available={AmmoAvailable}");
    }

    private void RecalculateAmmoAvailable()
    {
        ammoAvailable = Mathf.Max(0, totalAmmoGiven - totalAmmoTaken);
    }

    /// <summary>
    /// Called when a correct exit is used. Evaluates the completed loop's punishment,
    /// then chooses a stage type and a stage from that type.
    /// </summary>
    public void LoadRandomStage()
    {
        if (isLoadingStage) return;
        ApplyLoopPunishmentIfNeeded();

        List<StageDefinition> eligibleExtras = GetEligibleExtraStages();
        List<StageType> availableTypes = GetAvailableTypes(eligibleExtras);
        Debug.Log($"[RANDOMIZER] Ammo Available: {AmmoAvailable}");
        Debug.Log($"[RANDOMIZER] Eligible Extra: {eligibleExtras.Count}");

        foreach (StageDefinition stage in eligibleExtras)
        {
            Debug.Log($"[RANDOMIZER] Extra available: {stage.sceneName}");
        }

        Debug.Log($"[RANDOMIZER] Available Types: {string.Join(", ", availableTypes)}");

        if (availableTypes.Count == 0)
        {
            Debug.LogWarning("[StageRandomizer] No stage types have an available stage. Loading default stage.");
            LoadWrongStagePenalty();
            return;
        }

        StageType chosenType = availableTypes[Random.Range(0, availableTypes.Count)];
        List<StageDefinition> typePool = GetPoolForType(chosenType, eligibleExtras);

        if (typePool.Count == 0)
        {
            // Defensive guard: an empty type is never selected.
            Debug.LogWarning($"[StageRandomizer] Type {chosenType} unexpectedly had an empty pool.");
            return;
        }

        StageDefinition chosenStage = typePool[Random.Range(0, typePool.Count)];

        if (chosenStage.stageType == StageType.Extra)
        {
            int cost = Mathf.Max(0, chosenStage.requiredAmmo);
            if (AmmoAvailable < cost)
            {
                Debug.LogWarning($"[StageRandomizer] Extra stage '{chosenStage.sceneName}' is no longer affordable.");
                return;
            }

            // The Extra stage's required ammo is charged to the run's ammo ledger.
            RegisterAmmoTaken(cost);
        }

        currentStreak++;
        if (CanvasManager.Instance != null)
            CanvasManager.Instance.UpdateStageCount(currentStreak);

        ammoTakenThisLoop = 0;
        LoadStage(chosenStage.sceneName);
    }

    private void ApplyLoopPunishmentIfNeeded()
    {
        // Implements the agreed equation:
        // ammoTaken + ammoGiven == ammoGiven + 2, which simplifies to ammoTaken == 2.
        // Use the amount consumed during the just-completed loop, not lifetime consumption.
        bool exactAmmoCondition = ammoTakenThisLoop == punishmentAmmoTakenTarget;

        if (AmmoAvailable > punishmentAmmoThreshold && exactAmmoCondition)
        {
            StageDefinition mostExpensive = null;

            foreach (StageDefinition stage in stages)
            {
                if (stage == null || stage.stageType != StageType.Extra) continue;
                if (string.IsNullOrWhiteSpace(stage.sceneName)) continue;
                if (punishedExtraStageNames.Contains(stage.sceneName)) continue;

                if (mostExpensive == null || stage.requiredAmmo > mostExpensive.requiredAmmo)
                    mostExpensive = stage;
            }

            if (mostExpensive != null)
            {
                punishedExtraStageNames.Add(mostExpensive.sceneName);
                Debug.LogWarning($"[StageRandomizer] Punishment applied: Extra stage '{mostExpensive.sceneName}' removed from the pool (highest requirement: {mostExpensive.requiredAmmo}).");
            }
        }
    }

    private List<StageDefinition> GetEligibleExtraStages()
    {
        List<StageDefinition> result = new List<StageDefinition>();

        foreach (StageDefinition stage in stages)
        {
            if (stage == null || stage.stageType != StageType.Extra) continue;
            if (string.IsNullOrWhiteSpace(stage.sceneName)) continue;
            if (punishedExtraStageNames.Contains(stage.sceneName)) continue;

            if (AmmoAvailable >= Mathf.Max(0, stage.requiredAmmo))
                result.Add(stage);
        }

        return result;
    }

    private List<StageType> GetAvailableTypes(List<StageDefinition> eligibleExtras)
    {
        List<StageType> result = new List<StageType>();

        AddTypeIfAvailable(StageType.Normal, eligibleExtras, result);
        AddTypeIfAvailable(StageType.Missing, eligibleExtras, result);
        AddTypeIfAvailable(StageType.Changed, eligibleExtras, result);
        AddTypeIfAvailable(StageType.Extra, eligibleExtras, result);

        return result;
    }

    private void AddTypeIfAvailable(StageType type, List<StageDefinition> eligibleExtras, List<StageType> result)
    {
        if (GetPoolForType(type, eligibleExtras).Count > 0)
            result.Add(type);
    }

    private List<StageDefinition> GetPoolForType(StageType type, List<StageDefinition> eligibleExtras)
    {
        if (type == StageType.Extra)
            return new List<StageDefinition>(eligibleExtras);

        List<StageDefinition> result = new List<StageDefinition>();
        foreach (StageDefinition stage in stages)
        {
            if (stage != null && stage.stageType == type && !string.IsNullOrWhiteSpace(stage.sceneName))
                result.Add(stage);
        }
        return result;
    }

    public void LoadStage(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("[StageRandomizer] Scene name is empty or not set.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[StageRandomizer] Scene '{sceneName}' cannot be loaded. Add it to Build Settings.");
            return;
        }

        isLoadingStage = true;
        SceneManager.LoadScene(sceneName);
        isLoadingStage = false;
    }

    public void ResetStreak()
    {
        currentStreak = 0;
        ammoTakenThisLoop = 0;
        AmmoSpawnerGroup.consecutiveNoAmmoScenes = 0;

        // A wrong exit resets progression and the temporary punishment list,
        // but the lifetime ammo ledger remains intact for the current run.
        punishedExtraStageNames.Clear();

        if (CanvasManager.Instance != null)
            CanvasManager.Instance.UpdateStageCount(currentStreak);
    }

    public void LoadWrongStagePenalty()
    {
        ResetStreak();
        LoadStage(defaultStageName);
    }
}
