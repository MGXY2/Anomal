using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyJumpscare : MonoBehaviour
{
    [Header("1. Distances & Offsets")]
    public float initialDistance = 3.0f;
    public float zoomDistance = 0.85f;
    public float zoomYOffset = -0.1f;
    public float zoomXOffset = 0f;

    [Header("2. Wall & Obstacle Avoidance")]
    public bool avoidWallObstruction = true;
    public LayerMask obstacleMask = ~0;
    public float minClearanceThreshold = 2.0f;

    [Header("3. Phase Durations & Weapon Drop")]
    public float windUpDuration = 0.8f;
    public float zoomDuration = 0.2f;
    public float gunDropDuration = 0.18f;
    public float gunDropDistance = 0.55f;
    public float hudFadeOutDuration = 0.18f;

    [Header("4. Zoomed Hold & Camera Shake")]
    public float shakeDelay = 0.1f;
    public float jumpscareShakeIntensity = 2.5f;
    public float jumpscareShakeDuration = 0.4f;
    public bool constantShake = true;

    [Header("5. Jumpscare Lighting")]
    public bool enableJumpscareLight = true;
    public Color jumpscareLightColor = new Color(1f, 0.95f, 0.88f);
    public float jumpscareLightIntensity = 3.5f;
    public float jumpscareLightRange = 9f;
    public bool flickerLight = true;
    public float flickerSpeed = 35f;
    public float minFlickerIntensity = 0.4f;

    [Header("6. Jumpscare Audio")]
    public float preJumpscareAudioFadeDuration = 0.25f;
    public AudioClip screamSFX;
    public AudioClip attackSFX;
    public AudioClip lightFlickerSFX;
    public AudioSource jumpscareAudioSource;

    [Header("7. Animations")]
    public Animator anim;
    public string windUpTrigger = "WindUp";
    public string attackTrigger = "Attack";

    [Header("8. Lamp Unique Flash Jumpscare Mode")]
    public bool useFlashJumpscare = false;
    public Light monsterLampLight;
    public CanvasGroup jumpscareWhiteUI;
    public CanvasGroup jumpscareOverlay;
    public float jumpscareOverlayShakeIntensity = 20f;

    [Header("Lamp Flash Jumpscare Timings")]
    public float jumpscareLightIncreaseDuration = 0.2f;
    public float jumpscareLightPeakIntensity = 15f;
    public float jumpscareFadeInDuration = 0.15f;
    public float jumpscareFlashHoldDuration = 0.25f;
    public float jumpscareLampFadeOutDuration = 0.3f;
    public float jumpscareWhiteFadeOutDuration = 0.25f;
    public float jumpscareOverlayFadeOutDuration = 0.6f;

    private bool isJumpscaring = false;
    private bool isShakingJumpscareOverlay = false;
    private Coroutine flickerCoroutine;
    private Coroutine jumpscareOverlayShakeCoroutine;
    private RectTransform jumpscareOverlayRect;
    private Vector2 originalJumpscareOverlayPos;

    private void Awake()
    {
        if (anim == null) anim = GetComponentInChildren<Animator>();
        if (monsterLampLight == null) monsterLampLight = GetComponentInChildren<Light>();

        if (jumpscareWhiteUI != null) jumpscareWhiteUI.alpha = 0f;
        if (jumpscareOverlay != null)
        {
            jumpscareOverlayRect = jumpscareOverlay.GetComponent<RectTransform>();
            if (jumpscareOverlayRect != null) originalJumpscareOverlayPos = jumpscareOverlayRect.anchoredPosition;
            jumpscareOverlay.alpha = 0f;
        }

        if (jumpscareAudioSource == null)
        {
            jumpscareAudioSource = gameObject.AddComponent<AudioSource>();
        }

        jumpscareAudioSource.spatialBlend = 0f;
        jumpscareAudioSource.playOnAwake = false;
        jumpscareAudioSource.loop = false;
        jumpscareAudioSource.mute = false;
        jumpscareAudioSource.ignoreListenerPause = true;
    }

    public void StartJumpscare()
    {
        if (isJumpscaring) return;
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver) return;

        StartCoroutine(JumpscareRoutine());
    }

    // FIX: Cleanly plays animation state WITHOUT double-triggering self-transitions!
    private void PlayAnimClean(string stateOrTriggerName)
    {
        if (anim == null || string.IsNullOrEmpty(stateOrTriggerName)) return;

        anim.speed = 1f;
        anim.ResetTrigger(windUpTrigger);
        anim.ResetTrigger(attackTrigger);
        anim.ResetTrigger("FlashWindUp");

        int hash = Animator.StringToHash(stateOrTriggerName);
        if (anim.HasState(0, hash))
        {
            anim.Play(hash, 0, 0f);
        }
        else
        {
            anim.SetTrigger(stateOrTriggerName);
        }
    }

    private IEnumerator JumpscareRoutine()
    {
        isJumpscaring = true;
        PlayerMove.isJumpscareActive = true;

        Enemy enemyComponent = GetComponent<Enemy>();
        if (enemyComponent != null)
        {
            enemyComponent.currentState = EnemyState.Jumpscaring;
        }
        Enemy.FadeOutAllEnemiesAudio(preJumpscareAudioFadeDuration);

        EnemyMovement phantomMove = GetComponent<EnemyMovement>();
        if (phantomMove != null)
        {
            phantomMove.enabled = false;
        }
        EnemyMovement.FadeOutAllPhantomsAudio(preJumpscareAudioFadeDuration);

        if (PlayerMove.Instance != null)
        {
            PlayerMove.Instance.FadeOutPlayerAudio(preJumpscareAudioFadeDuration);
        }

        MonsterLampAI.StopAllFlashes();

        if (jumpscareAudioSource != null && screamSFX != null)
        {
            jumpscareAudioSource.pitch = 1.0f;
            jumpscareAudioSource.PlayOneShot(screamSFX);
        }

        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Transform player = PlayerMove.PlayerTransform;
        Transform cam = Camera.main != null ? Camera.main.transform : null;

        if (player == null || cam == null)
        {
            FinishJumpscare();
            yield break;
        }

        if (PlayerMove.Instance != null)
        {
            PlayerMove.Instance.LowerWeaponAndLightForJumpscare(gunDropDuration, gunDropDistance);
        }

        if (CanvasManager.Instance != null)
        {
            CanvasManager.Instance.SetInteractPrompt(false);
            CanvasManager.Instance.FadeOutHUD(hudFadeOutDuration);
        }

        ParticleSystem mist = GetComponentInChildren<ParticleSystem>();
        if (mist != null)
        {
            mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // CREATE JUMPSCARE LIGHT
        GameObject fillLightObj = null;
        Light fillLight = null;

        if (enableJumpscareLight)
        {
            fillLightObj = new GameObject("JumpscareFillLight");
            fillLightObj.transform.position = cam.position - (cam.forward * 0.4f) + (Vector3.up * 0.15f);
            fillLightObj.transform.SetParent(cam);

            fillLight = fillLightObj.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = jumpscareLightColor;
            fillLight.intensity = jumpscareLightIntensity;
            fillLight.range = jumpscareLightRange;
            fillLight.shadows = LightShadows.None;
        }

        // LINE-OF-SIGHT & WALL AVOIDANCE
        float targetDistance;
        Vector3 chosenDir;

        if (avoidWallObstruction)
        {
            chosenDir = FindClearJumpscareDirection(player.position, transform.position, out targetDistance);
        }
        else
        {
            chosenDir = (transform.position - player.position);
            chosenDir.y = 0f;
            if (chosenDir.sqrMagnitude < 0.01f) chosenDir = player.forward;
            chosenDir.Normalize();
            targetDistance = initialDistance;
        }

        float naturalStandingHeight = transform.position.y - player.position.y;
        Vector3 startPos = player.position + (chosenDir * targetDistance);
        startPos.y = player.position.y + naturalStandingHeight;

        transform.position = startPos;
        transform.rotation = Quaternion.LookRotation(-chosenDir);

        // Cleanly start WindUp animation without self-transition stuttering
        if (anim != null)
        {
            anim.SetBool("isWalking", false);
            PlayAnimClean(windUpTrigger);
        }

        // Turn player body horizontally around in 0.15s
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        mouselock ml = cam.GetComponent<mouselock>();
        Quaternion targetPlayerRot = Quaternion.LookRotation(chosenDir);
        Quaternion startPlayerRot = player.rotation;
        float turnElapsed = 0f;
        float turnDuration = 0.15f;

        while (turnElapsed < turnDuration)
        {
            turnElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(turnElapsed / turnDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            player.rotation = Quaternion.Slerp(startPlayerRot, targetPlayerRot, smoothT);
            if (ml != null && ml.playerBody != null)
            {
                ml.playerBody.rotation = player.rotation;
            }

            cam.localPosition = new Vector3(0f, cam.localPosition.y, cam.localPosition.z);
            cam.localRotation = Quaternion.Euler(0f, 0f, 0f);

            yield return null;
        }

        player.rotation = targetPlayerRot;
        if (ml != null)
        {
            if (ml.playerBody != null) ml.playerBody.rotation = targetPlayerRot;
            ml.ResetPitch();
        }
        cam.localRotation = Quaternion.Euler(0f, 0f, 0f);

        if (cc != null) cc.enabled = true;
        Physics.SyncTransforms();

        // PHASE 1: WIND-UP HOLD
        float remainingWindUp = Mathf.Max(0.05f, windUpDuration - turnDuration);
        yield return new WaitForSeconds(remainingWindUp);

        // =========================================================
        // BRANCH: LAMP UNIQUE FLASH JUMPSCARE VS NORMAL LUNGE
        // =========================================================
        if (useFlashJumpscare)
        {
            float origLampIntensity = monsterLampLight != null ? monsterLampLight.intensity : 1f;

            // 1. Lamp Light surges early
            if (monsterLampLight != null)
            {
                float lightElapsed = 0f;
                while (lightElapsed < jumpscareLightIncreaseDuration)
                {
                    lightElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(lightElapsed / Mathf.Max(0.01f, jumpscareLightIncreaseDuration));
                    monsterLampLight.intensity = Mathf.Lerp(origLampIntensity, jumpscareLightPeakIntensity, t);
                    yield return null;
                }
                monsterLampLight.intensity = jumpscareLightPeakIntensity;
            }

            // 2. Attack SFX + Camera Shake + UI Overlay Shake
            if (jumpscareAudioSource != null && attackSFX != null)
            {
                jumpscareAudioSource.pitch = 1.0f;
                jumpscareAudioSource.PlayOneShot(attackSFX);
            }

            if (PlayerMove.Instance != null)
            {
                PlayerMove.Instance.TriggerCameraShake(jumpscareShakeIntensity, jumpscareShakeDuration, constantShake);
            }

            StartJumpscareOverlayShake();

            // 3. Fade in White UI + Jumpscare Overlay together
            float inElapsed = 0f;
            while (inElapsed < jumpscareFadeInDuration)
            {
                inElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(inElapsed / Mathf.Max(0.01f, jumpscareFadeInDuration));

                if (jumpscareWhiteUI != null) jumpscareWhiteUI.alpha = Mathf.Lerp(0f, 1f, t);
                if (jumpscareOverlay != null) jumpscareOverlay.alpha = Mathf.Lerp(0f, 1f, t);

                yield return null;
            }

            if (jumpscareWhiteUI != null) jumpscareWhiteUI.alpha = 1f;
            if (jumpscareOverlay != null) jumpscareOverlay.alpha = 1f;

            // 4. Peak hold
            if (jumpscareFlashHoldDuration > 0f)
            {
                yield return new WaitForSeconds(jumpscareFlashHoldDuration);
            }

            // 5. FIX: START FADE-OUT IN PARALLEL WITH GAME OVER APPEARING!
            StartCoroutine(JumpscareFlashFadeOutParallelRoutine(origLampIntensity));

            if (flickerCoroutine != null) StopCoroutine(flickerCoroutine);
            if (fillLightObj != null) Destroy(fillLightObj);

            PlayerMove.isJumpscareActive = false;

            // Game Over pops out immediately while the jumpscare white/overlay smoothly fade out on top!
            FinishJumpscare();
            yield break;
        }
        else
        {
            // --- STANDARD ZOOM-IN & ATTACK JUMPSCARE ---
            if (anim != null)
            {
                anim.SetBool("isWalking", false);
                PlayAnimClean(attackTrigger);
            }

            if (jumpscareAudioSource != null && attackSFX != null)
            {
                jumpscareAudioSource.pitch = 1.0f;
                jumpscareAudioSource.PlayOneShot(attackSFX);
            }

            Vector3 zoomTargetPos = cam.position
                + (cam.forward * zoomDistance)
                + (cam.right * zoomXOffset)
                + (Vector3.up * zoomYOffset);

            Vector3 zoomStartPos = transform.position;
            float elapsed = 0f;

            while (elapsed < zoomDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / zoomDuration);
                float curve = Mathf.Sin(t * Mathf.PI * 0.5f);
                transform.position = Vector3.Lerp(zoomStartPos, zoomTargetPos, curve);
                yield return null;
            }

            transform.position = zoomTargetPos;

            if (flickerLight && fillLight != null)
            {
                if (lightFlickerSFX != null && jumpscareAudioSource != null)
                {
                    jumpscareAudioSource.PlayOneShot(lightFlickerSFX);
                }
                flickerCoroutine = StartCoroutine(FlickerLightRoutine(fillLight, jumpscareLightIntensity));
            }

            if (shakeDelay > 0f)
            {
                yield return new WaitForSeconds(shakeDelay);
            }

            if (PlayerMove.Instance != null)
            {
                PlayerMove.Instance.TriggerCameraShake(jumpscareShakeIntensity, jumpscareShakeDuration, constantShake);
            }

            yield return new WaitForSeconds(jumpscareShakeDuration);
        }

        if (flickerCoroutine != null) StopCoroutine(flickerCoroutine);
        if (fillLightObj != null) Destroy(fillLightObj);

        PlayerMove.isJumpscareActive = false;

        FinishJumpscare();
    }

    // Runs in unscaled real-time in parallel with GameOverManager's Time.timeScale = 0!
    private IEnumerator JumpscareFlashFadeOutParallelRoutine(float origLampIntensity)
    {
        float maxFadeOut = Mathf.Max(jumpscareLampFadeOutDuration, jumpscareWhiteFadeOutDuration, jumpscareOverlayFadeOutDuration);
        float outElapsed = 0f;

        while (outElapsed < maxFadeOut)
        {
            outElapsed += Time.unscaledDeltaTime;

            if (monsterLampLight != null)
            {
                float tLamp = Mathf.Clamp01(outElapsed / Mathf.Max(0.01f, jumpscareLampFadeOutDuration));
                monsterLampLight.intensity = Mathf.Lerp(jumpscareLightPeakIntensity, origLampIntensity, tLamp);
            }

            if (jumpscareWhiteUI != null)
            {
                float tWhite = Mathf.Clamp01(outElapsed / Mathf.Max(0.01f, jumpscareWhiteFadeOutDuration));
                jumpscareWhiteUI.alpha = Mathf.Lerp(1f, 0f, tWhite);
            }

            if (jumpscareOverlay != null)
            {
                float tOverlay = Mathf.Clamp01(outElapsed / Mathf.Max(0.01f, jumpscareOverlayFadeOutDuration));
                jumpscareOverlay.alpha = Mathf.Lerp(1f, 0f, tOverlay);
            }

            yield return null;
        }

        if (monsterLampLight != null) monsterLampLight.intensity = origLampIntensity;
        if (jumpscareWhiteUI != null) jumpscareWhiteUI.alpha = 0f;
        if (jumpscareOverlay != null) jumpscareOverlay.alpha = 0f;

        StopJumpscareOverlayShake();
    }

    private void StartJumpscareOverlayShake()
    {
        if (jumpscareOverlayRect == null) return;
        isShakingJumpscareOverlay = true;
        if (jumpscareOverlayShakeCoroutine != null) StopCoroutine(jumpscareOverlayShakeCoroutine);
        jumpscareOverlayShakeCoroutine = StartCoroutine(JumpscareOverlayShakeRoutine());
    }

    private void StopJumpscareOverlayShake()
    {
        isShakingJumpscareOverlay = false;
        if (jumpscareOverlayShakeCoroutine != null)
        {
            StopCoroutine(jumpscareOverlayShakeCoroutine);
            jumpscareOverlayShakeCoroutine = null;
        }
        if (jumpscareOverlayRect != null)
        {
            jumpscareOverlayRect.anchoredPosition = originalJumpscareOverlayPos;
        }
    }

    private IEnumerator JumpscareOverlayShakeRoutine()
    {
        while (isShakingJumpscareOverlay && jumpscareOverlayRect != null)
        {
            Vector2 offset = Random.insideUnitCircle * jumpscareOverlayShakeIntensity;
            jumpscareOverlayRect.anchoredPosition = originalJumpscareOverlayPos + offset;
            yield return null;
        }

        if (jumpscareOverlayRect != null) jumpscareOverlayRect.anchoredPosition = originalJumpscareOverlayPos;
        jumpscareOverlayShakeCoroutine = null;
    }

    private Vector3 FindClearJumpscareDirection(Vector3 playerPos, Vector3 enemyPos, out float clearanceDistance)
    {
        int mask = obstacleMask & ~(LayerMask.GetMask("Player", "Enemy"));

        Vector3 originalDir = (enemyPos - playerPos);
        originalDir.y = 0f;
        if (originalDir.sqrMagnitude < 0.01f) originalDir = PlayerMove.PlayerTransform.forward;
        originalDir.Normalize();

        Vector3 rayOrigin = playerPos + Vector3.up * 1.3f;

        if (Physics.Raycast(rayOrigin, originalDir, out RaycastHit hit, initialDistance + 0.3f, mask))
        {
            if (hit.distance >= minClearanceThreshold)
            {
                clearanceDistance = Mathf.Min(initialDistance, hit.distance - 0.5f);
                return originalDir;
            }
        }
        else
        {
            clearanceDistance = initialDistance;
            return originalDir;
        }

        Vector3 bestDir = originalDir;
        float maxClearance = 0f;

        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f;
            Vector3 testDir = Quaternion.Euler(0f, angle, 0f) * originalDir;

            if (Physics.Raycast(rayOrigin, testDir, out RaycastHit sampleHit, initialDistance + 6f, mask))
            {
                if (sampleHit.distance > maxClearance)
                {
                    maxClearance = sampleHit.distance;
                    bestDir = testDir;
                }
            }
            else
            {
                clearanceDistance = initialDistance;
                return testDir;
            }
        }

        clearanceDistance = Mathf.Clamp(maxClearance - 0.5f, zoomDistance + 0.5f, initialDistance);
        return bestDir;
    }

    private IEnumerator FlickerLightRoutine(Light targetLight, float baseIntensity)
    {
        while (targetLight != null)
        {
            float noise = Mathf.PerlinNoise(Time.unscaledTime * flickerSpeed, 0f);
            float targetInt = Mathf.Lerp(minFlickerIntensity, baseIntensity, noise);

            if (Random.value < 0.12f)
            {
                targetInt = 0.1f;
            }

            targetLight.intensity = targetInt;
            yield return null;
        }
    }

    private void FinishJumpscare()
    {
        IMonster monster = GetComponent<IMonster>();

        if (GameOverManager.Instance != null && !GameOverManager.Instance.IsGameOver)
        {
            GameOverManager.Instance.TriggerGameOver(monster);
        }
    }
}