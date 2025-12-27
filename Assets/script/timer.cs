using UnityEngine;
using TMPro;

public class timer : MonoBehaviour
{
    [Header("UI 設定")]
    [Tooltip("請將 Hierarchy 中的 Text (TMP) 物件拖進來")]
    public TextMeshProUGUI timerText;

    [Header("計時設定")]
    public bool startOnPlay = true;

    // ★ 新增：這裡要連結你的主角，這樣才能控制他死掉
    [Header("連結玩家腳本")]
    public PlayerMovement playerControl;

    private float currentSurvivalTime = 0f;
    private bool isRunning = false;

    void Start()
    {
        if (startOnPlay)
        {
            StartTimer();
        }
    }

    void Update()
    {
        if (isRunning)
        {
            currentSurvivalTime += Time.deltaTime;
            UpdateUI();
        }
    }

    void UpdateUI()
    {
        float minutes = Mathf.FloorToInt(currentSurvivalTime / 60);
        float seconds = Mathf.FloorToInt(currentSurvivalTime % 60);
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    public void StartTimer()
    {
        isRunning = true;
    }

    public void PauseTimer()
    {
        isRunning = false;
    }

    // ★ 修改：玩家死亡時的處理
    public float StopTimer()
    {
        // 如果已經停了就不要再執行，避免重複倒下
        if (!isRunning) return currentSurvivalTime;

        isRunning = false;
        Debug.Log($"最終生存時間: {currentSurvivalTime} 秒");

        // --- 新增：讓玩家失去控制並倒下 ---
        if (playerControl != null)
        {
            // 1. 關掉移動腳本 (讓 WASD 失效)
            playerControl.enabled = false;

            // 2. 關掉動畫 (讓他定格，或避免他在地上還在跑)
            if (playerControl.soldierAnimator != null)
            {
                playerControl.soldierAnimator.enabled = false;
            }

            // 3. 物理倒下 (旋轉 90 度)
            playerControl.transform.Rotate(-90, 0, 0);

            // (選用) 稍微降低高度貼地，看情況調整
            // playerControl.transform.Translate(0, -0.5f, 0, Space.World);
        }

        return currentSurvivalTime;
    }
}