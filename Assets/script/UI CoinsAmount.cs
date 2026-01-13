using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UICoinsAmount : MonoBehaviour
{
    // Singleton instance for global access from other scripts (e.g., CoinPickUp.cs)
    public static UICoinsAmount Instance;

    [Header("UI Settings")]
    public TextMeshProUGUI[] coinTexts; // Array to update multiple UI text elements simultaneously
    private int currentCoins = 0;

    void Awake()
    {
        // Singleton pattern implementation to ensure only one instance exists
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
        UpdateUI(); // Initialize UI with current coin count
    }

    // --- Added: Allow SaveManager to read the current amount ---
    public int GetCurrentCoins()
    {
        return currentCoins;
    }

    // --- Added: Force set the coin total when loading a saved game ---
    public void SetCoins(int amount)
    {
        currentCoins = amount;
        UpdateUI();
    }

    public void AddCoin(int amount)
    {
        currentCoins += amount;
        UpdateUI(); // Refresh UI after gaining coins
    }

    public bool SpendCoins(int amount)
    {
        // Check if player has enough balance before spending
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            UpdateUI();
            return true;
        }
        return false; // Return false if balance is insufficient
    }

    // --- Core UI Update Logic ---
    void UpdateUI()
    {
        // Iterate through all assigned text components to ensure visual consistency
        foreach (TextMeshProUGUI txt in coinTexts)
        {
            if (txt != null)
            {
                txt.text = "Coins: " + currentCoins.ToString();
            }
        }
    }
}