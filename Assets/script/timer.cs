using UnityEngine;
using TMPro;

public class timer : MonoBehaviour
{
    public TextMeshProUGUI timerText;
    public bool startOnPlay = true;
    public float currentSurvivalTime;
    private bool isRunning;

    void Start()
    {
        if (startOnPlay) StartTimer();
        UpdateUI();
    }

    void Update()
    {
        if (!isRunning || GameManager.IsGameplayBlocked) return;
        currentSurvivalTime += Time.deltaTime;
        UpdateUI();
    }

    void UpdateUI()
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(currentSurvivalTime / 60);
            int seconds = Mathf.FloorToInt(currentSurvivalTime % 60);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }
    }

    public void RestoreTime(float seconds)
    {
        currentSurvivalTime = seconds;
        UpdateUI();
    }

    public void StartTimer() => isRunning = true;

    public void PauseTimer() => isRunning = false;

    public float StopTimer()
    {
        PauseTimer();
        return currentSurvivalTime;
    }
}
