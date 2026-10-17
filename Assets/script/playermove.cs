using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class playermove : MonoBehaviour
{
    public static playermove Instance { get; private set; }
    public static Transform PlayerTransform { get; private set; }

    public float playerSpeed = 10f;
    public float momentumDamping = 5f;
    public Animator camAnim;

    private CharacterController myCC;
    private Vector3 inputVector;
    private float verticalVelocity;
    private float gravity = -20f;
    private bool isWalking;

    private void Awake()
    {
        // Enforce Singleton and persist across scenes
        if (Instance == null)
        {
            Instance = this;
            PlayerTransform = transform;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            // If another scene already has a player prefab placed for testing, destroy the duplicate
            Destroy(gameObject);
            return;
        }

        myCC = GetComponent<CharacterController>();
    }

    void Update()
    {
        GetInput();
        MovePlayer();

        if (camAnim != null)
        {
            camAnim.SetBool("isWalking", isWalking);
        }
    }

    void GetInput()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        if (h != 0 || v != 0)
        {
            Vector3 targetDirection = new Vector3(h, 0f, v).normalized;
            inputVector = transform.TransformDirection(targetDirection);
            isWalking = true;
        }
        else
        {
            inputVector = Vector3.Lerp(inputVector, Vector3.zero, momentumDamping * Time.deltaTime);
            isWalking = false;
        }
    }

    void MovePlayer()
    {
        if (myCC.isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -2f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 move = (inputVector * playerSpeed);
        move.y = verticalVelocity;

        myCC.Move(move * Time.deltaTime);
    }

    // Teleports the persistent player to the target spawn point
    public void TeleportTo(Transform targetSpawn)
    {
        if (targetSpawn == null) return;

        // 1. Temporarily disable CharacterController so Unity physics allows repositioning
        if (myCC != null) myCC.enabled = false;

        // 2. Reposition & rotate
        transform.position = targetSpawn.position;
        transform.rotation = targetSpawn.rotation;
        verticalVelocity = 0f; // Reset downward falling speed

        // 3. Re-enable CharacterController and sync physics
        if (myCC != null) myCC.enabled = true;
        Physics.SyncTransforms();
    }
}