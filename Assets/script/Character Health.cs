using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Header("血量设置")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("UI 设置")]
    public Slider healthSlider; // 在 Inspector 中拖入你的 UI Slider

    void Awake()
    {
        currentHealth = maxHealth;
    }

    void Start()
    {
        UpdateUI();
    }

    // 受到伤害的函数
    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth); // 确保血量在 0 到最大值之间
        UpdateUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // 更新血条 UI
    void UpdateUI()
    {
        if (healthSlider != null)
        {
            healthSlider.value = currentHealth / maxHealth;
        }
    }

    void Die()
    {
        Debug.Log("玩家已死亡！");
        // 这里可以加入死亡动画或重新加载场景的代码
    }
}