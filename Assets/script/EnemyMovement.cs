using System.Collections;
using UnityEngine;

public class EnemyMovement : MonoBehaviour, IMonster
{
    [Header("Monster Identity & Death Lore")]
    public string monsterID = "Phantom_Hallway";
    public string MonsterID => monsterID;

    [TextArea(2, 5)]
    public string[] deathExplanations = new string[]
    {
        "The phantom caught you in the corridor.",
        "It only walks along fixed paths. Step aside to survive.",
        "It cannot see or chase you. Timing is everything."
    };

    [Header("Movement Settings")]
    public Transform[] waypoints;
    public float moveSpeed = 3f;
    public float rotationSpeed = 5f;

    [Header("Checkpoint Death & Clean Audio Fade")]
    [Tooltip("Waypoint index where phantom counts as 'dead' for the stage exit (e.g. index 3 for the 4th waypoint).")]
    public int deathCheckpointIndex = 3;
    [Tooltip("How smoothly the hover & voice audio fades to silence over the remaining walk.")]
    public float audioFadeDuration = 2.0f;

    [Header("Visuals & Animation")]
    public Animator anim;
    public string walkAnimBool = "isWalking";
    public ParticleSystem mistParticles;

    [Header("Ambient Audio (Hover & Voices)")]
    public AudioClip hoverSFX;
    public AudioClip voicesSFX;
    public AudioSource hoverAudioSource;
    public AudioSource voiceAudioSource;

    private int currentWaypoint = 0;
    private bool isMoving = false;
    private bool hasFinished = false;
    private bool hasCountedDeath = false;
    private Coroutine audioFadeCoroutine;

    private void Awake()
    {
        if (anim == null) anim = GetComponentInChildren<Animator>();
        SetupAudioSources();
    }

    private void SetupAudioSources()
    {
        if (hoverAudioSource == null)
        {
            hoverAudioSource = gameObject.AddComponent<AudioSource>();
            hoverAudioSource.spatialBlend = 1f;
            hoverAudioSource.loop = true;
            hoverAudioSource.playOnAwake = false;
        }

        if (voiceAudioSource == null)
        {
            voiceAudioSource = gameObject.AddComponent<AudioSource>();
            voiceAudioSource.spatialBlend = 1f;
            voiceAudioSource.loop = true;
            voiceAudioSource.playOnAwake = false;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            if (hoverAudioSource != null && hoverAudioSource.isPlaying) hoverAudioSource.Pause();
            if (voiceAudioSource != null && voiceAudioSource.isPlaying) voiceAudioSource.Pause();
            return;
        }
        else
        {
            if (isMoving && !hasFinished && !hasCountedDeath)
            {
                if (hoverAudioSource != null && !hoverAudioSource.isPlaying) hoverAudioSource.UnPause();
                if (voiceAudioSource != null && !voiceAudioSource.isPlaying) voiceAudioSource.UnPause();
            }
        }

        if (!isMoving || hasFinished || waypoints.Length == 0)
            return;

        Transform target = waypoints[currentWaypoint];
        if (target == null) return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        transform.position = Vector3.MoveTowards(transform.position, target.position, moveSpeed * Time.deltaTime);

        // CHECKPOINT REACHED
        if (Vector3.Distance(transform.position, target.position) < 0.1f)
        {
            // CHECKPOINT DEATH TRIGGER: Count as "dead" at the chosen checkpoint index!
            if (currentWaypoint == deathCheckpointIndex && !hasCountedDeath)
            {
                hasCountedDeath = true;

                // 1. Tell StageManager the enemy is cleared (unlocks the door)
                if (StageManager.Instance != null)
                {
                    StageManager.Instance.UnregisterEnemy(gameObject);
                }

                // 2. Start clean audio fade over the remaining path
                if (audioFadeCoroutine != null) StopCoroutine(audioFadeCoroutine);
                audioFadeCoroutine = StartCoroutine(FadeOutAudioRoutine(audioFadeDuration));

                Debug.Log($"[EnemyMovement] Phantom passed death checkpoint ({deathCheckpointIndex}). Counted as cleared, audio fading.");
            }

            currentWaypoint++;

            // FINAL DESTINATION REACHED (DESPAWN)
            if (currentWaypoint >= waypoints.Length)
            {
                isMoving = false;
                hasFinished = true;

                // Fallback in case deathCheckpointIndex was set higher than waypoint count
                if (!hasCountedDeath && StageManager.Instance != null)
                {
                    StageManager.Instance.UnregisterEnemy(gameObject);
                }

                MuteAudio();

                if (mistParticles != null)
                {
                    mistParticles.transform.SetParent(null);
                    mistParticles.Stop();
                    Destroy(mistParticles.gameObject, 2.5f);
                }

                Destroy(gameObject);
            }
        }
    }

