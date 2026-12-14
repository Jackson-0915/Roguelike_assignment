using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("UI Settings")]
    public TextMeshProUGUI flashingText;
    public float flashSpeed = 3f;

    [Header("Scene Settings")]
    // Ensure this matches the scene name in your Build Settings exactly
    public string gameSceneName = "NHP_Prefabs";

    private bool isGameStarted = false;

    void Start()
    {
        if (flashingText != null && SaveManager.HasSave)
            flashingText.text += "\n<size=60%>Press F9 to Continue</size>";
    }

    void Update()
    {
        // 1. Text flashing effect
        if (flashingText != null)
        {
            float alpha = (Mathf.Sin(Time.time * flashSpeed) + 1) / 2;
            flashingText.color = new Color(flashingText.color.r, flashingText.color.g, flashingText.color.b, alpha);
        }

        // 2. Press Space bar to start a new game
        if (Input.GetKeyDown(KeyCode.Space) && !isGameStarted)
        {
            StartNewGame();
        }
        else if (Input.GetKeyDown(KeyCode.F9) && SaveManager.HasSave)
        {
            LoadSavedGame();
        }
    }

    // --- Triggered by Space: Start New Game ---
    public void StartNewGame()
    {
        if (isGameStarted) return;
        isGameStarted = true;

        // Reset time scale to 1 to ensure the game doesn't freeze upon loading
        Time.timeScale = 1f;

        Debug.Log("Starting New Game: Clearing load flags");
        PlayerPrefs.SetInt("IsLoadingGame", 0);
        SceneManager.LoadScene(gameSceneName);
    }

    // Restore the saved run from the main menu.
    public void LoadSavedGame()
    {
        if (isGameStarted) return;
        isGameStarted = true;

        Time.timeScale = 1f;

        // Key Fix: Set flag to 1 so the SaveManager in the next scene knows to load data
        PlayerPrefs.SetInt("IsLoadingGame", 1);

        // Load the game scene and let the SaveManager handle the rest
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}