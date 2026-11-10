using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyJumpscare : MonoBehaviour
{
    [Header("1. Distances & Offsets")]
    [Tooltip("How far the monster steps back relative to player for the wind-up (keeps world Y pos).")]
    public float initialDistance = 3.0f;
    [Tooltip("How close the monster lunges to the player camera.")]
    public float zoomDistance = 0.85f;
    [Tooltip("Adjustable height offset during zoom-in so different enemy sizes match eye level.")]
    public float zoomYOffset = -0.1f;
    [Tooltip("Adjustable horizontal offset (nudge left/right if 2D sprite artwork or pivot is skewed).")]
    public float zoomXOffset = 0f;

    [Header("2. Wall & Obstacle Avoidance")]
    [Tooltip("If checked, automatically repositions monster into clear hallway space if obstructed by a wall.")]
    public bool avoidWallObstruction = true;
    [Tooltip("Layers considered walls/geometry. Automatically excludes Player and Enemy layers.")]
    public LayerMask obstacleMask = ~0;
    [Tooltip("Minimum open distance required in front of the player before looking for a clearer angle.")]
    public float minClearanceThreshold = 2.0f;

    [Header("3. Phase Durations")]
    public float windUpDuration = 0.8f;
    public float zoomDuration = 0.2f;

    [Header("4. Phase 3: Zoomed Hold & Camera Shake")]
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
    public AudioClip screamSFX;
    public AudioClip attackSFX;
    public AudioClip lightFlickerSFX;
    public AudioSource jumpscareAudioSource;

    [Header("7. Animations")]
    public Animator anim;
    public string windUpTrigger = "WindUp";
    public string attackTrigger = "Attack";

    private bool isJumpscaring = false;
    private Coroutine flickerCoroutine;

    private void Awake()
    {
        if (anim == null) anim = GetComponentInChildren<Animator>();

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

    private IEnumerator JumpscareRoutine()
    {
        isJumpscaring = true;
        PlayerMove.isJumpscareActive = true;

        // 1. Mute all ambient enemy audio
        Enemy enemyComponent = GetComponent<Enemy>();
        if (enemyComponent != null)
        {
            enemyComponent.currentState = EnemyState.Jumpscaring;
            enemyComponent.MuteAudio();
        }
        Enemy.MuteAllEnemies();

        EnemyMovement phantomMove = GetComponent<EnemyMovement>();
        if (phantomMove != null)
        {
            phantomMove.MuteAudio();
            phantomMove.enabled = false;
        }
        EnemyMovement.MuteAllPhantoms();

        // 2. Play scream immediately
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

        // Hide weapons and flashlight
        if (PlayerMove.Instance != null)
        {
            PlayerMove.Instance.SetWeaponAndLightActive(false);
        }

        // Clear active smoke particles so they don't block the camera
        ParticleSystem mist = GetComponentInChildren<ParticleSystem>();
        if (mist != null)
        {
            mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // 3. CREATE JUMPSCARE LIGHT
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

        // 4. SMART LINE-OF-SIGHT & OPEN SPACE CALCULATION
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

        // Calculate natural standing height offset relative to the player
        float naturalStandingHeight = transform.position.y - player.position.y;

        // Position enemy at wind-up spot at its exact standing floor height
        Vector3 startPos = player.position + (chosenDir * targetDistance);
        startPos.y = player.position.y + naturalStandingHeight;

        transform.position = startPos;
        transform.rotation = Quaternion.LookRotation(-chosenDir);

        // Stop walk animation
        if (anim != null)
        {
            anim.SetBool("isWalking", false);
            anim.ResetTrigger(attackTrigger);

            if (!string.IsNullOrEmpty(windUpTrigger))
            {
                anim.SetTrigger(windUpTrigger);
                if (anim.HasState(0, Animator.StringToHash(windUpTrigger)))
                {
                    anim.Play(windUpTrigger, 0, 0f);
                }
            }
        }

        // Smoothly turn the player body towards the clear direction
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

        // PHASE 2: ZOOM-IN
        if (anim != null)
        {
            anim.SetBool("isWalking", false);
            anim.ResetTrigger(windUpTrigger);

            if (!string.IsNullOrEmpty(attackTrigger))
            {
                anim.SetTrigger(attackTrigger);
                if (anim.HasState(0, Animator.StringToHash(attackTrigger)))
                {
                    anim.Play(attackTrigger, 0, 0f);
                }
            }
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

        // PHASE 3: HOLD ON FACE & SHAKE (+ FLICKER LIGHT)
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

        // CLEANUP
        if (flickerCoroutine != null) StopCoroutine(flickerCoroutine);
        if (fillLightObj != null) Destroy(fillLightObj);

        PlayerMove.isJumpscareActive = false;

        FinishJumpscare();
    }

    // Finds unobstructed line-of-sight direction for the jumpscare
    private Vector3 FindClearJumpscareDirection(Vector3 playerPos, Vector3 enemyPos, out float clearanceDistance)
    {
        // Exclude Player and Enemy colliders from hitting our raycast
        int mask = obstacleMask & ~(LayerMask.GetMask("Player", "Enemy"));

        Vector3 originalDir = (enemyPos - playerPos);
        originalDir.y = 0f;
        if (originalDir.sqrMagnitude < 0.01f) originalDir = PlayerMove.PlayerTransform.forward;
        originalDir.Normalize();

        Vector3 rayOrigin = playerPos + Vector3.up * 1.3f; // Camera / eye level

        // 1. Direct path check: Is there a wall between player and monster?
        if (Physics.Raycast(rayOrigin, originalDir, out RaycastHit hit, initialDistance + 0.3f, mask))
        {
            // If there's enough space (>= minClearanceThreshold), keep this direction and clamp before the wall
            if (hit.distance >= minClearanceThreshold)
            {
                clearanceDistance = Mathf.Min(initialDistance, hit.distance - 0.5f);
                return originalDir;
            }
        }
        else
        {
            // Fully open direct path
            clearanceDistance = initialDistance;
            return originalDir;
        }

        // 2. Direct path is blocked by a wall! Sweep 12 angles around player to find open corridor space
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
                // Found a completely open hallway with zero obstacles
                clearanceDistance = initialDistance;
                return testDir;
            }
        }

        // Clamp so the monster stays just inside the clearest hallway space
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