using UnityEngine;

public class SceneTrigger : MonoBehaviour
{
    [Header("Target Scene")]
    public int targetSceneIndex;

    public KeyCode interactKey = KeyCode.E;

    private bool playerInRange = false;

    void Update()
    {
        if (playerInRange && Input.GetKeyDown(interactKey))
        {
            if (StageRandomizer.Instance != null)
            {
                StageRandomizer.Instance.LoadStage(targetSceneIndex);
            }
            else
            {
                Debug.LogWarning(
                    "StageRandomizer belum ditemukan!"
                );
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            Debug.Log("Tekan E untuk masuk ke scene.");
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }
}