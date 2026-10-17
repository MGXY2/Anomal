using UnityEngine;

public class EnemyAwareness : MonoBehaviour
{
    public float awarenessRadius = 8f;
    public Material aggroMat;
    public bool isAggro;

    private MeshRenderer meshRenderer;

    private void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
    }

    private void Update()
    {
        Transform player = playermove.PlayerTransform;
        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.position);

        if (dist < awarenessRadius)
        {
            isAggro = true;
        }

        if (isAggro && aggroMat != null && meshRenderer != null)
        {
            meshRenderer.material = aggroMat;
        }
    }
}