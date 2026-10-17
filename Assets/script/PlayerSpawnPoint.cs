using UnityEngine;

public class PlayerSpawnPoint : MonoBehaviour
{
    private void Start()
    {
        // When a new scene loads, find the persistent player and teleport them here
        if (playermove.Instance != null)
        {
            playermove.Instance.TeleportTo(transform);
        }
    }

    // Draws a green arrow and sphere in the Scene View so you can see where the player will spawn and look
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        Gizmos.DrawRay(transform.position, transform.forward * 1.5f);
    }
}