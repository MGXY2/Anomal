using UnityEngine;

[RequireComponent(typeof(Collider))]
public class StageTrigger : MonoBehaviour
{
    [Header("Anomaly Choice Type")]
    [Tooltip("Checked = Correct path (advances streak + random level). Unchecked = Wrong path (resets streak + returns to Stage 1).")]
    public bool isCorrectDoor = true;

    [Header("Interaction Settings")]
    public KeyCode interactKey = KeyCode.E;
    public string promptMessage = "Press E to proceed";
    public float maxInteractRange = 3.5f;

    [Header("Audio")]
    [Tooltip("Unique sound played when pressing E on this specific door or closet (e.g. creaky wood door vs metallic closet slide).")]
    public AudioClip enterSound;

    private bool isAimingAtDoor = false;
    private bool canInteract = false;

    void Update()
    {
        if (StageTransitionManager.Instance != null && StageTransitionManager.Instance.IsTransitioning) return;
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

        if (isAimingAtDoor)
        {
            Transform player = PlayerMove.PlayerTransform;
            if (player != null)
            {
                float distToPlayer = Vector3.Distance(transform.position, player.position);

                if (distToPlayer <= maxInteractRange)
                {
                    if (!canInteract)
                    {
                        canInteract = true;
                        if (CanvasManager.Instance != null)
                        {
                            CanvasManager.Instance.SetInteractPrompt(true, promptMessage);
                        }
                    }

                    if (Input.GetKeyDown(interactKey))
                    {
                        if (CanvasManager.Instance != null)
                        {
                            CanvasManager.Instance.SetInteractPrompt(false);
                        }

                        // EVALUATE VIA STAGE MANAGER
                        bool isSuccess = false;
                        if (StageManager.Instance != null)
                        {
                            isSuccess = StageManager.Instance.EvaluateDoorSuccess(isCorrectDoor);
                        }
                        else
                        {
                            isSuccess = isCorrectDoor;
                        }

                        if (StageTransitionManager.Instance != null)
                        {
                            StageTransitionManager.Instance.StartTransition(isSuccess, enterSound);
                        }
                        else if (StageRandomizer.Instance != null)
                        {
                            if (isSuccess) StageRandomizer.Instance.LoadRandomStage();
                            else StageRandomizer.Instance.LoadWrongStagePenalty();
                        }
                    }
                    return;
                }
            }
        }

        if (canInteract)
        {
            canInteract = false;
            if (CanvasManager.Instance != null)
            {
                CanvasManager.Instance.SetInteractPrompt(false);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Gun>() != null || other.GetComponentInParent<Gun>() != null)
        {
            isAimingAtDoor = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<Gun>() != null || other.GetComponentInParent<Gun>() != null)
        {
            isAimingAtDoor = false;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, maxInteractRange);
    }
}