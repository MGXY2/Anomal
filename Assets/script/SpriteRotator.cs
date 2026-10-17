using UnityEngine;

public class SpriteRotator : MonoBehaviour
{
    private Transform target;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (playermove.PlayerTransform != null)
        {
            target = playermove.PlayerTransform;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (target == null)
        {
            if (playermove.PlayerTransform != null)
            {
                target = playermove.PlayerTransform;
            }
            return;
        }

        transform.LookAt(target);
    }
}
