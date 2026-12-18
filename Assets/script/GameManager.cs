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
    public static int Kills { get; private set; }
    public static int Earned { get; private set; }
    public static void RecordKill() => Kills++;
    public static void RecordPickup(int value) => Earned += value;
    public static void RestoreStats(int kills, int earned)
    {
        Kills = kills;
        Earned = earned;
    }

    public static TextMeshProUGUI Panel(Transform parent, string title, Vector2 anchor,
        Vector2 position, Vector2 size, int fontSize)
    {
        var background = new GameObject(title, typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>();
        background.transform.SetParent(parent, false);
        background.raycastTarget = false;
        background.color = new Color(.035f, .065f, .105f, .86f);
        var rect = background.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var label = new GameObject("Details", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(rect, false);
        label.rectTransform.sizeDelta = size - new Vector2(16, 6);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.fontSize = fontSize;
        return label;
    }

    void Awake()
    {
        RestoreStats(0, 0);
        SetState(GameState.Playing);
        if (timerScript != null && upgradeManager != null)
        {
            gameObject.AddComponent<WorldCycle>().Setup(this);
            gameObject.AddComponent<Construction>().Setup(upgradeManager);
        }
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
        if (!playing && Construction.Current != null) Construction.Current.Cancel();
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
        if (gameOverUI != null && upgradeManager != null)
            Panel(gameOverUI.transform, "Run totals", Vector2.one * .5f,
                new Vector2(0, -68), new Vector2(820, 54), 27).text = Summary();
    }

    public string Summary() =>
        $"Kills  {Kills}     |     Coins earned  {Earned}     |     Weapon  {upgradeManager.WeaponName}";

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
