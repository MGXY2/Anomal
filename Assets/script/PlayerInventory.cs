using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    public bool hasRed;
    public bool hasBlue;
    public bool hasGreen;

    private void Start()
    {
        CanvasManager.Instance.ClearKeys();
    }
}
