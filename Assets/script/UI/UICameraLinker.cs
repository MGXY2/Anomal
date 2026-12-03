using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Canvas))]
public class UICameraLinker : MonoBehaviour
{
    [Header("Depth Settings")]
    [Tooltip("Base distance in front of the lens.")]
    public float basePlaneDistance = 0.18f;

    private Canvas canvas;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        LinkCamera();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        LinkCamera();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        LinkCamera();
        StartCoroutine(RebindNextFrame());
    }

    private IEnumerator RebindNextFrame()
    {
        yield return null;
        LinkCamera();
    }

    void LateUpdate()
    {
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == null)
        {
            LinkCamera();
        }
    }

    public void LinkCamera()
    {
        if (canvas == null) canvas = GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceCamera;

        Camera targetCam = Camera.main;
        if (targetCam == null && PlayerMove.Instance != null && PlayerMove.Instance.cameraTransform != null)
        {
            targetCam = PlayerMove.Instance.cameraTransform.GetComponent<Camera>();
        }

        if (targetCam != null)
        {
            canvas.worldCamera = targetCam;

            // DYNAMIC FIX: Ensures the canvas is always placed outside the camera's Near Clip zone!
            float safeDistance = Mathf.Max(basePlaneDistance, targetCam.nearClipPlane + 0.05f);
            canvas.planeDistance = safeDistance;
        }
    }
}