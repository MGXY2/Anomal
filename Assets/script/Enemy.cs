using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyState { Idle, Transforming, Walking, Dead, Jumpscaring }

public class Enemy : MonoBehaviour, IMonster
{
    [Header("Monster Identity & Death Lore")]
    public string monsterID = "Monster_Default";
    public string MonsterID => monsterID;

    [Header("Summon State")]
    [SerializeField] private bool _isSummoned = false;
    public bool isSummoned => _isSummoned;

    [TextArea(2, 5)]
    public string[] deathExplanations = new string[]
    {
        "You were caught by the anomaly.",
        "It moves when you turn your back.",
        "Its eyesight is based on sound. Silence is your only escape."
    };

    public EnemyState currentState = EnemyState.Idle;

    [Header("Stats")]
    public float killReach = 1.3f;
    [SerializeField] protected float enemyHealth = 2f;
    [SerializeField] private float transformDuration = 1.2f;
    [SerializeField] private float fadeDuration = 2.0f;

    [Header("Hit Flash Feedback")]
    [Tooltip("Peak flash strength (1.0 = solid white silhouette, 0.7 = partial white tint).")]
    [Range(0f, 1f)] public float flashPeakAmount = 1.0f;
    [Tooltip("How fast it fades back to normal (e.g. 0.12s - 0.18s is fast but visible).")]
    public float flashFadeOutDuration = 0.15f;
    private Coroutine hitFlashCoroutine;

    [Header("General Audio")]
    public AudioClip summonSFX;
    public AudioClip constantWalkVocalSFX;
    public Vector2 vocalPitchRange = new Vector2(0.9f, 1.15f);
    public AudioClip walkFootstepSFX;
    public float stepInterval = 0.45f;
    private float stepTimer;
    public AudioClip shotHurtSFX;
    public AudioClip dieSFX;

    [Header("Audio Sources")]
    public AudioSource sfxAudioSource;
    public AudioSource vocalAudioSource;

    [Header("Visual References")]
    public Animator anim;
    public SpriteRenderer spriteRenderer;
    public GameObject gunHitEffect;

    protected NavMeshAgent agent;
    private Collider enemyCollider;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyCollider = GetComponent<Collider>();

