using System.Collections.Generic;
using UnityEngine;

public enum StageType
{
    Normal,
    Missing,
    Changed,
    Extra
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
    public StageType stageType = StageType.Normal;
    public string stageIdentifier = "Stage_Default";

    [Header("Enemy Tracking (Auto-Calculated)")]
    [SerializeField] private int initialEnemyCount;
    [SerializeField] private int aliveEnemyCount;

    public int InitialEnemyCount => initialEnemyCount;
    public int AliveEnemyCount => aliveEnemyCount;
    public bool AreAllEnemiesDead => initialEnemyCount > 0 && aliveEnemyCount <= 0;

    private readonly HashSet<GameObject> trackedEnemies = new HashSet<GameObject>();

    public static event System.Action<GameObject> OnAnyEnemySummoned;

    private void Awake()
    {
        if (Instance == null) Instance = this;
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

        Enemy[] normalEnemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        foreach (Enemy enemy in normalEnemies)
        {
            if (enemy == null || enemy is ShootableEnemyTrigger) continue;
            RegisterRoot(enemy.gameObject);
        }

        EnemyMovement[] phantoms = FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None);
        foreach (EnemyMovement phantom in phantoms)
        {
            if (phantom != null) RegisterRoot(phantom.gameObject);
        }

        initialEnemyCount = trackedEnemies.Count;
        aliveEnemyCount = initialEnemyCount;

        // Do not infer StageType from enemy count. Stage classification is configured
        // by the scene's StageManager and must remain authoritative.
        Debug.Log($"[StageManager] Stage: '{stageIdentifier}' | Type: {stageType} | Enemies: {initialEnemyCount}");
    }

    private void RegisterRoot(GameObject obj)
    {
        if (obj == null) return;
        GameObject root = obj.transform.root.gameObject;
        trackedEnemies.Add(root);
    }

    public void UnregisterEnemy(GameObject enemyObj)
    {
        if (enemyObj == null) return;

        GameObject rootEnemy = enemyObj.transform.root.gameObject;
        if (trackedEnemies.Remove(rootEnemy))
        {
            aliveEnemyCount = Mathf.Max(0, aliveEnemyCount - 1);

            if (AreAllEnemiesDead)
                Debug.Log("[StageManager] All enemies defeated! Exit 2 is now UNLOCKED.");
        }
    }

    public void NotifyEnemySummoned(GameObject summoner)
    {
        OnAnyEnemySummoned?.Invoke(summoner);
    }

    public bool EvaluateExit(ExitID exitID)
    {
        if (aliveEnemyCount > 0)
        {
            Debug.Log($"[StageManager] Exit denied on {exitID}! {aliveEnemyCount} enemy(s) still alive.");
            return false;
        }

        switch (stageType)
        {
            case StageType.Normal:
            case StageType.Extra:
                return exitID == ExitID.Exit2;

            case StageType.Missing:
            case StageType.Changed:
                return exitID == ExitID.Exit1;

            default:
                return false;
        }
    }
}
