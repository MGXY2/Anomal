using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
[RequireComponent(typeof(AudioSource))]
public class Gun : MonoBehaviour
{
    [Header("Gun Visuals & Animation")]
    public Animator gunAnim;
    public string idleAnimationState = "Gun_Idle";

    [Header("Firing Effects (Flash & Shake)")]
    public Light muzzleFlashLight;
    public float flashPeakIntensity = 7f;
    public float flashFadeDuration = 0.12f;
    public float cameraShakeIntensity = 1.2f;
    public float cameraShakeDuration = 0.22f;

    [Header("Aim Collider Dimensions")]
    public float beamThickness = 0.15f;
    public float range = 25f;

    [Header("Combat Stats")]
    public float bigDamage = 2f;
    public float smallDamage = 1f;
    public float gunShotRadius = 20f;
    public float nextTimeToFire;
    public float fireRate = 0.6f;
    public int maxAmmo = 50;
    [SerializeField] private int ammo;
    public int CurrentAmmo => ammo;

    [Header("Gun Audio")]
    public AudioClip shootClip;
    public AudioClip emptyClip;
    public AudioClip reloadClip;
    public float reloadDelay = 0.25f;

    [Header("Collision Masks")]
    public LayerMask raycastLayerMask;
    public LayerMask enemyLayerMask;

