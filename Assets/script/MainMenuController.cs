using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro; // 引用 TextMeshPro

public class MainMenuController : MonoBehaviour
{
    [Header("UI 設定")]
    public TextMeshProUGUI flashingText; // 拖入 "Press Space..." 文字
    public float flashSpeed = 3f;        // 閃爍速度

    [Header("場景設定")]
    public string gameSceneName = "NHP_Prefabs"; // ★記得改成你遊戲關卡的場景名字！

    private bool isGameStarted = false;

    void Update()
    {
        // 1. 處理文字閃爍 (利用 Sin 波讓 Alpha 值在 0~1 之間擺盪)
        if (flashingText != null)
        {
            // Mathf.PingPong 也可以，但 Sin 比較平滑
            float alpha = (Mathf.Sin(Time.time * flashSpeed) + 1) / 2;
            flashingText.color = new Color(flashingText.color.r, flashingText.color.g, flashingText.color.b, alpha);
        }

        // 2. 按空白鍵 -> 開始新遊戲
        if (Input.GetKeyDown(KeyCode.Space) && !isGameStarted)
        {
            StartNewGame();
        }
    }

    // 開始新遊戲 (空白鍵觸發)
    public void StartNewGame()
    {
        isGameStarted = true;
        // 這裡可以加按鍵音效
        SceneManager.LoadScene(gameSceneName);
    }

    // 讀取存檔 (按鈕觸發)
    public void LoadSavedGame()
    {
        // 檢查有沒有存過 "SavedLevel" 這個紀錄
        if (PlayerPrefs.HasKey("SavedLevel"))
        {
            string savedScene = PlayerPrefs.GetString("SavedLevel");
            SceneManager.LoadScene(savedScene);
        }
        else
        {
            Debug.Log("找不到存檔，直接開始新遊戲！");
            StartNewGame();
        }
    }
}