using UnityEngine;
using UnityEngine.UI; // ★ 1. 記得加這行

public class MonsterHealth : MonoBehaviour
{
    [Header("UI 設定")]
    public Image healthBarFill; // ★ 請把怪物頭頂 Canvas 裡的紅色 Fill Image 拖進來

    [Header("掉落物設定")]
    public GameObject coinPrefab;
    public Vector3 dropOffset = new Vector3(0, 0.5f, 0);

    [Header("血量成長設定")]
    public float baseHealth = 50f;
    public float healthPerMinute = 30f;

    // 內部變數
    private float maxHealth;
    public float currentHealth;

    void OnEnable()
    {
        // 怪物生成時計算血量並更新 UI
        CalculateHealth();
        UpdateHealthUI();
    }

    void CalculateHealth()
    {
        float timeInMinutes = Time.timeSinceLevelLoad / 60f;
        maxHealth = baseHealth + (timeInMinutes * healthPerMinute);
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;

        // ★ 受傷時更新 UI
        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // ★ 更新血條顯示
    void UpdateHealthUI()
    {
        if (healthBarFill != null)
        {
            healthBarFill.fillAmount = currentHealth / maxHealth;
        }
    }

    void Die()
    {
        if (coinPrefab != null)
            Instantiate(coinPrefab, transform.position + dropOffset, Quaternion.identity);

        Destroy(gameObject);
    }
}