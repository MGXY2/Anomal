using System;
using Unity.VisualScripting;
using UnityEngine;

public class Gun : MonoBehaviour
{
    public float range = 20f;
    public float verticalRange = 20f;
    private BoxCollider gunTrigger;
    public float bigDamage = 2f;
    public float smallDamage = 1f;

    public float gunShotRadius=20f;

    public float nextTimeToFire;
    public float fireRate= 1f;

    public int maxAmmo;
    private int ammo;

    public EnemyManager enemyManager;
    public LayerMask raycastLayerMask;
    public LayerMask enemyLayerMask;

    void Start()
    {
        gunTrigger = GetComponent<BoxCollider>();
        gunTrigger.size = new Vector3(1, verticalRange, range);
        gunTrigger.center = new Vector3(0, 0, range * 0.5f);
        ammo = maxAmmo;

        CanvasManager.Instance.updateAmmo(ammo);
    }

    void Update()
    {
        if(Input.GetMouseButtonDown(0) && Time.time > nextTimeToFire && ammo >0) 
        {
            Fire();
        }
    }

    void Fire()
    {

        Collider[] enemyColliders;
        enemyColliders = Physics.OverlapSphere(transform.position, gunShotRadius, enemyLayerMask);

        foreach(var enemyCollider in enemyColliders)
        {
            enemyCollider.GetComponent<EnemyAwareness>().isAggro = true; 
        }

    GetComponent<AudioSource>().Stop();
        GetComponent<AudioSource>().Play();

        foreach(var enemy in enemyManager.enemiesInTrigger)
        {
            var direction = enemy.transform.position - transform.position;
            RaycastHit hit;
            if(Physics.Raycast(transform.position,direction, out hit, range *1.5f,raycastLayerMask))
            {
                if (hit.transform == enemy.transform)
                {
                    EnemyAwareness awareness =
                        enemy.GetComponent<EnemyAwareness>();

                    if (awareness != null)
                    {
                        awareness.isAggro = true;
                    }

                    float dist = Vector3.Distance(
                        enemy.transform.position,
                        transform.position
                    );

                    if (dist > range * 0.5f)
                    {
                        enemy.TakeDamage(smallDamage);
                    }
                    else
                    {
                        enemy.TakeDamage(bigDamage);
                    }
                }
            }
        }

        nextTimeToFire = Time.time + fireRate;

        ammo--;

        CanvasManager.Instance.updateAmmo(ammo);
    }

    public void GiveAmmo(int amount, GameObject pickup)
    {
        if (ammo < maxAmmo)
        {
            ammo += amount;
            Destroy(pickup);
        }

        if (ammo > maxAmmo)
        {
            ammo = maxAmmo;
        }
        CanvasManager.Instance.updateAmmo(ammo);
    }

    private void OnTriggerEnter(Collider other)
    {
        Enemy enemy = other.transform.GetComponent<Enemy>();
        if (enemy)
        {
            enemyManager.AddEnemy(enemy);
        }
    }

    private void OnTriggerExit(Collider other)
    {
    Enemy enemy = other.transform.GetComponent<Enemy>();
     if (enemy)
     {
            enemyManager.RemoveEnemy(enemy);
     }
        
    }
}
