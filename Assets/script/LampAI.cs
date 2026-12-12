using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using System.Collections;

public class MonsterLampAI : Enemy
{
    [Header("Lamp AI References")]
    public Transform player;
    public Camera playerCamera;
    public Light lampLight;
    public CanvasGroup flashOverlay;
    public CanvasGroup uiOverlay;

    [Header("4. Flashbang Afterimage Effect")]
    [Tooltip("Place this ABOVE FlashOverlay in the Hierarchy (behind White UI). Set Peak Alpha to 1.0 to hide the running monster behind the frozen snapshot!")]
    public CanvasGroup afterImageOverlay;
    [Range(0f, 1f)] public float afterImagePeakAlpha = 1.0f;
    public RawImage afterImageRawImage;
    public bool captureScreenAfterimage = true;

    [Header("Overlay Shake Settings")]
    public float uiOverlayShakeIntensity = 15f;

    [Header("Vision & Line of Sight (No Distance Limit)")]
    public Transform visionTarget;
    public LayerMask obstructionMask = ~0;

    [Header("Movement & Speed (Zero Momentum)")]
    public float normalSpeed = 2f;
    public float flashSpeed = 8f;
    public float fastMoveDuration = 1.2f;

    [Header("Animation & Footstep Scaling")]
    public float normalWalkAnimSpeed = 0.75f;
    public float fastWalkAnimSpeed = 2.0f;
    public float normalStepInterval = 0.45f;
    public float fastStepInterval = 0.18f;

    [Header("Flash Fade-In Settings")]
    public float flashInterval = 3f;
    [Tooltip("Recovery cooldown AFTER getting flashed before the normal gaze interval starts counting again.")]
    public float recoveryInterval = 5f;
    public float windUpDuration = 2f;
    public float lightIncreaseDuration = 0.25f;
    public float flashLightPeakIntensity = 12f;
    public float blindFadeInDuration = 0.2f;

    [Header("Flash Parallel Fade-Out Settings (Independent Durations)")]
    public float lampFadeOutDuration = 1.5f;
    public float whiteUIFadeOutDuration = 3.0f;
    public float uiOverlayFadeOutDuration = 4.0f;
    public float afterImageFadeOutDuration = 5.0f;
    [Range(1f, 5f)] public float blindFadeCurvePower = 2.5f;
    public float forcedFadeOutSpeed = 4f;

    [Header("Lamp Flash Audio")]
    public AudioClip flashWindUpSFX;
    public AudioClip flashSFX;

    private bool isAwake = false;
    private bool forceFadeOut = false;
    private bool isDead = false;
    private bool isShakingUIOverlay = false;

    private float normalLightIntensity = 1f;

    private RectTransform uiOverlayRect;
    private Vector2 originalUIOverlayPos;
    private Texture2D capturedAfterImageTex;

    private Coroutine flashLoopCoroutine;
    private Coroutine activeStepCoroutine;
    private Coroutine fadeOutCoroutine;
    private Coroutine overlayShakeCoroutine;

    protected override void Awake()
    {
        base.Awake();

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (agent != null)
        {
            agent.acceleration = 9999f;
            agent.angularSpeed = 999f;
            agent.autoBraking = false;
            agent.speed = normalSpeed;
            agent.isStopped = true;
        }

        if (lampLight == null)
            lampLight = GetComponentInChildren<Light>();

        if (lampLight != null)
            normalLightIntensity = lampLight.intensity;

        if (visionTarget == null)
            visionTarget = transform;

        if (uiOverlay != null)
        {
            uiOverlayRect = uiOverlay.GetComponent<RectTransform>();
            if (uiOverlayRect != null) originalUIOverlayPos = uiOverlayRect.anchoredPosition;
            uiOverlay.alpha = 0f;
        }

        if (flashOverlay != null) flashOverlay.alpha = 0f;
        if (afterImageOverlay != null) afterImageOverlay.alpha = 0f;
        if (afterImageRawImage != null) afterImageRawImage.color = Color.white;

        LinkAllFlashCanvases();
    }

