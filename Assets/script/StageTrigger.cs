using UnityEngine;

[RequireComponent(typeof(Collider))]
public class StageTrigger : MonoBehaviour
{
    [Header("Exit Identity")]
    public ExitID exitID = ExitID.Exit2;
    public bool fallbackIsCorrectDoor = true;

    [Header("Interaction Settings")]
    public KeyCode interactKey = KeyCode.E;
    public string promptMessage = "Press E to proceed";
    public float maxInteractRange = 3.5f;

    [Header("Audio")]
    public AudioClip enterSound;

    private bool isAimingAtDoor;
    private bool canInteract;

    private void Update()
    {
        if (PlayerMove.isJumpscareActive) return;
        if (StageTransitionManager.Instance != null && StageTransitionManager.Instance.IsTransitioning) return;
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

        if (isAimingAtDoor)
        {
            Transform player = PlayerMove.PlayerTransform;
            if (player != null && Vector3.Distance(transform.position, player.position) <= maxInteractRange)
            {
                if (!canInteract)
                {
                    canInteract = true;
                    if (CanvasManager.Instance != null)
                        CanvasManager.Instance.SetInteractPrompt(true, promptMessage);
                }

                if (Input.GetKeyDown(interactKey))
                {
                    if (CanvasManager.Instance != null)
                        CanvasManager.Instance.SetInteractPrompt(false);

                    bool isSuccess = StageManager.Instance != null
                        ? StageManager.Instance.EvaluateExit(exitID)
                        : fallbackIsCorrectDoor;

                    if (StageTransitionManager.Instance != null)
                        StageTransitionManager.Instance.StartTransition(isSuccess, enterSound);
                    else if (StageRandomizer.Instance != null)
                    {
                        if (isSuccess) StageRandomizer.Instance.LoadRandomStage();
                        else StageRandomizer.Instance.LoadWrongStagePenalty();
                    }
                }
                return;
            }
        }

        if (canInteract)
        {
            canInteract = false;
            if (CanvasManager.Instance != null)
                CanvasManager.Instance.SetInteractPrompt(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Gun>() != null || other.GetComponentInParent<Gun>() != null)
            isAimingAtDoor = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<Gun>() != null || other.GetComponentInParent<Gun>() != null)
            isAimingAtDoor = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, maxInteractRange);
    }
}
