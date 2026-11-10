using System.Collections.Generic;
using UnityEngine;

public class AmmoSpawnerGroup : MonoBehaviour
{
    [Header("Ammo Prefab")]
    [Tooltip("The interactable AmmoPickup prefab to spawn.")]
    public GameObject ammoPickupPrefab;

    [Header("Random Drop Settings (Normal / Missing / Changed)")]
    [Range(0f, 1f)]
    [Tooltip("Probability of ammo spawning in non-Extra stages.")]
    public float dropChance = 0.45f;

    [Tooltip("How many ammo pickups to spawn if drop chance succeeds.")]
    public int randomDropCount = 1;

    [Header("Bad Luck Protection (Pity System)")]
    [Tooltip("After this many scenes without an ammo spawn, force at least one spawn.")]
    public int pityThreshold = 2;

    // Persistent static counter tracking consecutive stages without ammo
    public static int consecutiveNoAmmoScenes = 0;

    private List<AmmoSpawnPoint> allSpawnPoints = new List<AmmoSpawnPoint>();
    private List<AmmoSpawnPoint> remainingExtraPoints = new List<AmmoSpawnPoint>();
    private bool secondWaveSpawned = false;

    private void Awake()
    {
        // Collect all child spawn points
        allSpawnPoints.AddRange(GetComponentsInChildren<AmmoSpawnPoint>());
    }

    private void Start()
    {
        if (ammoPickupPrefab == null || allSpawnPoints.Count == 0) return;

        // Shuffle spawn points for fair randomness
        ShuffleList(allSpawnPoints);

        // Check if this is an Extra stage (has monsters)
        bool isExtraStage = (StageManager.Instance != null && StageManager.Instance.stageType == StageType.Extra);

        if (isExtraStage)
        {
            HandleExtraStageSpawns();
        }
        else
        {
            HandleStandardStageSpawns();
        }
    }

    // --- EXTRA STAGE: HALF ON START, HALF ON SUMMON ---
    private void HandleExtraStageSpawns()
    {
        int total = allSpawnPoints.Count;

        // Ceil half: 1 point = 1 first; 3 points = 2 first, 1 later; 4 points = 2 first, 2 later
        int firstWaveCount = Mathf.CeilToInt(total * 0.5f);

        // Spawn first half immediately
        for (int i = 0; i < firstWaveCount; i++)
        {
            allSpawnPoints[i].Spawn(ammoPickupPrefab);
        }

        // Save remaining points for the second wave (when enemy is summoned)
        for (int i = firstWaveCount; i < total; i++)
        {
            remainingExtraPoints.Add(allSpawnPoints[i]);
        }

        // Reset pity because this stage spawned ammo
        consecutiveNoAmmoScenes = 0;

        // Listen for enemy summon event
        StageManager.OnAnyEnemySummoned += OnEnemySummonedInStage;
    }

    private void OnEnemySummonedInStage(GameObject summoner)
    {
        if (secondWaveSpawned) return;
        secondWaveSpawned = true;

        // Spawn the remaining half!
        foreach (var point in remainingExtraPoints)
        {
            if (point != null)
            {
                point.Spawn(ammoPickupPrefab);
            }
        }

        StageManager.OnAnyEnemySummoned -= OnEnemySummonedInStage;
    }

    // --- STANDARD STAGES: DROP CHANCE + PITY ---
    private void HandleStandardStageSpawns()
    {
        bool forcePitySpawn = (consecutiveNoAmmoScenes >= pityThreshold);
        bool rollSuccess = (Random.value <= dropChance);

        if (forcePitySpawn || rollSuccess)
        {
            // Spawn ammo at random points
            int countToSpawn = Mathf.Clamp(randomDropCount, 1, allSpawnPoints.Count);

            for (int i = 0; i < countToSpawn; i++)
            {
                allSpawnPoints[i].Spawn(ammoPickupPrefab);
            }

            Debug.Log($"[AmmoSpawnerGroup] Ammo spawned! (Pity Forced: {forcePitySpawn}). Counter reset.");
            consecutiveNoAmmoScenes = 0;
        }
        else
        {
            consecutiveNoAmmoScenes++;
            Debug.Log($"[AmmoSpawnerGroup] No ammo spawned this stage. Consecutive empty stages: {consecutiveNoAmmoScenes}/{pityThreshold}");
        }
    }

    private void OnDestroy()
    {
        StageManager.OnAnyEnemySummoned -= OnEnemySummonedInStage;
    }

    private void ShuffleList<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            T temp = list[i];
            int randomIndex = Random.Range(i, list.Count);
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }
}