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
    private float nextDamageTime;
    const float ProtectionDuration = 0.6f;
    public float RemainingProtection => Mathf.Max(0f, nextDamageTime - Time.time);
    private readonly System.Collections.Generic.HashSet<Collider> hitAreas = new System.Collections.Generic.HashSet<Collider>();

    public bool CanBeHitByProjectile(Collider area)
    {
        return hitAreas.Count == 0 ? area is CharacterController : hitAreas.Contains(area);
    }

    public bool WithinMeleeStrike(Vector3 origin, Vector3 forward, float reach)
    {
        float depth = Vector3.Dot(transform.position - origin, forward);
        if (depth <= 0f || depth > reach) return false;
        Vector3 strike = origin + forward * depth;
        const float swingRadius = 0.32f;
        if (hitAreas.Count == 0)
            return (transform.position - strike).sqrMagnitude <= swingRadius * swingRadius;
        foreach (Collider part in hitAreas)
            if ((part.ClosestPoint(strike) - strike).sqrMagnitude <= swingRadius * swingRadius)
                return true;
        return false;
    }

    // Each segment follows its animated parent. The movement capsule and pickup
    // trigger remain independent of the visible pose.
    void AddSegment(HumanBodyBones from, HumanBodyBones to, float radius)
    {
        Transform bone = animator.GetBoneTransform(from);
        Transform end = animator.GetBoneTransform(to);
        if (bone == null || end == null) return;
        Vector3 span = bone.InverseTransformPoint(end.position);
        if (span.sqrMagnitude < 0.0001f) return;
        var part = new GameObject("Hit area " + from);
        part.layer = gameObject.layer;
        part.transform.SetParent(bone, false);
        part.transform.localPosition = span * 0.5f;
        part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, span);
        var shape = part.AddComponent<CapsuleCollider>();
        shape.isTrigger = true;
        shape.radius = radius;
        shape.height = span.magnitude + radius;
        hitAreas.Add(shape);
    }

    void BuildHitAreas()
    {
        if (animator == null || !animator.isHuman) return;
        AddSegment(HumanBodyBones.Hips, HumanBodyBones.Chest, 0.19f);
        AddSegment(HumanBodyBones.Chest, HumanBodyBones.Neck, 0.21f);
        AddSegment(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 0.10f);
        AddSegment(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 0.10f);
        AddSegment(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.085f);
        AddSegment(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.085f);
        AddSegment(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 0.075f);
        AddSegment(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 0.075f);
        AddSegment(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.065f);
        AddSegment(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.065f);
        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head == null) return;
        var sphere = head.gameObject.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.center = head.InverseTransformVector(Vector3.up * 0.12f);
        sphere.radius = 0.15f;
        hitAreas.Add(sphere);
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0f || currentHealth >= maxHealth) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        UpdateUI();
    }

    void Awake()
    {
        currentHealth = maxHealth;
    }

    void Start()
    {
        UpdateUI(); // Initialize UI state

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        BuildHitAreas();
    }

    public void TakeDamage(float amount) => TakeDamage(amount, Vector3.zero);

    public void TakeDamage(float amount, Vector3 towardSource)
    {
        if (GameManager.IsGameplayBlocked || isDead || amount <= 0f || Time.time < nextDamageTime) return;
        CombatFeedback.Current?.Damage(towardSource);
        // Overlapping hits from a single wave should leave time to dodge.
        nextDamageTime = Time.time + ProtectionDuration;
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

    public void RestoreHealth(float maximum, float current, float protection = 0f)
    {
        nextDamageTime = Time.time + Mathf.Clamp(protection, 0f, ProtectionDuration);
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
