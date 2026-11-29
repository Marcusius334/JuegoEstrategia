using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    public Image HealthFill;

    public void UpdateHealth(int currentHP, int maxHP) 
    {
        if(maxHP <= 0) return;
        HealthFill.fillAmount = (float)currentHP / maxHP;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
