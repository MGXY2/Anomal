using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        CheckEnemyContact(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        CheckEnemyContact(collision.gameObject);
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        CheckEnemyContact(hit.gameObject);
    }

    private void CheckEnemyContact(GameObject obj)
    {
        // 1. NEVER kill on inanimate objects or shootable triggers (like the Doll)
        if (obj.CompareTag("Objects") || obj.GetComponentInParent<ShootableEnemyTrigger>() != null)
        {
            return;
        }

        // 2. Check if the touched collider itself (or its immediate enemy component) is tagged "Enemy"
        bool isEnemy = obj.CompareTag("Enemy");

        if (!isEnemy)
        {
            // Support child hitboxes on an Enemy or Phantom without leaking to unrelated prefab roots
            Enemy enemyParent = obj.GetComponentInParent<Enemy>();
            EnemyMovement phantomParent = obj.GetComponentInParent<EnemyMovement>();

            if ((enemyParent != null && enemyParent.CompareTag("Enemy")) ||
                (phantomParent != null && phantomParent.CompareTag("Enemy")))
            {
                isEnemy = true;
            }
        }

        if (!isEnemy) return;

        // 3. Execute jumpscare or instant Game Over
        EnemyJumpscare jumpscare = obj.GetComponentInParent<EnemyJumpscare>();
        if (jumpscare != null)
        {
            jumpscare.StartJumpscare();
        }
        else
        {
            IMonster killer = obj.GetComponentInParent<IMonster>();
            if (GameOverManager.Instance != null && !GameOverManager.Instance.IsGameOver)
            {
                GameOverManager.Instance.TriggerGameOver(killer);
            }
        }
    }

    public void GiveHealth(int amount, GameObject pickup) { if (pickup != null) Destroy(pickup); }
    public void GiveArmor(int amount, GameObject pickup) { if (pickup != null) Destroy(pickup); }
}