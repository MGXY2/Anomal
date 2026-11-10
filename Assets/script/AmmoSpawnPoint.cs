using UnityEngine;

public class AmmoSpawnPoint : MonoBehaviour
{
    private GameObject spawnedAmmoInstance;

    public bool HasSpawned => spawnedAmmoInstance != null;

    public void Spawn(GameObject ammoPrefab)
    {
        if (ammoPrefab == null || HasSpawned) return;
        spawnedAmmoInstance = Instantiate(ammoPrefab, transform.position, transform.rotation);
    }

    // Draws an ammo box gizmo in the Scene view for easy placement
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.8f, 0f, 0.7f);
        Gizmos.DrawCube(transform.position, new Vector3(0.35f, 0.25f, 0.35f));
        Gizmos.DrawWireCube(transform.position, new Vector3(0.4f, 0.3f, 0.4f));
    }
}