using UnityEngine;

public class SpriteRotator : MonoBehaviour
{
    private Transform camTransform;

    void Start()
    {
        if (Camera.main != null)
        {
            camTransform = Camera.main.transform;
        }
    }

    void LateUpdate()
    {
        if (camTransform == null)
        {
            if (Camera.main != null)
                camTransform = Camera.main.transform;

            if (camTransform == null)
                return;
        }

        // Cylindrical billboard facing the camera
        Vector3 lookPos = camTransform.position;
        lookPos.y = transform.position.y;

        transform.LookAt(lookPos);
        transform.Rotate(0f, 180f, 0f);
    }
}