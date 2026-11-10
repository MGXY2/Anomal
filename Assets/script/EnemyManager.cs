using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnemyManager : MonoBehaviour
{
    public static EnemyManager Instance { get; private set; }

    public List<Enemy> enemiesInTrigger = new List<Enemy>();

    private void Awake()
    {
        // 1. Persist across all stages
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
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // 2. Clear old references whenever a new stage loads
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        enemiesInTrigger.Clear();
    }

    public void AddEnemy(Enemy enemy)
    {
        if (enemy != null && !enemiesInTrigger.Contains(enemy))
        {
            enemiesInTrigger.Add(enemy);
        }
    }

    public void RemoveEnemy(Enemy enemy)
    {
        if (enemy != null)
        {
            enemiesInTrigger.Remove(enemy);
        }
    }

    public void CleanDeadEnemies()
    {
        enemiesInTrigger.RemoveAll(item => item == null);
    }
}