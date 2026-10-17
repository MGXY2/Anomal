using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
[RequireComponent(typeof(AudioSource))]
public class Gun : MonoBehaviour
{
    public float range = 20f;
    public float verticalRange = 20f;
    private BoxCollider gunTrigger;
    public float bigDamage = 2f;
    public float smallDamage = 1f;

    public float gunShotRadius = 20f;

    public float nextTimeToFire;
    public float fireRate = 1f;

    public int maxAmmo = 50;
    private int ammo;

    public EnemyManager enemyManager;
    public LayerMask raycastLayerMask;
    public LayerMask enemyLayerMask;

    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        gunTrigger = GetComponent<BoxCollider>();
        gunTrigger.isTrigger = true;
        gunTrigger.size = new Vector3(1, verticalRange, range);
        gunTrigger.center = new Vector3(0, 0, range * 0.5f);
        ammo = maxAmmo;

        if (CanvasManager.Instance != null)
        {
            CanvasManager.Instance.updateAmmo(ammo);
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0) && Time.time > nextTimeToFire && ammo > 0)
        {
            Fire();
        }
    }

    void Fire()
    {
        // 1. Alert nearby enemies
        Collider[] enemyColliders = Physics.OverlapSphere(transform.position, gunShotRadius, enemyLayerMask);
        foreach (var enemyCollider in enemyColliders)
        {
            EnemyAwareness awareness = enemyCollider.GetComponentInParent<EnemyAwareness>();
            if (awareness != null)
            {
                awareness.isAggro = true;
            }
        }

        // 2. Play gun sound safely
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.Play();
        }

        // 3. Process targets in trigger cone
        EnemyManager manager = EnemyManager.Instance;
        if (manager != null)
        {
            enemyManager.CleanDeadEnemies();

            // Iterate backwards to avoid mutation issues
            for (int i = enemyManager.enemiesInTrigger.Count - 1; i >= 0; i--)
            {
                Enemy enemy = enemyManager.enemiesInTrigger[i];
                if (enemy == null) continue;

                Vector3 direction = enemy.transform.position - transform.position;
                if (Physics.Raycast(transform.position, direction.normalized, out RaycastHit hit, range * 1.5f, raycastLayerMask))
                {
                    if (hit.transform == enemy.transform || hit.transform.IsChildOf(enemy.transform))
                    {
                        EnemyAwareness awareness = enemy.GetComponent<EnemyAwareness>();
                        if (awareness != null)
                        {
                            awareness.isAggro = true;
                        }

                        float dist = Vector3.Distance(enemy.transform.position, transform.position);
                        float damageToDeal = (dist > range * 0.5f) ? smallDamage : bigDamage;
                        enemy.TakeDamage(damageToDeal);
                    }
                }
            }
        }

        nextTimeToFire = Time.time + fireRate;
        ammo--;

        if (CanvasManager.Instance != null)
        {
            CanvasManager.Instance.updateAmmo(ammo);
        }
    }

    public void GiveAmmo(int amount, GameObject pickup)
    {
        if (ammo < maxAmmo)
        {
            ammo += amount;
            if (ammo > maxAmmo) ammo = maxAmmo;

            if (pickup != null) Destroy(pickup);

            if (CanvasManager.Instance != null)
            {
                CanvasManager.Instance.updateAmmo(ammo);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null && enemyManager != null)
        {
            enemyManager.AddEnemy(enemy);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null && enemyManager != null)
        {
            enemyManager.RemoveEnemy(enemy);
        }
    }
}