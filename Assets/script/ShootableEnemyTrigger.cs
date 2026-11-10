using UnityEngine;

public class ShootableEnemyTrigger : Enemy
{
    [Header("Phantom to Activate")]
    [Tooltip("The phantom with EnemyMovement that will start walking when this is shot.")]
    public EnemyMovement enemyToTrigger;

    [Header("Item Behavior")]
    [Tooltip("If true, destroys this object when shot (e.g. crystal shatters, lock breaks).")]
    public bool destroyOnShot = true;
    public GameObject breakEffect;

    [Header("Shot Reaction Effects")]
    [Tooltip("Audio played when this trigger is shot (e.g. bell chime, shattering glass, or ominous chime).")]
    public AudioClip triggerShotSFX;
    [Range(0f, 1f)] public float soundVolume = 1f;

    [Tooltip("If checked, the player's flashlight will flicker when this is shot.")]
    public bool flickerFlashlightOnShot = true;
    public float flashlightFlickerDuration = 0.8f;
    public float flashlightMinIntensity = 0.1f;
    public float flashlightFlickerSpeed = 40f;

    private bool hasTriggered = false;

    public override void TakeDamage(float damage)
    {
        if (hasTriggered) return;
        hasTriggered = true;

        // 1. Play gun hit effect & break effect
        if (gunHitEffect != null)
        {
            Instantiate(gunHitEffect, transform.position, Quaternion.identity);
        }

        if (breakEffect != null)
        {
            Instantiate(breakEffect, transform.position, Quaternion.identity);
        }

        // 2. Play trigger shot sound (survives object destruction)
        if (triggerShotSFX != null)
        {
            AudioSource.PlayClipAtPoint(triggerShotSFX, transform.position, soundVolume);
        }

        // 3. Flicker player's flashlight
        if (flickerFlashlightOnShot && PlayerMove.Instance != null)
        {
            PlayerMove.Instance.TriggerFlashlightFlicker(flashlightFlickerDuration, flashlightMinIntensity, flashlightFlickerSpeed);
        }

        // 4. Awaken the phantom
        if (enemyToTrigger != null)
        {
            enemyToTrigger.StartMoving();
        }

        // 5. Clean up item if set to destroy
        if (destroyOnShot)
        {
            Die();
        }
    }

    protected override void Die()
    {
        if (EnemyManager.Instance != null)
        {
            EnemyManager.Instance.RemoveEnemy(this);
        }

        Destroy(gameObject);
    }
}