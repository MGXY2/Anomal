using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMove : MonoBehaviour
{
    public static PlayerMove Instance { get; private set; }
    public static Transform PlayerTransform { get; private set; }
    public static bool isJumpscareActive = false;

    [Header("Movement Settings")]
    public float playerSpeed = 10f;
    public float momentumDamping = 5f;

    [Header("1. Camera Head Bob & Eye Level")]
    public Transform cameraTransform;
    [Tooltip("Default eye height from the floor (1.6m - 1.7m is standard human eye level).")]
    public float eyeHeight = 1.65f;
    public float camBobSpeed = 10f;
    public float camBobAmountY = 0.04f;
    public float camBobAmountX = 0.02f;
    public float camSmoothSpeed = 10f;

    [Header("2. Gun 2D Bob (Position Only - No 3D Tilt)")]
    public Transform gunTransform;
    public float gunBobAmountY = 0.035f;
    public float gunBobAmountX = 0.025f;
    public float gunPhaseShift = 0.85f;
    public float gunSmoothSpeed = 8f;
    public float gunPosSwayAmount = 0.012f;

    [Header("3. Flashlight 3D Tilt & Turning Lag")]
    public Transform flashlightTransform;
    public float lightWalkTilt = 3.5f;
    public float lightTurnLagAmount = 7f;
    public float maxLightLagAngle = 14f;
    public float lightLagSpeed = 4.5f;

    [Header("Footstep Audio")]
    public AudioSource footstepSource;
    public AudioClip[] footstepClips;
    public float stepInterval = 0.45f;
    private float stepTimer;

    private CharacterController myCC;
    private Vector3 inputVector;
    private float verticalVelocity;
    private float gravity = -20f;
    private bool isWalking;

    private float bobTimer = 0f;
    private Vector3 camDefaultLocalPos;
    private Vector3 gunDefaultLocalPos;
    private Quaternion lightDefaultLocalRot;

    private Vector3 targetCamPos;
    private Vector3 currentCamBobPos;
    private Vector3 targetGunPos;
    private Quaternion targetLightRot;

    private float shakeTimer = 0f;
    private float shakeTotalDuration = 0f;
    private float currentShakeIntensity = 0f;
    private Vector3 currentRecoilJolt = Vector3.zero;
    private Vector3 currentShakeOffset = Vector3.zero;
    private bool isConstantShake = false;

    private float defaultFootstepVol = 1f;
    private float defaultFlashVol = 1f;
    private float defaultGunVol = 1f;
        

    [Header("Flashlight Flicker")]
    [Tooltip("Sound played once when the flashlight begins flickering (e.g., electrical spark, hum, or bulb buzz).")]
    public AudioClip flashlightFlickerSFX;
    [Tooltip("AudioSource used to play the flicker sound (leave empty to auto-use footstepSource).")]
    public AudioSource flashlightAudioSource;
    private Coroutine flashlightFlickerCoroutine;
    private Coroutine lowerWeaponCoroutine;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            PlayerTransform = transform;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        myCC = GetComponent<CharacterController>();
    }

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cameraTransform != null)
        {
            // FIX: If camera local Y is too low (waist/floor), snap it to human eye height!
            Vector3 pos = cameraTransform.localPosition;
            if (pos.y < 1.0f)
            {
                pos.y = eyeHeight;
                cameraTransform.localPosition = pos;
            }

            camDefaultLocalPos = cameraTransform.localPosition;
            targetCamPos = camDefaultLocalPos;
            currentCamBobPos = camDefaultLocalPos;
        }

        if (gunTransform != null)
        {
            gunDefaultLocalPos = gunTransform.localPosition;
            targetGunPos = gunDefaultLocalPos;
        }

        if (flashlightTransform != null)
        {
            lightDefaultLocalRot = flashlightTransform.localRotation;
            targetLightRot = lightDefaultLocalRot;
        }

        if (footstepSource != null) defaultFootstepVol = footstepSource.volume;
        if (flashlightAudioSource != null) defaultFlashVol = flashlightAudioSource.volume;
        Gun startGun = GetComponentInChildren<Gun>(true);
        if (startGun != null && startGun.GetComponent<AudioSource>() != null)
            defaultGunVol = startGun.GetComponent<AudioSource>().volume;
    }

    void Update()
    {
        // 1. Calculate camera shake
        HandleCameraShake();

        // 2. FIX: Apply the camera shake even during jumpscare so the hold shakes!
        if (isJumpscareActive)
        {
            ApplyCameraPosition();
            return;
        }

        if (GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver)
        {
            ApplyCameraPosition();
            return;
        }

        GetInput();
        MovePlayer();
        HandleFootsteps();
        HandleBobAndLag();
        ApplyCameraPosition();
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

    void HandleBobAndLag()
    {
        if (cameraTransform == null) return;

        bool isMovingGrounded = isWalking && myCC.isGrounded && myCC.velocity.sqrMagnitude > 0.1f;
        float mouseX = (Time.timeScale > 0f) ? Input.GetAxis("Mouse X") : 0f;
        float mouseY = (Time.timeScale > 0f) ? Input.GetAxis("Mouse Y") : 0f;

        if (isMovingGrounded)
        {
            bobTimer += Time.deltaTime * camBobSpeed;

            float camOffsetY = Mathf.Sin(bobTimer) * camBobAmountY;
            float camOffsetX = Mathf.Cos(bobTimer * 0.5f) * camBobAmountX;
            targetCamPos = camDefaultLocalPos + new Vector3(camOffsetX, camOffsetY, 0f);

            if (gunTransform != null)
            {
                float gunClock = bobTimer + gunPhaseShift;
                float gunOffsetY = Mathf.Sin(gunClock) * gunBobAmountY;
                float gunOffsetX = Mathf.Cos(gunClock * 0.5f) * gunBobAmountX;

                float gunDragX = Mathf.Clamp(-mouseX * gunPosSwayAmount, -0.04f, 0.04f);
                float gunDragY = Mathf.Clamp(-mouseY * gunPosSwayAmount, -0.04f, 0.04f);

                targetGunPos = gunDefaultLocalPos + new Vector3(gunOffsetX + gunDragX, gunOffsetY + gunDragY, 0f);
            }

            if (flashlightTransform != null)
            {
                float lightClock = bobTimer + gunPhaseShift;
                float tiltPitch = Mathf.Sin(lightClock) * lightWalkTilt;
                float tiltYaw = Mathf.Cos(lightClock * 0.5f) * lightWalkTilt;
                targetLightRot = lightDefaultLocalRot * Quaternion.Euler(tiltPitch, tiltYaw, 0f);
            }
        }
        else
        {
            targetCamPos = camDefaultLocalPos;

            if (gunTransform != null)
            {
                float gunDragX = Mathf.Clamp(-mouseX * gunPosSwayAmount, -0.04f, 0.04f);
                float gunDragY = Mathf.Clamp(-mouseY * gunPosSwayAmount, -0.04f, 0.04f);
                targetGunPos = gunDefaultLocalPos + new Vector3(gunDragX, gunDragY, 0f);
            }

            if (flashlightTransform != null)
            {
                targetLightRot = lightDefaultLocalRot;
            }
        }

        if (flashlightTransform != null && Time.timeScale > 0f)
        {
            float lagYaw = Mathf.Clamp(-mouseX * lightTurnLagAmount, -maxLightLagAngle, maxLightLagAngle);
            float lagPitch = Mathf.Clamp(mouseY * lightTurnLagAmount, -maxLightLagAngle, maxLightLagAngle);

            Quaternion lagRotation = Quaternion.Euler(lagPitch, lagYaw, 0f);
            targetLightRot = targetLightRot * lagRotation;
        }

        float dt = (Time.timeScale > 0f) ? Time.deltaTime : Time.unscaledDeltaTime;
        currentCamBobPos = Vector3.Lerp(currentCamBobPos, targetCamPos, dt * camSmoothSpeed);

        if (gunTransform != null)
        {
            gunTransform.localPosition = Vector3.Lerp(gunTransform.localPosition, targetGunPos, dt * gunSmoothSpeed);
        }

        if (flashlightTransform != null)
        {
            flashlightTransform.localRotation = Quaternion.Slerp(flashlightTransform.localRotation, targetLightRot, dt * lightLagSpeed);
        }
    }

    private void ApplyCameraPosition()
    {
        if (cameraTransform != null)
        {
            cameraTransform.localPosition = currentCamBobPos + currentShakeOffset;
        }
    }

    public void TriggerCameraShake(float intensity, float duration, bool constant = false)
    {
        currentShakeIntensity = intensity;
        shakeTotalDuration = duration;
        shakeTimer = duration;
        isConstantShake = constant;

        currentRecoilJolt = new Vector3(
            Random.Range(-0.015f, 0.015f) * intensity,
            0.035f * intensity,
            -0.04f * intensity
        );
    }

    void HandleCameraShake()
    {
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(shakeTimer / shakeTotalDuration);

            // If constant, keep shake power at 100% until timer hits 0; otherwise use cubic decay
            float power = isConstantShake ? 1.0f : Mathf.Pow(progress, 3f);
            Vector3 vibration = Random.insideUnitSphere * (currentShakeIntensity * 0.025f * power);

            currentRecoilJolt = Vector3.Lerp(currentRecoilJolt, Vector3.zero, Time.unscaledDeltaTime * 16f);
            currentShakeOffset = (currentRecoilJolt * power) + vibration;
        }
        else
        {
            currentShakeOffset = Vector3.zero;
            currentRecoilJolt = Vector3.zero;
            isConstantShake = false;
        }
    }

    public void ResetCameraShakeAndRecoil()
    {
        shakeTimer = 0f;
        currentShakeOffset = Vector3.zero;
        currentRecoilJolt = Vector3.zero;

        if (cameraTransform != null)
        {
            currentCamBobPos = camDefaultLocalPos;
            cameraTransform.localPosition = camDefaultLocalPos;
        }
    }

    void HandleFootsteps()
    {
        if (isWalking && myCC.isGrounded && myCC.velocity.sqrMagnitude > 0.1f)
        {
            stepTimer += Time.deltaTime;
            if (stepTimer >= stepInterval)
            {
                PlayFootstep();
                stepTimer = 0f;
            }
        }
        else
        {
            stepTimer = stepInterval * 0.8f;
        }
    }

    void PlayFootstep()
    {
        if (footstepSource == null || footstepClips == null || footstepClips.Length == 0) return;

        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
        footstepSource.pitch = Random.Range(0.9f, 1.1f);
        footstepSource.PlayOneShot(clip);
    }

    // Smoothly drops the gun downward and dims the flashlight out during jumpscare
    public void LowerWeaponAndLightForJumpscare(float duration = 0.18f, float dropDistance = 0.55f)
    {
        if (flashlightFlickerCoroutine != null)
        {
            StopCoroutine(flashlightFlickerCoroutine);
            flashlightFlickerCoroutine = null;
        }

        // Cancel any active gun firing anim/flash immediately
        Gun gun = GetComponentInChildren<Gun>(true);
        if (gun != null) gun.ResetGun();

        if (lowerWeaponCoroutine != null) StopCoroutine(lowerWeaponCoroutine);
        lowerWeaponCoroutine = StartCoroutine(LowerWeaponRoutine(duration, dropDistance));
    }

    private IEnumerator LowerWeaponRoutine(float duration, float dropDistance)
    {
        Vector3 startGunPos = gunTransform != null ? gunTransform.localPosition : Vector3.zero;
        Vector3 targetGunPos = gunDefaultLocalPos + new Vector3(0f, -dropDistance, 0f);

        Light flashLight = null;
        float startFlashIntensity = 0f;
        if (flashlightTransform != null)
        {
            flashLight = flashlightTransform.GetComponentInChildren<Light>();
            if (flashLight != null) startFlashIntensity = flashLight.intensity;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float curve = t * t; // Accelerating drop downward

            if (gunTransform != null)
            {
                gunTransform.localPosition = Vector3.Lerp(startGunPos, targetGunPos, curve);
            }

            if (flashLight != null)
            {
                flashLight.intensity = Mathf.Lerp(startFlashIntensity, 0f, t);
            }

            yield return null;
        }

        // Disable once out of sight, restoring flashlight intensity value so it works on respawn!
        if (gunTransform != null) gunTransform.gameObject.SetActive(false);
        if (flashLight != null) flashLight.intensity = startFlashIntensity;
        if (flashlightTransform != null) flashlightTransform.gameObject.SetActive(false);

        lowerWeaponCoroutine = null;
    }

    // Toggles both Gun and Flashlight on or off together (restores gun position!)
    public void SetWeaponAndLightActive(bool active)
    {
        if (lowerWeaponCoroutine != null)
        {
            StopCoroutine(lowerWeaponCoroutine);
            lowerWeaponCoroutine = null;
        }

        if (gunTransform != null)
        {
            if (active) gunTransform.localPosition = gunDefaultLocalPos; // Restore resting height!
            gunTransform.gameObject.SetActive(active);
        }

        if (flashlightTransform != null)
        {
            flashlightTransform.gameObject.SetActive(active);
        }

        if (active)
        {
            if (footstepSource != null) footstepSource.volume = defaultFootstepVol;
            if (flashlightAudioSource != null) flashlightAudioSource.volume = defaultFlashVol;
            Gun gun = GetComponentInChildren<Gun>(true);
            if (gun != null)
            {
                AudioSource gunSrc = gun.GetComponent<AudioSource>();
                if (gunSrc != null) gunSrc.volume = defaultGunVol;
                gun.ResetGun();
            }
        }
    }

    public void TeleportTo(Transform targetSpawn)
    {
        if (targetSpawn == null) return;

        isJumpscareActive = false;
        ResetCameraShakeAndRecoil();

        // FIX: Restore weapon and flashlight when entering/reloading any room!
        SetWeaponAndLightActive(true);

        if (myCC != null) myCC.enabled = false;

        transform.position = targetSpawn.position;
        transform.rotation = targetSpawn.rotation;
        verticalVelocity = 0f;

        if (myCC != null) myCC.enabled = true;
        Physics.SyncTransforms();
    }

    // Causes the player's flashlight to flicker erratically
    public void TriggerFlashlightFlicker(float duration = 0.8f, float minIntensity = 0.1f, float speed = 40f)
    {
        if (flashlightTransform == null) return;

        Light lightComp = flashlightTransform.GetComponent<Light>();
        if (lightComp == null) lightComp = flashlightTransform.GetComponentInChildren<Light>();
        if (lightComp == null) return;

        // PLAY FLICKER NOISE ONCE AT THE START
        if (flashlightFlickerSFX != null)
        {
            AudioSource sourceToUse = (flashlightAudioSource != null) ? flashlightAudioSource : footstepSource;
            if (sourceToUse != null)
            {
                sourceToUse.pitch = Random.Range(0.95f, 1.05f);
                sourceToUse.PlayOneShot(flashlightFlickerSFX);
            }
        }

        if (flashlightFlickerCoroutine != null) StopCoroutine(flashlightFlickerCoroutine);
        flashlightFlickerCoroutine = StartCoroutine(FlashlightFlickerRoutine(lightComp, duration, minIntensity, speed));
    }

    private IEnumerator FlashlightFlickerRoutine(Light targetLight, float duration, float minIntensity, float speed)
    {
        float baseIntensity = targetLight.intensity;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float noise = Mathf.PerlinNoise(Time.time * speed, 0f);
            float currentInt = Mathf.Lerp(minIntensity, baseIntensity, noise);

            // Occasional micro-blackout drops
            if (Random.value < 0.2f)
            {
                currentInt = 0f;
            }

            targetLight.intensity = currentInt;
            yield return null;
        }

        targetLight.intensity = baseIntensity;
        flashlightFlickerCoroutine = null;
    }

    public void FadeOutPlayerAudio(float duration)
    {
        StartCoroutine(FadeOutPlayerAudioRoutine(duration));
    }

    private IEnumerator FadeOutPlayerAudioRoutine(float duration)
    {
        AudioSource gunSrc = null;
        if (gunTransform != null) gunSrc = gunTransform.GetComponentInChildren<AudioSource>(true);

        float startStep = footstepSource != null ? footstepSource.volume : 0f;
        float startFlash = flashlightAudioSource != null ? flashlightAudioSource.volume : 0f;
        float startGun = gunSrc != null ? gunSrc.volume : 0f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

            if (footstepSource != null) footstepSource.volume = Mathf.Lerp(startStep, 0f, t);
            if (flashlightAudioSource != null) flashlightAudioSource.volume = Mathf.Lerp(startFlash, 0f, t);
            if (gunSrc != null) gunSrc.volume = Mathf.Lerp(startGun, 0f, t);

            yield return null;
        }
    }
}