using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    private Enemy enemy;
    private NavMeshAgent agent;

    private void Start()
    {
        enemy = GetComponent<Enemy>();
        agent = GetComponent<NavMeshAgent>();

        // Safeguard: If enemy spawned slightly in the air, auto-snap to the floor NavMesh
        if (agent != null && !agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
            else
            {
                Debug.LogWarning($"[EnemyAI] {gameObject.name} could not find a baked NavMesh within 3 meters of its spawn position!");
            }
        }
    }

    private void Update()
    {
        // 1. CRITICAL CHECK: Never call SetDestination if agent is disabled, jumpscaring, or off the NavMesh
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
            return;

        // 2. Only pathfind if in the Walking/Chasing state
        if (enemy == null || enemy.currentState != EnemyState.Walking)
        {
            if (agent.hasPath)
            {
                agent.ResetPath();
            }
            return;
        }

        // 3. Chase player
        Transform player = PlayerMove.PlayerTransform;
        if (player != null)
        {
            agent.SetDestination(player.position);
        }
    }
}