using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public GameObject pauseMenuUI;
    public GameObject gameOverUI;
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI bestTimeText;
    public GameObject newRecordText;
    public timer timerScript;
    public MonoBehaviour playerControllerScript;
    public UpgradeManager upgradeManager;
    public string menuSceneName = "MainMenu";

    private enum GameState { Playing, Paused, Upgrading, GameOver }
    private static GameState state;
    public static bool isPaused => state == GameState.Paused;
    public static bool isGameOver => state == GameState.GameOver;
    public static bool IsGameplayBlocked => state != GameState.Playing;

    void Awake()
    {
        SetState(GameState.Playing);
        if (newRecordText != null) newRecordText.SetActive(false);
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && !Application.isBatchMode) PauseGame();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            if (Input.GetKeyDown(KeyCode.Tab) && upgradeManager != null)
                ToggleUpgradeMenu();
            return;
        }

        switch (state)
        {
            case GameState.Playing: PauseGame(); break;
            case GameState.Paused: ResumeGame(); break;
            case GameState.Upgrading: ToggleUpgradeMenu(); break;
        }
    }

    void SetState(GameState next)
    {
        state = next;
        bool playing = next == GameState.Playing;
        Time.timeScale = playing ? 1f : 0f;
        Cursor.lockState = playing ? CursorLockMode.Confined : CursorLockMode.None;
        Cursor.visible = !playing;

        if (pauseMenuUI != null) pauseMenuUI.SetActive(next == GameState.Paused);
        if (gameOverUI != null) gameOverUI.SetActive(next == GameState.GameOver);
        if (upgradeManager != null) upgradeManager.SetMenuVisible(next == GameState.Upgrading, playing);
        if (playerControllerScript != null) playerControllerScript.enabled = playing;
    }

    public void TriggerGameOver()
    {
        if (isGameOver) return;
        SetState(GameState.GameOver);
        if (timerScript == null) return;

        float finalTime = timerScript.StopTimer();
        float bestTime = Mathf.Max(PlayerPrefs.GetFloat("BestSurvivalTime"), PlayerPrefs.GetFloat("BestTime"));
        bool newRecord = finalTime > bestTime;
        bestTime = Mathf.Max(finalTime, bestTime);
        PlayerPrefs.SetFloat("BestSurvivalTime", bestTime);
        PlayerPrefs.Save();

        if (timeText != null) timeText.text = "Survived : " + FormatTime(finalTime);
        if (bestTimeText != null) bestTimeText.text = "Best : " + FormatTime(bestTime);
        if (newRecordText != null) newRecordText.SetActive(newRecord);
    }

    static string FormatTime(float seconds) =>
        $"{Mathf.FloorToInt(seconds / 60):00}:{Mathf.FloorToInt(seconds % 60):00}";

    public void ToggleUpgradeMenu()
    {
        if (state == GameState.Playing) SetState(GameState.Upgrading);
        else if (state == GameState.Upgrading) SetState(GameState.Playing);
    }

    public void PauseGame()
    {
        if (state == GameState.Playing) SetState(GameState.Paused);
    }

    public void ResumeGame()
    {
        if (state == GameState.Paused) SetState(GameState.Playing);
    }

    public void RetryGame()
    {
        SetState(GameState.Playing);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void BackToMainMenu()
    {
        SetState(GameState.Playing);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(menuSceneName);
    }

    public void QuitGame() => Application.Quit();
}
