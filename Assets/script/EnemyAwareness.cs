using UnityEngine;

public class EnemyAwareness : MonoBehaviour
{
    public float awarenessRadius= 8f;
    public Material aggroMat;
    public bool isAggro;
    private Transform playerTransform;

    private void Start()
    {
        playerTransform = FindObjectOfType<playermove>().transform;
    }

    private void Update()
    {
        var dist = Vector3.Distance(transform.position , playerTransform.position);

        if(dist < awarenessRadius) 
        {
            isAggro = true;
        }
        if (isAggro) 
        {
            GetComponent<MeshRenderer>().material = aggroMat;
        }
    }
}
