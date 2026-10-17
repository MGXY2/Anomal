using UnityEngine;

public class Door : MonoBehaviour
{
    public Animator doorAnim;

    public bool requiresKey;
    public bool reqRed;
    public bool reqBlue;
    public bool reqGreen;

    public GameObject areaToSpawn;

    private bool isOpen = false;

    void OnTriggerEnter(Collider other)
    {
        if (isOpen || !other.CompareTag("Player")) return;

        PlayerInventory inv = other.GetComponent<PlayerInventory>();
        if (inv == null && requiresKey) return;

        bool canOpen = !requiresKey;

        if (requiresKey)
        {
            if (reqRed && inv.hasRed) canOpen = true;
            else if (reqBlue && inv.hasBlue) canOpen = true;
            else if (reqGreen && inv.hasGreen) canOpen = true;
        }

        if (canOpen)
        {
            isOpen = true;
            if (doorAnim != null) doorAnim.SetTrigger("OpenDoor");
            if (areaToSpawn != null) areaToSpawn.SetActive(true);
        }
    }
}