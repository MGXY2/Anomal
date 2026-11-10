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
        // Only objects tagged "Enemy" trigger jumpscares/death
        // Plants tagged "Objects" are safely ignored
        if (obj.CompareTag("Enemy") || (obj.transform.root != null && obj.transform.root.CompareTag("Enemy")))
        {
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
    }

    public void GiveHealth(int amount, GameObject pickup) { if (pickup != null) Destroy(pickup); }
    public void GiveArmor(int amount, GameObject pickup) { if (pickup != null) Destroy(pickup); }
}