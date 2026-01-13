using UnityEngine;
using TMPro;

public class timer : MonoBehaviour
{
    [Header("UI Settings")]
    [Tooltip("Drag the Text (TMP) object from the Hierarchy here")]
    public TextMeshProUGUI timerText;

    [Header("Timer Settings")]
    public bool startOnPlay = true;

    [Header("Player Reference")]
    public PlayerMovement playerControl;

    public float currentSurvivalTime = 0f;
    private bool isRunning = false;

    void Start()
    {
        if (startOnPlay)
        {
            StartTimer();
        }
    }

    void Update()
    {
        if (isRunning)
        {
            currentSurvivalTime += Time.deltaTime;
            UpdateUI();
        }
    }

    void UpdateUI()
    {
        float minutes = Mathf.FloorToInt(currentSurvivalTime / 60);
        float seconds = Mathf.FloorToInt(currentSurvivalTime % 60);
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    public void StartTimer()
    {
        isRunning = true;
    }

    public void PauseTimer()
    {
        isRunning = false;
    }

   
    public float StopTimer()
    {
    
        if (!isRunning) return currentSurvivalTime;

        isRunning = false;
        

      
        if (playerControl != null)
        {

            playerControl.enabled = false;

            
            if (playerControl.soldierAnimator != null)
            {
                playerControl.soldierAnimator.enabled = false;
            }

            
            playerControl.transform.Rotate(-90, 0, 0);

           
        }

        return currentSurvivalTime;
    }
}