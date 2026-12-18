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
    public float healthPerMinute = 18f;

    // 內部變數
    private float maxHealth;
    public float currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    void OnEnable()
    {
        IsDead = false;
        // 怪物生成時計算血量並更新 UI
        CalculateHealth();
        UpdateHealthUI();
    }

    private static timer survivalTimer;

    void CalculateHealth()
    {
        if (survivalTimer == null) survivalTimer = FindObjectOfType<timer>();
        float survivalTime = survivalTimer != null ? survivalTimer.currentSurvivalTime : Time.timeSinceLevelLoad;
        float timeInMinutes = survivalTime / 60f;
        maxHealth = baseHealth + (timeInMinutes * healthPerMinute);
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);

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

    public void RestoreHealth(float maximum, float health)
    {
        maxHealth = maximum;
        currentHealth = Mathf.Clamp(health, 0f, maximum);
        UpdateHealthUI();
    }

    void Die()
    {
        IsDead = true;
        GameManager.RecordKill();
        if (coinPrefab != null)
            CoinPickUp.Drop(coinPrefab, transform.position + dropOffset);

        Destroy(gameObject);
    }
}
