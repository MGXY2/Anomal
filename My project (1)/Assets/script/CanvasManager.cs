using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class CanvasManager : MonoBehaviour
{
    public TextMeshProUGUI health;
    public TextMeshProUGUI armor;
    public TextMeshProUGUI ammo;

    public Image healthIndicator;

    public Sprite health1;
    public Sprite health2;
    public Sprite health3;
    public Sprite health4;

    public GameObject redKey;
    public GameObject blueKey;
    public GameObject greenKey;

    private static CanvasManager _instance;
    public static CanvasManager Instance
    {
        get { return _instance; }
    }
    private void Awake()
    {
        if(_instance != null && _instance != this) 
        {
            Destroy(this.gameObject);

        }
        else
        {
            _instance = this;
        }
    }


public void updateHealth(int healthValue)
    {
        health.text = healthValue.ToString() + "%";
    }
    public void updateArmor(int ArmorValue)
    {
        armor.text = ArmorValue.ToString() + "%";
    }
    public void updateAmmo(int AmmoValue)
    {
        ammo.text = AmmoValue.ToString();
    }
    public void UpdateKeys(string keyColor)
    {
        if(keyColor == "red")
        {
            redKey.SetActive(true);
        }
        if (keyColor == "blue")
        {
            blueKey.SetActive(true);
        }
        if (keyColor == "green")
        {
            greenKey.SetActive(true);
        }
    }
    public void ClearKeys()
    {
        redKey.SetActive(false);
        blueKey.SetActive(false);
        greenKey.SetActive(false);
    }
}
