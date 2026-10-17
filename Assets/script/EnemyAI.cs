using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(EnemyAwareness))]
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    private EnemyAwareness enemyAwareness;
    private NavMeshAgent enemyNavMeshAgent;

    private void Start()
    {
        enemyAwareness = GetComponent<EnemyAwareness>();
        enemyNavMeshAgent = GetComponent<NavMeshAgent>();
    }

    private void Update()
    {
        Transform player = playermove.PlayerTransform;
        if (player == null) return;

        if (enemyAwareness.isAggro)
        {
            enemyNavMeshAgent.SetDestination(player.position);
        }
        else
        {
            enemyNavMeshAgent.SetDestination(transform.position);
        }
    }
}