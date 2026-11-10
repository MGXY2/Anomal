using System.Collections.Generic;
using UnityEngine;

public enum StageType
{
    Normal,     // Standard baseline corridor (no anomalies)
    Missing,    // Anomaly: a prop, door, or detail is missing
    Changed,    // Anomaly: a prop, texture, or layout has been altered
    Extra       // Anomaly: hostile enemy/phantom present (combat locked)
}

public class StageManager : MonoBehaviour
{
    public static StageManager Instance { get; private set; }

    [Header("Stage Classification")]
    [Tooltip("Normal, Missing, Changed, or Extra (Extra is combat-locked until enemies are dead).")]
    public StageType stageType = StageType.Normal;
    public string stageIdentifier = "Stage_Default";

    [Header("Enemy Tracking (Auto-Calculated)")]
    [SerializeField] private int initialEnemyCount = 0;
    [SerializeField] private int aliveEnemyCount = 0;

    public int InitialEnemyCount => initialEnemyCount;
    public int AliveEnemyCount => aliveEnemyCount;
    public bool AreAllEnemiesDead => initialEnemyCount > 0 && aliveEnemyCount <= 0;

    private HashSet<GameObject> trackedEnemies = new HashSet<GameObject>();

    public static event System.Action<GameObject> OnAnyEnemySummoned;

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
    }

    private void Start()
    {
        ScanEnemiesInScene();
    }

    // FIX: Scans by Component so plants tagged "Objects" are tracked from frame 1!
    public void ScanEnemiesInScene()
    {
        trackedEnemies.Clear();

        // 1. Scan normal enemies (Plants/chasers), excluding inanimate triggers
        Enemy[] normalEnemies = FindObjectsByType<Enemy>();
        foreach (var enemy in normalEnemies)
        {
            if (enemy is ShootableEnemyTrigger) continue; // Skip trigger bells/crystals
            RegisterRoot(enemy.gameObject);
        }

        // 2. Scan Phantoms
        EnemyMovement[] phantoms = FindObjectsByType<EnemyMovement>();
        foreach (var phantom in phantoms)
        {
            RegisterRoot(phantom.gameObject);
        }

        initialEnemyCount = trackedEnemies.Count;
        aliveEnemyCount = initialEnemyCount;

        if (initialEnemyCount > 0 && stageType != StageType.Extra)
        {
            stageType = StageType.Extra;
        }

        Debug.Log($"[StageManager] Stage: '{stageIdentifier}' | Type: {stageType} | Active Enemies Tracked: {initialEnemyCount}");
    }

    private void RegisterRoot(GameObject obj)
    {
        GameObject root = obj.transform.root.gameObject;
        if (!trackedEnemies.Contains(root))
        {
            trackedEnemies.Add(root);
        }
    }

    public void UnregisterEnemy(GameObject enemyObj)
    {
        if (enemyObj == null) return;

        GameObject rootEnemy = enemyObj.transform.root.gameObject;
        if (trackedEnemies.Contains(rootEnemy))
        {
            trackedEnemies.Remove(rootEnemy);
            aliveEnemyCount = Mathf.Max(0, aliveEnemyCount - 1);

            Debug.Log($"[StageManager] Enemy cleared. Remaining: {aliveEnemyCount}/{initialEnemyCount}");

            if (AreAllEnemiesDead)
            {
                Debug.Log("[StageManager] All enemies defeated! Winning door is now UNLOCKED.");
            }
        }
    }

    public void NotifyEnemySummoned(GameObject summoner)
    {
        Debug.Log($"[StageManager] Enemy summoned: {summoner.name}");
        OnAnyEnemySummoned?.Invoke(summoner);
    }

    public bool EvaluateDoorSuccess(bool nominallyCorrectDoor)
    {
        if (stageType == StageType.Extra || initialEnemyCount > 0)
        {
            if (aliveEnemyCount > 0)
            {
                Debug.Log("[StageManager] Exit denied! Enemies still active. Both doors lead to penalty.");
                return false;
            }
            else
            {
                return nominallyCorrectDoor;
            }
        }

        return nominallyCorrectDoor;
    }
}