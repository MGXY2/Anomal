using UnityEngine;

[RequireComponent(typeof(Collider))]
public class StageTrigger : MonoBehaviour
{
    [Header("Anomaly Door Type")]
    [Tooltip("Checked = Correct Door (advances streak + random level). Unchecked = Wrong Door (resets streak to 0 + returns to Stage 1).")]
    public bool isCorrectDoor = true;

    [Header("Interaction Settings")]
    public KeyCode interactKey = KeyCode.E;
    public string promptMessage = "Press E to proceed";

    [Tooltip("Maximum allowed distance from the player model to this door.")]
    public float maxInteractRange = 3.5f;

    private bool isAimingAtDoor = false;
    private bool canInteract = false;

    void Update()
    {
        // 1. Only check range if the gun is actively aimed at this door
        if (isAimingAtDoor)
        {
            Transform player = playermove.PlayerTransform;
            if (player != null)
            {
                // 2. Measure distance from player model to the door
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

                    // 3. Press E to proceed
                    if (Input.GetKeyDown(interactKey))
                    {
                        if (CanvasManager.Instance != null)
                        {
                            CanvasManager.Instance.SetInteractPrompt(false);
                        }

                        if (StageRandomizer.Instance != null)
                        {
                            if (isCorrectDoor)
                                StageRandomizer.Instance.LoadRandomStage();
                            else
                                StageRandomizer.Instance.LoadWrongStagePenalty();
                        }
                    }
                    return;
                }
            }
        }

        // Hide prompt if out of range or not aiming at the door
        if (canInteract)
        {
            canInteract = false;
            if (CanvasManager.Instance != null)
            {
                CanvasManager.Instance.SetInteractPrompt(false);
            }
        }
    }

    // Fired when the Gun's forward aim collider enters the door
    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Gun>() != null || other.GetComponentInParent<Gun>() != null)
        {
            isAimingAtDoor = true;
        }
    }

    // Fired when the player turns the gun away from the door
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