using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("UI 設定")]
    public TextMeshProUGUI flashingText;
    public float flashSpeed = 3f;

    [Header("場景設定")]
    // 這裡一定要確認跟你的 Build Settings 裡的名字一樣
    public string gameSceneName = "NHP_Prefabs";

    private bool isGameStarted = false;

    void Update()
    {
        // 1. 文字閃爍特效 (保持不變)
        if (flashingText != null)
        {
            float alpha = (Mathf.Sin(Time.time * flashSpeed) + 1) / 2;
            flashingText.color = new Color(flashingText.color.r, flashingText.color.g, flashingText.color.b, alpha);
        }

        // 2. 按空白鍵 -> 開始「新遊戲」
        if (Input.GetKeyDown(KeyCode.Space) && !isGameStarted)
        {
            StartNewGame();
        }
    }

    // --- 按下 Space 觸發：開始新遊戲 ---
    public void StartNewGame()
    {
        if (isGameStarted) return;
        isGameStarted = true;

        // ★ 加入這行：確保時間流動，否則進遊戲可能會卡住
        Time.timeScale = 1f;

        Debug.Log("開始新遊戲：清除讀檔標記");
        PlayerPrefs.SetInt("IsLoadingGame", 0);
        SceneManager.LoadScene(gameSceneName);
    }

    // --- 按下 Load 按鈕觸發：讀取舊進度 ---
    public void LoadSavedGame()
    {
        if (isGameStarted) return;
        isGameStarted = true;

        Debug.Log("讀取進度：設定讀檔標記");

        // ★ 關鍵修正 2：設定標記為 1 (代表：進去後請自動 LoadGame)
        PlayerPrefs.SetInt("IsLoadingGame", 1);

        // 載入同一個遊戲場景，讓那個場景裡的 SaveManager 去處理剩下的事
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}