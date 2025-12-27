using UnityEngine;
using TMPro; // 這是使用 TextMeshPro 必須加的引用

public class UICoinsAmount : MonoBehaviour
{
    // 單例模式 (Singleton)：讓別的腳本可以直接用 UICoinsAmount.Instance 找到我
    public static UICoinsAmount Instance;

    [Header("UI 設定")]
    public TextMeshProUGUI scoreText; // 拖入你的 CoinText

    private int currentCoins = 0;

    void Awake()
    {
        // 確保全世界只有一個 UICoinsAmount
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        UpdateUI(); // 遊戲開始時先顯示 0
    }

    // 這個函式給金幣腳本呼叫
    public void AddCoin(int amount)
    {
        currentCoins += amount;
        UpdateUI();
    }

    void UpdateUI()
    {
        // 更新螢幕上的文字
        if (scoreText != null)
        {
            scoreText.text = "Coins: " + currentCoins.ToString();
        }
    }
}
