using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class StageRandomizer : MonoBehaviour
{
    public static StageRandomizer Instance;

    [Header("Daftar Scene untuk Randomizer")]
    public List<int> stageSceneIndexes = new List<int>();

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
        }
    }

    // Masuk ke scene berdasarkan nomor index
    public void LoadStage(int sceneIndex)
    {
        if (sceneIndex >= 0 &&
            sceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(sceneIndex);
        }
        else
        {
            Debug.LogWarning("Scene index tidak valid!");
        }
    }

    // Memilih scene secara acak
    public void LoadRandomStage()
    {
        if (stageSceneIndexes.Count == 0)
        {
            Debug.LogWarning("Daftar Stage masih kosong!");
            return;
        }

        int randomIndex = Random.Range(
            0, stageSceneIndexes.Count
        );

        LoadStage(stageSceneIndexes[randomIndex]);
    }
}