using System.Collections.Generic;
using UnityEngine;

public enum StageType
{
    Normal,     // Exit 2 is correct
    Missing,    // Exit 1 is correct
    Changed,    // Exit 1 is correct
    Extra       // Exit 2 is correct (only after all enemies are dead)
}

public enum ExitID
{
    Exit1,
    Exit2
}

public class StageManager : MonoBehaviour
{
    public static StageManager Instance { get; private set; }

    [Header("Stage Classification")]
    [Tooltip("Normal/Extra -> Exit 2 wins. Missing/Changed -> Exit 1 wins.")]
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

    public void ScanEnemiesInScene()
    {
        trackedEnemies.Clear();

        Enemy[] normalEnemies = FindObjectsByType<Enemy>();
        foreach (var enemy in normalEnemies)
        {
            if (enemy is ShootableEnemyTrigger) continue;
            RegisterRoot(enemy.gameObject);
        }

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

        Debug.Log($"[StageManager] Stage: '{stageIdentifier}' | Type: {stageType} | Enemies: {initialEnemyCount}");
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

            if (AreAllEnemiesDead)
            {
                Debug.Log("[StageManager] All enemies defeated! Exit 2 is now UNLOCKED.");
            }
        }
    }

    public void NotifyEnemySummoned(GameObject summoner)
    {
        OnAnyEnemySummoned?.Invoke(summoner);
    }

    // Automatically evaluates Exit 1 vs Exit 2 based on StageType and living enemies
    public bool EvaluateExit(ExitID exitID)
    {
        // 1. If enemies are still alive (Extra stage lock), BOTH exits return false!
        if (aliveEnemyCount > 0)
        {
            Debug.Log($"[StageManager] Exit denied on {exitID}! {aliveEnemyCount} enemy(s) still alive.");
            return false;
        }

        // 2. Otherwise evaluate by Stage Type:
        switch (stageType)
        {
            case StageType.Normal:
            case StageType.Extra:
                // Exit 2 is correct; Exit 1 is wrong
                return (exitID == ExitID.Exit2);

            case StageType.Missing:
            case StageType.Changed:
                // Exit 1 is correct; Exit 2 is wrong
                return (exitID == ExitID.Exit1);

            default:
                return false;
        }
    }
}