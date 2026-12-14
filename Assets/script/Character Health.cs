using UnityEngine;
using UnityEngine.UI;
using TMPro; // Required for text display components

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("UI Settings")]
    public Image healthImage;          // Red health bar (Image with Filled mode)
    public TextMeshProUGUI healthText; // Numeric display (e.g., 80/100)

    [Header("Component References")]
    public Animator animator;                 // Used for death animation
    public MonoBehaviour playerControlScript; // Reference to player control script
    public timer GameClocktimer;              // Reference to the Timer script

    private bool isDead = false;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    void Start()
    {
        UpdateUI(); // Initialize UI state

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        UpdateUI(); // Update UI when damage is taken

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void UpgradeMaxHealth(float bonus)
    {
        maxHealth += bonus;
        currentHealth += bonus;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        UpdateUI(); // Update UI when max health is increased
    }

    // --- Core UI Update Logic ---
    void UpdateUI()
    {
        // 1. Update the graphical health bar fill amount
        if (healthImage != null)
        {
            healthImage.fillAmount = currentHealth / maxHealth;
        }

        // 2. Update the numeric health text
        if (healthText != null)
        {
            // Cast to int to remove decimals (e.g., displaying "80" instead of "80.5")
            healthText.text = $"{(int)currentHealth} / {(int)maxHealth}";
        }
    }

    public void RestoreHealth(float maximum, float current)
    {
        maxHealth = maximum;
        currentHealth = Mathf.Clamp(current, 0f, maximum);
        UpdateUI();
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            int upperBody = animator.GetLayerIndex("UpperBody");
            if (upperBody >= 0) animator.SetLayerWeight(upperBody, 0f);
            animator.SetTrigger("Dead");
        }

        if (playerControlScript != null) playerControlScript.enabled = false;
        if (GameClocktimer != null) GameClocktimer.StopTimer();

        GameManager game = FindObjectOfType<GameManager>();
        if (game != null) game.TriggerGameOver();
    }
}
