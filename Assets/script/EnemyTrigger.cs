
using UnityEngine;

public class EnemyTrigger : MonoBehaviour
{
    public EnemyMovement enemy;

    private bool hasTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered)
            return;

        if (other.CompareTag("Player"))
        {
            hasTriggered = true;

            if (enemy != null)
            {
                enemy.StartMoving();
            }
        }
    }
}