        if (anim == null) anim = GetComponentInChildren<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        SetupAudioSources();
    }

    private void SetupAudioSources()
    {
        if (sfxAudioSource == null)
        {
            sfxAudioSource = gameObject.AddComponent<AudioSource>();
            sfxAudioSource.spatialBlend = 1f;
            sfxAudioSource.playOnAwake = false;
        }

        if (vocalAudioSource == null)
        {
            vocalAudioSource = gameObject.AddComponent<AudioSource>();
            vocalAudioSource.spatialBlend = 1f;
            vocalAudioSource.loop = true;
            vocalAudioSource.playOnAwake = false;
        }
    }

    private void Start()
    {
        SetTagRecursively(gameObject, "Objects");

        if (spriteRenderer != null && spriteRenderer.material.HasProperty("_FlashAmount"))
        {
            spriteRenderer.material.SetFloat("_FlashAmount", 0f);
        }
    }

    private void Update()
    {
        // 1. FIX: If dead or jumpscaring, ensure the looping audio is completely STOPPED
        if (currentState == EnemyState.Dead || currentState == EnemyState.Jumpscaring)
        {
            return;
        }

        if (Time.timeScale == 0f)
        {
            if (vocalAudioSource != null && vocalAudioSource.isPlaying) vocalAudioSource.Pause();
            return;
        }
        else
        {
            if (vocalAudioSource != null && currentState == EnemyState.Walking && !vocalAudioSource.isPlaying)
            {
                vocalAudioSource.UnPause();
            }
        }

        if (currentState == EnemyState.Walking)
        {
            HandleWalkAudio();
            CheckLethalReach();
        }
    }

    // Stops the constant vocal loop on this enemy
    public void StopConstantAudio()
    {
        if (vocalAudioSource != null)
        {
            vocalAudioSource.Stop();
        }
    }

    // Static helper to silence all enemies in the scene on Game Over
    public static void StopAllEnemyConstantAudio()
    {
        // No arguments needed in current Unity versions
        Enemy[] allEnemies = FindObjectsByType<Enemy>();
        foreach (var enemy in allEnemies)
        {
            if (enemy != null && enemy.vocalAudioSource != null)
            {
                enemy.vocalAudioSource.Stop();
            }
        }
    }

    private void CheckLethalReach()
    {
        Transform player = PlayerMove.PlayerTransform;
        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.position);
        float verticalDist = Mathf.Abs(transform.position.y - player.position.y);

        if (dist <= killReach && verticalDist <= 2.0f)
        {
            KillPlayer();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (currentState == EnemyState.Walking && other.CompareTag("Player"))
        {
            KillPlayer();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (currentState == EnemyState.Walking && collision.gameObject.CompareTag("Player"))
        {
            KillPlayer();
        }
    }

    public void KillPlayer()
    {
        // Try jumpscare first
        EnemyJumpscare jumpscare = GetComponent<EnemyJumpscare>();
        if (jumpscare != null)
        {
            jumpscare.StartJumpscare();
        }
        else if (GameOverManager.Instance != null && !GameOverManager.Instance.IsGameOver)
        {
            GameOverManager.Instance.TriggerGameOver(this);
        }
    }

    private void HandleWalkAudio()
    {
        if (vocalAudioSource != null && constantWalkVocalSFX != null)
        {
            if (!vocalAudioSource.isPlaying)
            {
                vocalAudioSource.clip = constantWalkVocalSFX;
                vocalAudioSource.pitch = Random.Range(vocalPitchRange.x, vocalPitchRange.y);
                vocalAudioSource.Play();
            }
        }

        if (agent != null && agent.velocity.sqrMagnitude > 0.05f)
        {
            stepTimer += Time.deltaTime;
            if (stepTimer >= stepInterval)
            {
                stepTimer = 0f;
                PlayFootstep();
            }
        }
        else
        {
            stepTimer = stepInterval * 0.8f;
        }
    }

    private void PlayFootstep()
    {
        if (sfxAudioSource != null && walkFootstepSFX != null)
        {
            sfxAudioSource.pitch = Random.Range(0.88f, 1.12f);
            sfxAudioSource.PlayOneShot(walkFootstepSFX);
        }
    }

    public void SetEnemyTag()
    {
        SetTagRecursively(gameObject, "Enemy");
    }

    private void SetTagRecursively(GameObject obj, string newTag)
    {
        obj.tag = newTag;
        foreach (Transform child in obj.transform)
        {
            child.tag = newTag;
        }
    }

    public string GetDeathExplanation(int deathCount)
    {
        if (deathExplanations == null || deathExplanations.Length == 0)
            return "You succumbed to the anomaly...";

        int index = Mathf.Clamp(deathCount, 0, deathExplanations.Length - 1);
        return deathExplanations[index];
    }

    public virtual void TakeDamage(float damage)
    {
        if (currentState == EnemyState.Dead) return;

        Summon();
        SetEnemyTag();

        if (sfxAudioSource != null && shotHurtSFX != null)
        {
            sfxAudioSource.pitch = Random.Range(0.92f, 1.08f);
            sfxAudioSource.PlayOneShot(shotHurtSFX);
        }

        if (gunHitEffect != null)
        {
            Instantiate(gunHitEffect, transform.position, Quaternion.identity);
        }

        // TRIGGER INSTANT FLASH -> SMOOTH FADE OUT
        if (spriteRenderer != null)
        {
            if (hitFlashCoroutine != null) StopCoroutine(hitFlashCoroutine);
            hitFlashCoroutine = StartCoroutine(HitFlashRoutine());
        }

        enemyHealth -= damage;

        if (currentState == EnemyState.Idle)
        {
            TriggerTransformation();
        }

        if (enemyHealth <= 0f)
        {
            Die();
        }
    }

    public void Summon()
    {
        if (_isSummoned) return;
        _isSummoned = true;

        if (StageManager.Instance != null)
        {
            StageManager.Instance.NotifyEnemySummoned(gameObject);
        }
    }

    private IEnumerator HitFlashRoutine()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer == null) yield break;

        Material mat = spriteRenderer.material;

        // 1. Instant peak flash on Frame 0
        mat.SetFloat("_FlashAmount", flashPeakAmount);

        // 2. Smoothly fade out (fast at first, tapers off)
        float elapsed = 0f;
        while (elapsed < flashFadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flashFadeOutDuration);

            // Ease-out curve: drops quickly then softly settles
            float currentAmount = Mathf.Lerp(flashPeakAmount, 0f, t * t);
            mat.SetFloat("_FlashAmount", currentAmount);

            yield return null;
        }

        mat.SetFloat("_FlashAmount", 0f);
        hitFlashCoroutine = null;
    }

    public void TriggerTransformation()
    {
        if (currentState != EnemyState.Idle) return;

        Summon();
        SetEnemyTag();
        StartCoroutine(TransformationRoutine());
    }

    private IEnumerator TransformationRoutine()
    {
        currentState = EnemyState.Transforming;
        if (agent != null) agent.isStopped = true;

        if (sfxAudioSource != null && summonSFX != null)
        {
            sfxAudioSource.pitch = Random.Range(0.95f, 1.05f);
            sfxAudioSource.PlayOneShot(summonSFX);
        }

        if (anim != null) anim.SetTrigger("Transform");

        yield return new WaitForSeconds(transformDuration);

        if (currentState != EnemyState.Transforming) yield break;

        currentState = EnemyState.Walking;

        if (agent != null)
            agent.isStopped = false;

        if (anim != null)
            anim.SetBool("isWalking", true);

        if (this is MonsterLampAI lampAI)
        {
            lampAI.WakeUp();
        }
    }

    protected virtual void Die()
    {
        currentState = EnemyState.Dead;

        // 1. Add to kill count / unlock exit immediately
        if (StageManager.Instance != null)
        {
            StageManager.Instance.UnregisterEnemy(gameObject);
        }

        if (vocalAudioSource != null && vocalAudioSource.isPlaying) vocalAudioSource.Stop();

        if (sfxAudioSource != null && dieSFX != null)
        {
            sfxAudioSource.pitch = Random.Range(0.95f, 1.05f);
            sfxAudioSource.PlayOneShot(dieSFX);
        }

        if (EnemyManager.Instance != null) EnemyManager.Instance.RemoveEnemy(this);

        // 2. Make completely non-interactable (disable all colliders & stop movement)
        SetTagRecursively(gameObject, "Objects");
        foreach (var col in GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (anim != null)
        {
            anim.SetBool("isWalking", false);
            anim.SetTrigger("Die");
        }

        StartCoroutine(FadeAwayRoutine());
    }

    private IEnumerator FadeAwayRoutine()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            Material mat = spriteRenderer.material;
            Color initialColor = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                mat.SetColor("_Color", new Color(initialColor.r, initialColor.g, initialColor.b, alpha));
                yield return null;
            }

            mat.SetColor("_Color", new Color(initialColor.r, initialColor.g, initialColor.b, 0f));
        }

        // 3. Make fully invisible instead of destroying (keeps audio alive!)
        foreach (var rend in GetComponentsInChildren<Renderer>())
        {
            rend.enabled = false;
        }
    }

    // Completely stops and mutes both SFX and Vocal sources on this enemy
    public void MuteAudio()
    {
        if (sfxAudioSource != null)
        {
            sfxAudioSource.Stop();
            sfxAudioSource.mute = true;
        }

        if (vocalAudioSource != null)
        {
            vocalAudioSource.Stop();
            vocalAudioSource.mute = true;
        }
    }

    // Static helper to mute all enemies in the scene
    public static void MuteAllEnemies()
    {
        Enemy[] allEnemies = FindObjectsByType<Enemy>();
        foreach (var enemy in allEnemies)
        {
            if (enemy != null) enemy.MuteAudio();
        }
    }

    // Smoothly fades out SFX and Vocal audio instead of an abrupt cut
    public void FadeOutAndStopAudio(float duration)
    {
        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(FadeOutAudioRoutine(duration));
        }
    }

    private IEnumerator FadeOutAudioRoutine(float duration)
    {
        float startSfx = sfxAudioSource != null ? sfxAudioSource.volume : 0f;
        float startVocal = vocalAudioSource != null ? vocalAudioSource.volume : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

            if (sfxAudioSource != null) sfxAudioSource.volume = Mathf.Lerp(startSfx, 0f, t);
            if (vocalAudioSource != null) vocalAudioSource.volume = Mathf.Lerp(startVocal, 0f, t);

            yield return null;
        }

        MuteAudio();
    }

    public static void FadeOutAllEnemiesAudio(float duration)
    {
        Enemy[] allEnemies = FindObjectsByType<Enemy>();
        foreach (var enemy in allEnemies)
        {
            if (enemy != null) enemy.FadeOutAndStopAudio(duration);
        }
    }
}