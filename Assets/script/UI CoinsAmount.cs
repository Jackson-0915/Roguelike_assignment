using UnityEngine;
using TMPro; // ß@ÊÇÊ¹ÓÃ TextMeshPro ±Øíš¼ÓµÄÒýÓÃ

public class UICoinsAmount : MonoBehaviour
{
    // †ÎÀýÄ£Ê½ (Singleton)£º×Œ„eµÄÄ_±¾¿ÉÒÔÖ±½ÓÓÃ UICoinsAmount.Instance ÕÒµ½ÎÒ
    public static UICoinsAmount Instance;

    [Header("UI ÔO¶¨")]
    public TextMeshProUGUI scoreText; // ÍÏÈëÄãµÄ CoinText

    private int currentCoins = 0;

    void Awake()
    {
        // ´_±£È«ÊÀ½çÖ»ÓÐÒ»‚€ UICoinsAmount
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
        UpdateUI(); // ß[‘òé_Ê¼•rÏÈï@Ê¾ 0
    }

    // ß@‚€º¯Ê½½o½ðŽÅÄ_±¾ºô½Ð
    public void AddCoin(int amount)
    {
        currentCoins += amount;
        UpdateUI();
    }

    void UpdateUI()
    {
        // ¸üÐÂÎžÄ»ÉÏµÄÎÄ×Ö
        if (scoreText != null)
        {
            scoreText.text = "Coins: " + currentCoins.ToString();
        }
    }

    // 在 UICoinsAmount 类中添加此方法
    public bool SpendCoins(int amount)
    {
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            UpdateUI();
            return true; // 购买成功
        }
        return false; // 钱不够
    }
}
