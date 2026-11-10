using UnityEngine;

public class mouselock : MonoBehaviour
{
    public float sensitivity = 150f;
    public Transform playerBody;

    private float xRotation = 0f;

    void Start()
    {
        LockMouse();
    }

    private void OnEnable()
    {
        LockMouse();
    }

    void Update()
    {
        if (PlayerMove.isJumpscareActive) return;
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver) return;
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
        if (StageTransitionManager.Instance != null && StageTransitionManager.Instance.IsTransitioning) return;

        // 2. If NOT paused, continuously ensure mouse is locked and hidden
        if (Cursor.lockState != CursorLockMode.Locked || Cursor.visible)
        {
            LockMouse();
        }

        // 3. Mouse look calculation
        float mouseX = Input.GetAxis("Mouse X") * sensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        if (playerBody != null)
        {
            playerBody.Rotate(Vector3.up * mouseX);
        }
    }

    private void LockMouse()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ResetPitch()
    {
        xRotation = 0f;
        transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
    }
}