    private BoxCollider gunTrigger;
    private AudioSource audioSource;
    private Coroutine reloadAudioCoroutine;
    private Coroutine flashCoroutine;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        ResetMuzzleFlash();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResetGun();
    }

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        ammo = Mathf.Clamp(maxAmmo, 0, maxAmmo);

        gunTrigger = GetComponent<BoxCollider>();
        gunTrigger.isTrigger = true;
        SetupAimCollider();

        if (gunAnim == null)
            gunAnim = GetComponentInChildren<Animator>();

        ResetGun();

        if (StageRandomizer.Instance != null)
        {
            Debug.Log("[Gun] StageRandomizer ditemukan!");
            StageRandomizer.Instance.RegisterStartingAmmo(ammo);
        }
        else
        {
            Debug.LogError("[Gun] StageRandomizer.Instance NULL!");
        }

        if (CanvasManager.Instance != null)
            CanvasManager.Instance.updateAmmo(ammo);
    }

    private void SetupAimCollider()
    {
        if (gunTrigger == null) return;
        gunTrigger.size = new Vector3(beamThickness, beamThickness, range);
        gunTrigger.center = new Vector3(0, 0, range * 0.5f);
    }

    private void OnValidate()
    {
        if (gunTrigger == null) gunTrigger = GetComponent<BoxCollider>();
        if (gunTrigger != null) SetupAimCollider();
    }

    private void Update()
    {
        if (PlayerMove.isJumpscareActive) return;
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
        if (StageTransitionManager.Instance != null && StageTransitionManager.Instance.IsTransitioning) return;
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver) return;

        if (Input.GetMouseButtonDown(0))
        {
            if (Time.time > nextTimeToFire && ammo > 0) Fire();
            else if (ammo <= 0 && emptyClip != null && audioSource != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(emptyClip);
            }
        }
    }

    private void Fire()
    {
        if (gunAnim != null) gunAnim.SetTrigger("Shoot");

        if (audioSource != null && shootClip != null)
        {
            audioSource.pitch = Random.Range(0.95f, 1.05f);
            audioSource.PlayOneShot(shootClip);
        }

        if (muzzleFlashLight != null)
        {
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(MuzzleFlashRoutine());
        }

        if (PlayerMove.Instance != null)
            PlayerMove.Instance.TriggerCameraShake(cameraShakeIntensity, cameraShakeDuration);

        Collider[] enemyColliders = Physics.OverlapSphere(transform.position, gunShotRadius, enemyLayerMask);
        foreach (Collider enemyCollider in enemyColliders)
        {
            EnemyAwareness awareness = enemyCollider.GetComponentInParent<EnemyAwareness>();
            if (awareness != null) awareness.isAggro = true;
        }

        EnemyManager manager = EnemyManager.Instance;
        if (manager != null)
        {
            manager.CleanDeadEnemies();

            for (int i = manager.enemiesInTrigger.Count - 1; i >= 0; i--)
            {
                Enemy enemy = manager.enemiesInTrigger[i];
                if (enemy == null) continue;

                Vector3 direction = enemy.transform.position - transform.position;
                if (Physics.Raycast(transform.position, direction.normalized, out RaycastHit hit,
                    range * 1.5f, raycastLayerMask))
                {
                    if (hit.transform == enemy.transform || hit.transform.IsChildOf(enemy.transform))
                    {
                        EnemyAwareness awareness = enemy.GetComponent<EnemyAwareness>();
                        if (awareness != null) awareness.isAggro = true;

                        float dist = Vector3.Distance(enemy.transform.position, transform.position);
                        float damageToDeal = dist > range * 0.5f ? smallDamage : bigDamage;
                        enemy.TakeDamage(damageToDeal);
                    }
                }
            }
        }

        nextTimeToFire = Time.time + fireRate;
        ammo = Mathf.Max(0, ammo - 1);

        if (StageRandomizer.Instance != null)
            StageRandomizer.Instance.RegisterAmmoTaken(1);

        if (CanvasManager.Instance != null)
            CanvasManager.Instance.updateAmmo(ammo);

        if (ammo > 0 && reloadClip != null)
        {
            if (reloadAudioCoroutine != null) StopCoroutine(reloadAudioCoroutine);
            reloadAudioCoroutine = StartCoroutine(PlayReloadAudioRoutine());
        }
        else if (reloadAudioCoroutine != null)
        {
            StopCoroutine(reloadAudioCoroutine);
            reloadAudioCoroutine = null;
        }
    }

    public void ResetGun()
    {
        ResetGunAnimation();
        ResetMuzzleFlash();

        if (reloadAudioCoroutine != null)
        {
            StopCoroutine(reloadAudioCoroutine);
            reloadAudioCoroutine = null;
        }

        nextTimeToFire = 0f;
    }

    public void ResetGunAnimation()
    {
        if (gunAnim == null) return;

        gunAnim.ResetTrigger("Shoot");
        int hash = Animator.StringToHash(idleAnimationState);

        if (gunAnim.HasState(0, hash)) gunAnim.Play(hash, 0, 0f);
        else if (gunAnim.HasState(0, Animator.StringToHash("Gun_Idle"))) gunAnim.Play("Gun_Idle", 0, 0f);
        else if (gunAnim.HasState(0, Animator.StringToHash("Idle"))) gunAnim.Play("Idle", 0, 0f);

        gunAnim.Update(0f);
    }

    private IEnumerator MuzzleFlashRoutine()
    {
        if (muzzleFlashLight == null) yield break;

        muzzleFlashLight.enabled = true;
        muzzleFlashLight.intensity = flashPeakIntensity;

        float elapsed = 0f;
        while (elapsed < flashFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / flashFadeDuration);
            muzzleFlashLight.intensity = flashPeakIntensity * Mathf.Pow(1f - t, 3f);
            yield return null;
        }

        ResetMuzzleFlash();
    }

    public void ResetMuzzleFlash()
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        if (muzzleFlashLight != null)
        {
            muzzleFlashLight.intensity = 0f;
            muzzleFlashLight.enabled = false;
        }
    }

    private IEnumerator PlayReloadAudioRoutine()
    {
        yield return new WaitForSeconds(reloadDelay);

        if (audioSource != null && reloadClip != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(reloadClip);
        }
    }

    /// <summary>Returns the actual ammo accepted by the gun after applying maxAmmo.</summary>
    public int GiveAmmo(int amount, GameObject pickup)
    {
        if (amount <= 0 || ammo >= maxAmmo) return 0;

        bool wasEmpty = ammo <= 0;
        int previousAmmo = ammo;
        ammo = Mathf.Min(maxAmmo, ammo + amount);
        int actualGiven = ammo - previousAmmo;

        if (actualGiven <= 0) return 0;

        if (pickup != null) Destroy(pickup);

        if (StageRandomizer.Instance != null)
            StageRandomizer.Instance.RegisterAmmoGiven(actualGiven);

        if (CanvasManager.Instance != null)
            CanvasManager.Instance.updateAmmo(ammo);

        if (wasEmpty && reloadClip != null)
        {
            if (reloadAudioCoroutine != null) StopCoroutine(reloadAudioCoroutine);
            reloadAudioCoroutine = StartCoroutine(PlayReloadAudioRoutine());
        }

        return actualGiven;
    }

    private void OnTriggerEnter(Collider other)
    {
        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null && EnemyManager.Instance != null)
            EnemyManager.Instance.AddEnemy(enemy);
    }

    private void OnTriggerExit(Collider other)
    {
        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null && EnemyManager.Instance != null)
            EnemyManager.Instance.RemoveEnemy(enemy);
    }
}
