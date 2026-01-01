using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UICoinsAmount : MonoBehaviour
{
    public static UICoinsAmount Instance;

    [Header("UI 設定")]
    public TextMeshProUGUI[] coinTexts;
    private int currentCoins = 0;

    void Awake()
    {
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
        UpdateUI();
    }

    // --- ★ 新增：讓 SaveManager 讀取目前的金額 ---
    //public int GetCurrentCoins()
    //{
    //    return currentCoins;
    //}

    // --- ★ 新增：讀檔時，強制設定金幣總數 ---
    //public void SetCoins(int amount)
    //{
      //  currentCoins = amount;
        //UpdateUI();
    //}

    public void AddCoin(int amount)
    {
        currentCoins += amount;
        UpdateUI();
    }

    public bool SpendCoins(int amount)
    {
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            UpdateUI();
            return true;
        }
        return false;
    }

    void UpdateUI()
    {
        foreach (TextMeshProUGUI txt in coinTexts)
        {
            if (txt != null)
            {
                txt.text = "Coins: " + currentCoins.ToString();
            }
        }
    }
}