    public void WakeUp()
    {
        if (isAwake || isDead || currentState == EnemyState.Jumpscaring)
            return;

        if (player == null && PlayerMove.PlayerTransform != null)
            player = PlayerMove.PlayerTransform;

        if (playerCamera == null)
            playerCamera = Camera.main;

        // Re-link canvases to Player Camera now that player is guaranteed active
        LinkAllFlashCanvases();

        if (agent == null)
            return;

        isAwake = true;
        SnapToNormalSpeed();

        SafeSetTrigger("WakeUp");

        flashLoopCoroutine = StartCoroutine(FlashLoopRoutine());
    }

    // FIX: Automatically links Screen Space - Camera canvases to Player Camera so Sort Order works with Pause Menu!
    private void LinkAllFlashCanvases()
    {
        Camera cam = playerCamera != null ? playerCamera : Camera.main;
        if (cam == null && PlayerMove.Instance != null && PlayerMove.Instance.cameraTransform != null)
        {
            cam = PlayerMove.Instance.cameraTransform.GetComponent<Camera>();
        }
        if (cam == null) return;

        BindCanvasCamera(flashOverlay, cam);
        BindCanvasCamera(uiOverlay, cam);
        BindCanvasCamera(afterImageOverlay, cam);
    }

    private void BindCanvasCamera(CanvasGroup cg, Camera cam)
    {
        if (cg == null || cam == null) return;
        Canvas c = cg.GetComponentInParent<Canvas>();
        if (c != null && c.renderMode == RenderMode.ScreenSpaceCamera)
        {
            c.worldCamera = cam;
            c.planeDistance = Mathf.Max(0.18f, cam.nearClipPlane + 0.05f);
        }
    }

    private void SafeSetTrigger(string triggerName)
    {
        if (anim == null || string.IsNullOrEmpty(triggerName)) return;

        foreach (var param in anim.parameters)
        {
            if (param.name == triggerName && param.type == AnimatorControllerParameterType.Trigger)
            {
                anim.SetTrigger(triggerName);
                return;
            }
        }
    }

    private IEnumerator FlashLoopRoutine()
    {
        while (isAwake && !isDead && currentState != EnemyState.Jumpscaring)
        {
            // 1. GAZE-TRIGGERED INTERVAL
            float intervalElapsed = 0f;
            while (intervalElapsed < flashInterval)
            {
                if (!isAwake || isDead || currentState == EnemyState.Jumpscaring) yield break;

                if (IsVisibleToCamera())
                {
                    intervalElapsed += Time.deltaTime;
                }

                yield return null;
            }

            if (!isAwake || isDead || currentState == EnemyState.Jumpscaring)
                yield break;

            // 2. WIND-UP PHASE
            if (anim != null)
            {
                anim.speed = 1f;
                anim.SetBool("isWalking", false);
                SafeSetTrigger("FlashWindUp");
            }

            if (sfxAudioSource != null && flashWindUpSFX != null)
            {
                sfxAudioSource.pitch = 1f;
                sfxAudioSource.PlayOneShot(flashWindUpSFX);
            }

            float windElapsed = 0f;
            while (windElapsed < windUpDuration)
            {
                if (!isAwake || isDead || currentState == EnemyState.Jumpscaring) yield break;

                if (agent != null && agent.enabled && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }

                windElapsed += Time.deltaTime;
                yield return null;
            }

            if (!isAwake || isDead || currentState == EnemyState.Jumpscaring)
                yield break;

            // 3. FLASH CHECK
            if (IsVisibleToCamera())
            {
                LinkAllFlashCanvases();

                if (fadeOutCoroutine != null)
                {
                    StopCoroutine(fadeOutCoroutine);
                    fadeOutCoroutine = null;
                }

                // Step A: Lamp surges EARLY
                activeStepCoroutine = StartCoroutine(IncreaseLightRoutine());
                yield return activeStepCoroutine;

                if (isDead || currentState == EnemyState.Jumpscaring) yield break;

                // Capture live screen right before White UI fades in (monster still frozen!)
                if (captureScreenAfterimage && afterImageRawImage != null)
                {
                    yield return new WaitForEndOfFrame();
                    if (capturedAfterImageTex != null) Destroy(capturedAfterImageTex);
                    capturedAfterImageTex = ScreenCapture.CaptureScreenshotAsTexture();
                    afterImageRawImage.texture = capturedAfterImageTex;
                }

                if (sfxAudioSource != null && flashSFX != null)
                {
                    sfxAudioSource.pitch = 1f;
                    sfxAudioSource.PlayOneShot(flashSFX);
                }

                StartUIOverlayShake();

                // Step B: Fade in White UI + UI Overlay (sets Afterimage alpha instantly on final frame!)
                activeStepCoroutine = StartCoroutine(FadeInBothUIRoutine());
                yield return activeStepCoroutine;

                if (isDead || currentState == EnemyState.Jumpscaring) yield break;

                // 4. WHITE UI IS FULLY OUT -> FAST SURGE & PARALLEL FADE-OUTS
                SnapToFlashSpeed();

                forceFadeOut = false;
                fadeOutCoroutine = StartCoroutine(FadeOutAllParallelRoutine());

                float fastElapsed = 0f;
                while (fastElapsed < fastMoveDuration)
                {
                    if (!isAwake || isDead || currentState == EnemyState.Jumpscaring) yield break;
                    fastElapsed += Time.deltaTime;
                    yield return null;
                }

                SnapToNormalSpeed();

                // Recovery interval after a flash before normal gaze-interval starts again
                float recElapsed = 0f;
                while (recElapsed < recoveryInterval)
                {
                    if (!isAwake || isDead || currentState == EnemyState.Jumpscaring) yield break;
                    recElapsed += Time.deltaTime;
                    yield return null;
                }
            }
            else
            {
                SnapToNormalSpeed();
            }
        }

        flashLoopCoroutine = null;
    }

