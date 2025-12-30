using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Header("血量設置")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("UI 設置")]
    public Image healthImage;

    [Header("死亡與結算設置 (新增)")]
    public Animator animator;        // 1. 用來播死亡動畫
    public MonoBehaviour playerControlScript; // 2. 用來關閉玩家移動 (把 PlayerController 拖進來)
    //public GameObject gameOverPanel; // 3. 遊戲結束的 UI 介面
    public timer GameClocktimer;     // 你原本的計時器

    private bool isDead = false;     // 4. 防止重複死亡的開關

    void Awake()
    {
        currentHealth = maxHealth;
    }

    void Start()
    {
        UpdateUI();

        //// 遊戲開始時，確保 Game Over 介面是關閉的
        //if (gameOverPanel != null)
        //    gameOverPanel.SetActive(false);

        // 如果沒手動拖 Animator，嘗試自動抓取
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    public void TakeDamage(float amount)
    {
        // 如果已經死了，就不再扣血 (鞭屍保護)
        if (isDead) return;

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        UpdateUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void UpdateUI()
    {
        if (healthImage != null)
        {
            healthImage.fillAmount = currentHealth / maxHealth;
        }
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("1. 進入死亡程序...");

        // --- A. 播放死亡動畫 ---
        //if (animator != null)
        {
            Debug.Log("2. 發送 Dead 訊號...");
            //animator.SetTrigger("Dead"); // 這裡只要寫一次就好，確認名字是 "Dead"
        }
        //else
        {
            //Debug.LogError("3. 抓不到 Animator！欄位是空的！");
        }

        // --- B. 癱瘓玩家操作 ---
        if (playerControlScript != null)
        {
            playerControlScript.enabled = false;
        }

        // --- C. 停止計時 ---
        if (GameClocktimer != null)
        {
            float finalScore = GameClocktimer.StopTimer();
            if (finalScore > PlayerPrefs.GetFloat("BestTime", 0))
                PlayerPrefs.SetFloat("BestTime", finalScore);
        }
        // ★ 新增這行：通知 GameManager 遊戲結束
        // FindObjectOfType 會自動去場景找有掛 GameManager 的物件
        FindObjectOfType<GameManager>().TriggerGameOver();

        // 注意：不要在這裡 Destroy(gameObject)，不然 GameManager 會找不到玩家腳本而報錯
        // 建議只是關閉模型或腳本就好
    }
    public void UpgradeMaxHealth(float bonus)
    {
        maxHealth += bonus;      // 增加上限
        currentHealth += bonus;  // 增加当前血量（防止升级后血条变空）
        UpdateUI();             // 刷新 UI
    }
}