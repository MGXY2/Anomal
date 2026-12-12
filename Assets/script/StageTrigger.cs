using UnityEngine;

[RequireComponent(typeof(Collider))]
public class StageTrigger : MonoBehaviour
{
    [Header("Exit Identity (Handled by StageManager)")]
    [Tooltip("Set one door to Exit1 and the other to Exit2. StageManager handles the rest!")]
    public ExitID exitID = ExitID.Exit2;

    [Tooltip("Only used as a fallback if there is no StageManager in the scene.")]
    public bool fallbackIsCorrectDoor = true;

    [Header("Interaction Settings")]
    public KeyCode interactKey = KeyCode.E;
    public string promptMessage = "Press E to proceed";
    public float maxInteractRange = 3.5f;

    [Header("Audio")]
    public AudioClip enterSound;

    private bool isAimingAtDoor = false;
    private bool canInteract = false;

    void Update()
    {
        if (PlayerMove.isJumpscareActive) return;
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

                        // Automatically evaluate based on ExitID and StageType
                        bool isSuccess = false;
                        if (StageManager.Instance != null)
                        {
                            isSuccess = StageManager.Instance.EvaluateExit(exitID);
                        }
                        else
                        {
                            isSuccess = fallbackIsCorrectDoor;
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