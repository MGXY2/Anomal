using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private float enemyHealth = 2f;
    public GameObject gunHitEffect;

    public void TakeDamage(float damage)
    {
        if (gunHitEffect != null)
        {
            Instantiate(gunHitEffect, transform.position, Quaternion.identity);
        }

        enemyHealth -= damage;

        if (enemyHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (EnemyManager.Instance != null)
        {
            EnemyManager.Instance.RemoveEnemy(this);
        }
        Destroy(gameObject);
    }
}