    public void StartMoving()
    {
        if (isMoving || hasFinished) return;
        isMoving = true;

        if (StageManager.Instance != null)
        {
            StageManager.Instance.NotifyEnemySummoned(gameObject);
        }

        if (anim != null) anim.SetBool(walkAnimBool, true);
        if (mistParticles != null) mistParticles.Play();

        if (hoverAudioSource != null && hoverSFX != null)
        {
            hoverAudioSource.volume = 1f;
            hoverAudioSource.clip = hoverSFX;
            hoverAudioSource.Play();
        }

        if (voiceAudioSource != null && voicesSFX != null)
        {
            voiceAudioSource.volume = 1f;
            voiceAudioSource.clip = voicesSFX;
            voiceAudioSource.Play();
        }
    }

    private IEnumerator FadeOutAudioRoutine(float duration)
    {
        float startHover = hoverAudioSource != null ? hoverAudioSource.volume : 0f;
        float startVoice = voiceAudioSource != null ? voiceAudioSource.volume : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            if (hoverAudioSource != null) hoverAudioSource.volume = Mathf.Lerp(startHover, 0f, t);
            if (voiceAudioSource != null) voiceAudioSource.volume = Mathf.Lerp(startVoice, 0f, t);

            yield return null;
        }

        MuteAudio();
    }

    public void MuteAudio()
    {
        if (hoverAudioSource != null)
        {
            hoverAudioSource.Stop();
            hoverAudioSource.mute = true;
        }
        if (voiceAudioSource != null)
        {
            voiceAudioSource.Stop();
            voiceAudioSource.mute = true;
        }
    }

    public void FadeOutAndStopAudio(float duration)
    {
        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(FadeOutPhantomAudioRoutine(duration));
        }
    }

    private IEnumerator FadeOutPhantomAudioRoutine(float duration)
    {
        float startHover = hoverAudioSource != null ? hoverAudioSource.volume : 0f;
        float startVoice = voiceAudioSource != null ? voiceAudioSource.volume : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

            if (hoverAudioSource != null) hoverAudioSource.volume = Mathf.Lerp(startHover, 0f, t);
            if (voiceAudioSource != null) voiceAudioSource.volume = Mathf.Lerp(startVoice, 0f, t);

            yield return null;
        }

        MuteAudio();
    }

    public static void FadeOutAllPhantomsAudio(float duration)
    {
        EnemyMovement[] allPhantoms = FindObjectsByType<EnemyMovement>();
        foreach (var p in allPhantoms)
        {
            if (p != null) p.FadeOutAndStopAudio(duration);
        }
    }

    public static void MuteAllPhantoms()
    {
        EnemyMovement[] allPhantoms = FindObjectsByType<EnemyMovement>();
        foreach (var p in allPhantoms)
        {
            if (p != null) p.MuteAudio();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isMoving && !hasFinished && other.CompareTag("Player"))
        {
            EnemyJumpscare jumpscare = GetComponent<EnemyJumpscare>();
            if (jumpscare != null) jumpscare.StartJumpscare();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isMoving && !hasFinished && collision.gameObject.CompareTag("Player"))
        {
            EnemyJumpscare jumpscare = GetComponent<EnemyJumpscare>();
            if (jumpscare != null) jumpscare.StartJumpscare();
        }
    }

    public string GetDeathExplanation(int deathCount)
    {
        if (deathExplanations == null || deathExplanations.Length == 0)
            return "The phantom erased you from reality...";

        int index = Mathf.Clamp(deathCount, 0, deathExplanations.Length - 1);
        return deathExplanations[index];
    }
}