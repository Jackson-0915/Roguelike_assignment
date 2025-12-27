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
        if (animator != null)
        {
            Debug.Log("2. 發送 Dead 訊號...");
            animator.SetTrigger("Dead"); // 這裡只要寫一次就好，確認名字是 "Dead"
        }
        else
        {
            Debug.LogError("3. 抓不到 Animator！欄位是空的！");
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

        // --- D. 延遲顯示 UI ---
        // ⚠️ 重要：因為你把下面的函式註解了，這行也要註解，不然 2 秒後會報錯
        // Invoke("ShowGameOverUI", 2f);
    }

    // 專門用來顯示 UI 的小函式
    //void ShowGameOverUI()
    //{
    //    if (gameOverPanel != null)
    //    {
    //        gameOverPanel.SetActive(true);

    //        // 如果你的遊戲隱藏了滑鼠，這時候要把它叫出來讓玩家點按鈕
    //        Cursor.visible = true;
    //        Cursor.lockState = CursorLockMode.None;
    //    }
    //}
}