    private void StartUIOverlayShake()
    {
        if (uiOverlayRect == null) return;
        isShakingUIOverlay = true;
        if (overlayShakeCoroutine != null) StopCoroutine(overlayShakeCoroutine);
        overlayShakeCoroutine = StartCoroutine(UIOverlayShakeRoutine());
    }

    private void StopUIOverlayShake()
    {
        isShakingUIOverlay = false;
        if (overlayShakeCoroutine != null)
        {
            StopCoroutine(overlayShakeCoroutine);
            overlayShakeCoroutine = null;
        }
        if (uiOverlayRect != null)
        {
            uiOverlayRect.anchoredPosition = originalUIOverlayPos;
        }
    }

    private IEnumerator UIOverlayShakeRoutine()
    {
        while (isShakingUIOverlay && uiOverlayRect != null)
        {
            if (Time.timeScale > 0f)
            {
                Vector2 offset = Random.insideUnitCircle * uiOverlayShakeIntensity;
                uiOverlayRect.anchoredPosition = originalUIOverlayPos + offset;
            }
            yield return null;
        }

        if (uiOverlayRect != null) uiOverlayRect.anchoredPosition = originalUIOverlayPos;
        overlayShakeCoroutine = null;
    }

    private void SnapToFlashSpeed()
    {
        stepInterval = fastStepInterval;

        if (anim != null)
        {
            anim.speed = fastWalkAnimSpeed;
            anim.SetBool("isWalking", true);
        }

        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        agent.isStopped = false;
        agent.speed = flashSpeed;

        Vector3 dir = agent.steeringTarget - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f && player != null)
        {
            dir = player.position - transform.position;
            dir.y = 0f;
        }

