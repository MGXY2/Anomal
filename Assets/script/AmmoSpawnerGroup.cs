using System.Collections.Generic;
using UnityEngine;

public class AmmoSpawnerGroup : MonoBehaviour
{
    [Header("Ammo Prefab")]
    [Tooltip("The interactable AmmoPickup prefab to spawn.")]
    public GameObject ammoPickupPrefab;

    [Header("Extra Stage Settings")]
    [Tooltip("Checked = Spawns half on start and half when enemy is summoned. Unchecked = Spawns ALL ammo immediately on start.")]
    public bool splitHalfOnExtra = true;

    [Header("Random Drop Settings (Normal / Missing / Changed)")]
    [Range(0f, 1f)]
    [Tooltip("Probability of ammo spawning in non-Extra stages.")]
    public float dropChance = 0.45f;

    [Tooltip("How many ammo pickups to spawn if drop chance succeeds.")]
    public int randomDropCount = 1;

    [Header("Bad Luck Protection (Pity System)")]
    [Tooltip("After this many scenes without an ammo spawn, force at least one spawn.")]
    public int pityThreshold = 2;

    public static int consecutiveNoAmmoScenes = 0;

    private List<AmmoSpawnPoint> allSpawnPoints = new List<AmmoSpawnPoint>();
    private List<AmmoSpawnPoint> remainingExtraPoints = new List<AmmoSpawnPoint>();
    private bool secondWaveSpawned = false;

    private void Awake()
    {
        allSpawnPoints.AddRange(GetComponentsInChildren<AmmoSpawnPoint>());
    }

    private void Start()
    {
        if (ammoPickupPrefab == null || allSpawnPoints.Count == 0) return;

        ShuffleList(allSpawnPoints);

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

    private void HandleExtraStageSpawns()
    {
        int total = allSpawnPoints.Count;

        if (splitHalfOnExtra)
        {
            // Half on start, remaining half on enemy summon
            int firstWaveCount = Mathf.CeilToInt(total * 0.5f);

            for (int i = 0; i < firstWaveCount; i++)
            {
                allSpawnPoints[i].Spawn(ammoPickupPrefab);
            }

            for (int i = firstWaveCount; i < total; i++)
            {
                remainingExtraPoints.Add(allSpawnPoints[i]);
            }

            StageManager.OnAnyEnemySummoned += OnEnemySummonedInStage;
        }
        else
        {
            // Toggle OFF: Spawn all ammo immediately on start!
            for (int i = 0; i < total; i++)
            {
                allSpawnPoints[i].Spawn(ammoPickupPrefab);
            }
        }

        consecutiveNoAmmoScenes = 0;
    }

    private void OnEnemySummonedInStage(GameObject summoner)
    {
        if (secondWaveSpawned) return;
        secondWaveSpawned = true;

        foreach (var point in remainingExtraPoints)
        {
            if (point != null)
            {
                point.Spawn(ammoPickupPrefab);
            }
        }

        StageManager.OnAnyEnemySummoned -= OnEnemySummonedInStage;
    }

    private void HandleStandardStageSpawns()
    {
        bool forcePitySpawn = (consecutiveNoAmmoScenes >= pityThreshold);
        bool rollSuccess = (Random.value <= dropChance);

        if (forcePitySpawn || rollSuccess)
        {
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