using UnityEngine;
using UnityEngine.UI; // 必须保留，因为我们要用到 Image 组件

public class PlayerHealth : MonoBehaviour
{
    [Header("血量设置")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("UI 设置")]
    // 这里从 Slider 改成了 Image
    public Image healthImage;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    void Start()
    {
        UpdateUI();
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        UpdateUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // 更新血条 UI 的关键逻辑
    void UpdateUI()
    {
        if (healthImage != null)
        {
            // 对于 Image，我们修改它的 fillAmount (取值范围是 0 到 1)
            healthImage.fillAmount = currentHealth / maxHealth;
        }
    }

    void Die()
    {
        Debug.Log("玩家已死亡！");
    }
}