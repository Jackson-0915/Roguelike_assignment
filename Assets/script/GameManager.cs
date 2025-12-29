using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro; // 引用 TextMeshPro 來控制文字

public class GameManager : MonoBehaviour
{
    // ==========================================
    // 1. UI 設定區域
    // ==========================================
    [Header("UI 設定 (暫停)")]
    public GameObject pauseMenuUI; // 暫停選單 Panel

    [Header("UI 設定 (結束畫面)")]
    public GameObject gameOverUI;        // Game Over Panel
    public TextMeshProUGUI timeText;     // 顯示 "Survived: 00:00"
    public TextMeshProUGUI bestTimeText; // 顯示 "Best: 00:00"
    public GameObject newRecordText;     // 顯示 "NEW RECORD!" (金字)

    // ==========================================
    // 2. 外部腳本引用 (重要！)
    // ==========================================
    [Header("外部腳本引用")]
    // ★ 請把你的計時器物件拖進來 (假設你的計時器腳本叫 TimerController)
    // 如果你的腳本叫別的名字 (例如 MyTimer)，請把下面的 'TimerController' 改成你的腳本名字
    public timer timerScript;

    // 玩家控制腳本 (為了讓他在暫停/死亡時不能動)
    public MonoBehaviour playerControllerScript;

    // ==========================================
    // 3. 場景與狀態設定
    // ==========================================
    [Header("場景設定")]
    public string menuSceneName = "MainMenu"; // 你的封面場景名字

    // 狀態變數
    public static bool isPaused = false;
    public static bool isGameOver = false;

    void Start()
    {
        // 遊戲開始時，重置所有狀態
        isGameOver = false;
        isPaused = false;
        Time.timeScale = 1f;

        // 確保選單一開始是關閉的
        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
        if (newRecordText != null) newRecordText.SetActive(false);
    }

    void Update()
    {
        // 只有在 "沒死掉" 的情況下，才允許按 ESC 暫停
        if (Input.GetKeyDown(KeyCode.Escape) && !isGameOver)
        {
            if (isPaused) ResumeGame();
            else PauseGame();
        }
    }

    // ==========================================
    // 4. Game Over 核心邏輯 (給 PlayerHealth 呼叫)
    // ==========================================
    public void TriggerGameOver()
    {
        if (isGameOver) return; // 避免重複觸發
        isGameOver = true;

        // 1. 顯示 Game Over UI
        if (gameOverUI != null) gameOverUI.SetActive(true);

        // 2. 停止時間並解鎖滑鼠
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // 3. 關閉玩家控制
        if (playerControllerScript != null) playerControllerScript.enabled = false;

        // 4. 計算並顯示分數 (從 Timer 腳本拿時間)
        if (timerScript != null)
        {
            float finalTime = timerScript.currentSurvivalTime; // ★ 這裡讀取你的計時器變數
            UpdateScoreDisplay(finalTime);
        }
    }

    // 處理分數顯示與存檔
    void UpdateScoreDisplay(float timeInSeconds)
    {
        string timeStr = FormatTime(timeInSeconds);

        // 顯示本次時間
        if (timeText != null) timeText.text = "Survived : " + timeStr;

        // 讀取最高紀錄
        float bestTime = PlayerPrefs.GetFloat("BestSurvivalTime", 0);

        // 判斷是否破紀錄
        if (timeInSeconds > bestTime)
        {
            // 是！儲存新紀錄
            PlayerPrefs.SetFloat("BestSurvivalTime", timeInSeconds);
            if (bestTimeText != null) bestTimeText.text = "Best : " + timeStr;
            if (newRecordText != null) newRecordText.SetActive(true);
        }
        else
        {
            // 否，顯示舊紀錄
            if (bestTimeText != null) bestTimeText.text = "Best : " + FormatTime(bestTime);
            if (newRecordText != null) newRecordText.SetActive(false);
        }

        PlayerPrefs.Save();
    }

    // 小工具：把秒數轉成 00:00 格式
    string FormatTime(float timeInSeconds)
    {
        int minutes = Mathf.FloorToInt(timeInSeconds / 60);
        int seconds = Mathf.FloorToInt(timeInSeconds % 60);
        return string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    // ==========================================
    // 5. 按鈕功能 (Retry / Menu / Resume / Quit)
    // ==========================================

    // 重試 (Retry)
    public void RetryGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // 回到主選單 (Exit / Back to Menu)
    public void BackToMainMenu()
    {
        Time.timeScale = 1f;
        isPaused = false;
        SceneManager.LoadScene(menuSceneName);
    }

    // 暫停遊戲
    public void PauseGame()
    {
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        isPaused = true;

        if (playerControllerScript != null) playerControllerScript.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // 繼續遊戲
    public void ResumeGame()
    {
        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
        isPaused = false;

        if (playerControllerScript != null) playerControllerScript.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // 關閉遊戲 (給暫停選單用的)
    public void QuitGame()
    {
        Debug.Log("正在關閉遊戲...");
        Application.Quit();
    }
}