
using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class MonsterLampAI : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Camera playerCamera;
    public CanvasGroup flashOverlay;
    public Animator animator;
    public NavMeshAgent agent;

    [Header("Movement")]
    public float normalSpeed = 2f;
    public float flashSpeed = 7f;

    [Header("Flash Settings")]
    public float flashInterval = 8f;
    public float windUpDuration = 2f;
    public float flashDuration = 2f;

    private bool isAwake = false;
    private bool isFlashing = false;

    private Coroutine flashCoroutine;

void Start()
{

    if (agent == null)
        agent = GetComponent<NavMeshAgent>();

    if (agent == null)
    {
        return;
    }
    agent.speed = normalSpeed;
    agent.isStopped = true;

    if (flashOverlay != null)
        flashOverlay.alpha = 0f;
    else
        Debug.LogError("MONSTER LAMP: FLASH OVERLAY NULL!");
}

    void Update()
    {
        if (!isAwake)
            return;
    }

    public void WakeUp()
    {
        if (isAwake)
            return;

        if (agent == null)
        {
            return;
        }

        isAwake = true;

        agent.isStopped = false;
        agent.speed = normalSpeed;

        if (animator != null)
            animator.SetTrigger("WakeUp");

        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine()
    {
        Debug.Log("FLASH ROUTINE BERJALAN!");

        while (isAwake)
        {
            Debug.Log("MENUNGGU INTERVAL FLASH...");

            yield return new WaitForSeconds(flashInterval);

            if (!isAwake)
                yield break;

            Debug.Log("INTERVAL SELESAI!");

            if (animator != null)
                animator.SetTrigger("FlashWindUp");

            yield return new WaitForSeconds(windUpDuration);

            Debug.Log("FLASH DIMULAI!");

            yield return StartCoroutine(PerformFlash());
        }
    }
    bool IsVisibleToCamera()
    {
        if (playerCamera == null)
            return false;

        Renderer[] renderers =
            GetComponentsInChildren<Renderer>();

        Plane[] planes =
            GeometryUtility.CalculateFrustumPlanes(playerCamera);

        foreach (Renderer rend in renderers)
        {
            if (rend.enabled &&
                GeometryUtility.TestPlanesAABB(
                    planes, rend.bounds))
            {
                return true;
            }
        }

        return false;
    }

    IEnumerator PerformFlash()
    {
        Debug.Log("PERFORM FLASH DIMULAI");

        if (flashOverlay == null)
        {
            Debug.LogError("Flash Overlay NULL!");
            yield break;
        }

        isFlashing = true;

        // Munculkan UI
        flashOverlay.alpha = 1f;

        // Percepat monster
        if (agent != null)
            agent.speed = flashSpeed;

        Debug.Log("FLASH MUNCUL!");

        yield return new WaitForSeconds(flashDuration);

        // Hilangkan UI
        flashOverlay.alpha = 0f;

        // Kembalikan kecepatan
        if (agent != null)
            agent.speed = normalSpeed;

        isFlashing = false;

        Debug.Log("FLASH MENGHILANG!");
    }

}
