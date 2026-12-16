using UnityEngine;
using TMPro;

public class timer : MonoBehaviour
{
    public TextMeshProUGUI timerText;
    public bool startOnPlay = true;
    public float currentSurvivalTime;
    private bool isRunning;
    private int displayedSecond = -1;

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
        int elapsed = Mathf.FloorToInt(currentSurvivalTime);
        if (timerText == null || displayedSecond == elapsed) return;
        displayedSecond = elapsed;
        timerText.text = $"{elapsed / 60:00}:{elapsed % 60:00}";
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
