using UnityEngine;
using UnityEngine.UI;
using TMPro; // ★ 1. 為了顯示數字，一定要有這行引用

public class PlayerHealth : MonoBehaviour
{
    [Header("數值設置")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("UI 設置")]
    public Image healthImage;          // 紅色的血條圖 (Filled 模式)
    public TextMeshProUGUI healthText; // ★ 2. 新增：顯示數字的文字框 (80/100)

    [Header("組件設置")]
    public Animator animator;                 // 用來播死亡動畫
    public MonoBehaviour playerControlScript; // 玩家控制腳本
    public timer GameClocktimer;              // 計時器腳本

    private bool isDead = false;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    void Start()
    {
        UpdateUI(); // 初始化 UI

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        UpdateUI(); // ★ 受傷時更新

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void UpgradeMaxHealth(float bonus)
    {
        maxHealth += bonus;
        currentHealth += bonus;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        UpdateUI(); // ★ 升級時更新
    }

    // --- 核心 UI 更新邏輯 ---
    void UpdateUI()
    {
        // 1. 更新血條長度 (圖形)
        if (healthImage != null)
        {
            healthImage.fillAmount = currentHealth / maxHealth;
        }

        // 2. 更新血量數字 (文字) ★ 這裡才是你要的新功能
        if (healthText != null)
        {
            // 強制轉成整數 (int)，避免出現小數點 (例如 80.5)
            healthText.text = $"{(int)currentHealth} / {(int)maxHealth}";
        }
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("玩家死亡！");

        if (animator != null) animator.SetTrigger("Dead");

        if (playerControlScript != null) playerControlScript.enabled = false;

        if (GameClocktimer != null)
        {
            float finalScore = GameClocktimer.StopTimer();
            if (finalScore > PlayerPrefs.GetFloat("BestTime", 0))
                PlayerPrefs.SetFloat("BestTime", finalScore);
        }

        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null) gm.TriggerGameOver();
    }
}