        if (dir.sqrMagnitude > 0.001f)
        {
            agent.velocity = dir.normalized * flashSpeed;
        }
    }

    private void SnapToNormalSpeed()
    {
        stepInterval = normalStepInterval;

        if (anim != null)
        {
            anim.speed = normalWalkAnimSpeed;
            anim.SetBool("isWalking", true);
        }

        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        agent.isStopped = false;
        agent.speed = normalSpeed;

        if (agent.velocity.magnitude > normalSpeed)
        {
            agent.velocity = agent.velocity.normalized * normalSpeed;
        }
    }

    private IEnumerator IncreaseLightRoutine()
    {
        if (lampLight == null) yield break;

        float startInt = lampLight.intensity;
        float elapsed = 0f;

        while (elapsed < lightIncreaseDuration && !forceFadeOut && !isDead)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, lightIncreaseDuration));
            lampLight.intensity = Mathf.Lerp(startInt, flashLightPeakIntensity, t);
            yield return null;
        }

        if (!forceFadeOut && !isDead)
            lampLight.intensity = flashLightPeakIntensity;
    }

    private IEnumerator FadeInBothUIRoutine()
    {
        if (flashOverlay == null && uiOverlay == null)
        {
            if (afterImageOverlay != null && !forceFadeOut && !isDead)
                afterImageOverlay.alpha = afterImagePeakAlpha;
            yield break;
        }

        forceFadeOut = false;
        float startWhite = flashOverlay != null ? flashOverlay.alpha : 0f;
        float startUI = uiOverlay != null ? uiOverlay.alpha : 0f;
        float elapsed = 0f;

        while (elapsed < blindFadeInDuration && !forceFadeOut && !isDead)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, blindFadeInDuration));

            if (flashOverlay != null) flashOverlay.alpha = Mathf.Lerp(startWhite, 1f, t);
            if (uiOverlay != null) uiOverlay.alpha = Mathf.Lerp(startUI, 1f, t);

            yield return null;
        }

        if (!forceFadeOut && !isDead)
        {
            if (flashOverlay != null) flashOverlay.alpha = 1f;
            if (uiOverlay != null) uiOverlay.alpha = 1f;
            if (afterImageOverlay != null) afterImageOverlay.alpha = afterImagePeakAlpha;
        }
    }

    private IEnumerator FadeOutAllParallelRoutine()
    {
        float startLightInt = lampLight != null ? lampLight.intensity : normalLightIntensity;
        float startWhiteAlpha = flashOverlay != null ? flashOverlay.alpha : 0f;
        float startUIAlpha = uiOverlay != null ? uiOverlay.alpha : 0f;
        float startAfterAlpha = afterImageOverlay != null ? afterImageOverlay.alpha : 0f;

        float maxDuration = Mathf.Max(lampFadeOutDuration, whiteUIFadeOutDuration, uiOverlayFadeOutDuration, afterImageFadeOutDuration);
        float elapsed = 0f;

        while ((lampLight != null && lampLight.intensity > normalLightIntensity + 0.001f) ||
               (flashOverlay != null && flashOverlay.alpha > 0.001f) ||
               (uiOverlay != null && uiOverlay.alpha > 0.001f) ||
               (afterImageOverlay != null && afterImageOverlay.alpha > 0.001f))
        {
            if (forceFadeOut || isDead)
            {
                float step = Time.unscaledDeltaTime * forcedFadeOutSpeed;

                if (lampLight != null)
                {
                    float lightSpan = Mathf.Max(1f, flashLightPeakIntensity - normalLightIntensity);
                    lampLight.intensity = Mathf.MoveTowards(lampLight.intensity, normalLightIntensity, step * lightSpan);
                }

                if (flashOverlay != null)
                    flashOverlay.alpha = Mathf.MoveTowards(flashOverlay.alpha, 0f, step);

                if (uiOverlay != null)
                    uiOverlay.alpha = Mathf.MoveTowards(uiOverlay.alpha, 0f, step);

                if (afterImageOverlay != null)
                    afterImageOverlay.alpha = Mathf.MoveTowards(afterImageOverlay.alpha, 0f, step);
            }
            else
            {
                elapsed += Time.deltaTime;

                if (lampLight != null)
                {
                    float tLamp = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, lampFadeOutDuration));
                    lampLight.intensity = Mathf.Lerp(startLightInt, normalLightIntensity, Mathf.Pow(tLamp, blindFadeCurvePower));
                }

                if (flashOverlay != null)
                {
                    float tWhite = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, whiteUIFadeOutDuration));
                    flashOverlay.alpha = Mathf.Lerp(startWhiteAlpha, 0f, Mathf.Pow(tWhite, blindFadeCurvePower));
                }

                if (uiOverlay != null)
                {
                    float tUI = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, uiOverlayFadeOutDuration));
                    uiOverlay.alpha = Mathf.Lerp(startUIAlpha, 0f, Mathf.Pow(tUI, blindFadeCurvePower));
                }

                if (afterImageOverlay != null)
                {
                    float tAfter = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, afterImageFadeOutDuration));
                    afterImageOverlay.alpha = Mathf.Lerp(startAfterAlpha, 0f, Mathf.Pow(tAfter, blindFadeCurvePower));
                }

                if (elapsed >= maxDuration) break;
            }

            yield return null;
        }

        if (lampLight != null) lampLight.intensity = normalLightIntensity;
        if (flashOverlay != null) flashOverlay.alpha = 0f;
        if (uiOverlay != null) uiOverlay.alpha = 0f;
        if (afterImageOverlay != null) afterImageOverlay.alpha = 0f;

        StopUIOverlayShake();
        fadeOutCoroutine = null;
    }

    private bool IsVisibleToCamera()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerCamera == null)
            return false;

        Transform targetPoint = visionTarget != null ? visionTarget : transform;

        Vector3 viewportPos = playerCamera.WorldToViewportPoint(targetPoint.position);
        bool inViewport = (viewportPos.z > 0f) &&
                          (viewportPos.x >= 0f && viewportPos.x <= 1f) &&
                          (viewportPos.y >= 0f && viewportPos.y <= 1f);

        if (!inViewport)
            return false;

        int mask = obstructionMask & ~(LayerMask.GetMask("Player", "Enemy"));

        if (Physics.Linecast(playerCamera.transform.position, targetPoint.position, out RaycastHit hit, mask, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                return true;

            if (player != null && (hit.transform == player || hit.transform.IsChildOf(player)))
                return true;

            return false;
        }

        return true;
    }

    public void StopFlash()
    {
        forceFadeOut = true;

        if (flashLoopCoroutine != null) { StopCoroutine(flashLoopCoroutine); flashLoopCoroutine = null; }
        if (activeStepCoroutine != null) { StopCoroutine(activeStepCoroutine); activeStepCoroutine = null; }

        if (anim != null) anim.speed = 1f;

        if (fadeOutCoroutine == null && gameObject.activeInHierarchy)
        {
            if ((flashOverlay != null && flashOverlay.alpha > 0f) ||
                (uiOverlay != null && uiOverlay.alpha > 0f) ||
                (afterImageOverlay != null && afterImageOverlay.alpha > 0f) ||
                (lampLight != null && lampLight.intensity > normalLightIntensity))
            {
                fadeOutCoroutine = StartCoroutine(FadeOutAllParallelRoutine());
            }
            else
            {
                StopUIOverlayShake();
            }
        }
    }

    public static void StopAllFlashes()
    {
        MonsterLampAI[] lamps = FindObjectsByType<MonsterLampAI>();
        foreach (var lamp in lamps)
        {
            if (lamp != null) lamp.StopFlash();
        }
    }

    protected override void Die()
    {
        if (isDead) return;

        isDead = true;
        isAwake = false;
        forceFadeOut = true;

        if (flashLoopCoroutine != null) { StopCoroutine(flashLoopCoroutine); flashLoopCoroutine = null; }
        if (activeStepCoroutine != null) { StopCoroutine(activeStepCoroutine); activeStepCoroutine = null; }
        if (fadeOutCoroutine != null) { StopCoroutine(fadeOutCoroutine); fadeOutCoroutine = null; }

        if (agent != null && agent.enabled)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (anim != null)
        {
            anim.speed = 1f;
            anim.ResetTrigger("FlashWindUp");
        }

        if (gameObject.activeInHierarchy)
        {
            fadeOutCoroutine = StartCoroutine(FadeOutAllParallelRoutine());
        }
        else
        {
            StopUIOverlayShake();
        }

        base.Die();
    }

    private void OnDestroy()
    {
        if (capturedAfterImageTex != null)
        {
            Destroy(capturedAfterImageTex);
            capturedAfterImageTex = null;
        }
    }
}