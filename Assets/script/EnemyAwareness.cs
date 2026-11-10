using UnityEngine;

public class EnemyAwareness : MonoBehaviour
{
    public float awarenessRadius = 8f;
    public bool isAggro;

    private Enemy enemy;

    private void Start()
    {
        enemy = GetComponent<Enemy>();
    }

    private void Update()
    {
        if (isAggro || enemy == null || enemy.currentState != EnemyState.Idle) return;

        Transform player = PlayerMove.PlayerTransform;
        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist < awarenessRadius)
        {
            isAggro = true;
            enemy.TriggerTransformation();
        }
    }
}