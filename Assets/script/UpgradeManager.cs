using UnityEngine;
using TMPro;

public class UpgradeManager : MonoBehaviour
{
    [Header("UI 面板")]
    public GameObject upgradePanel;

    [Header("角色引用")]
    public PlayerMovement playerMovement;
    public WeaponSystem weaponSystem;
    public PlayerHealth playerHealth;

    [Header("Movement and health costs")]
    public int basePrice = 10;
    public int priceStep = 15;

    private int speedLv, healthLv, attackLv, fireRateLv, weaponLv = 0;

    private const int STAT_MAX = 5;      
    private const int OTHER_MAX = 20;   
    private const int UNLOCK_REQ = STAT_MAX;

    [Header("按钮文字引用 (TMP)")]
    public TextMeshProUGUI speedTxt, healthTxt, attackTxt, fireRateTxt, weaponTxt;
    [Header("UI 准星引用")]
    public GameObject crosshairUI; 
    public GameManager gameManager;

    private float baseWalkSpeed;
    private float baseRunSpeed;

    void Awake()
    {
        if (playerMovement == null) return;
        baseWalkSpeed = playerMovement.walkSpeed;
        baseRunSpeed = playerMovement.runSpeed;
    }

    int PlayerStatCost(int level) => basePrice + level * priceStep;

    WeaponSystem.WeaponData CurrentWeapon => weaponSystem.weaponLibrary[weaponLv];
    public string WeaponName => CurrentWeapon.weaponName;
    TextMeshProUGUI comparison;

    // Purchases and save restoration must produce the same stats, even on fast weapons.
    void ApplyWeaponStats()
    {
        var weapon = CurrentWeapon;
        weaponSystem.damage = weapon.baseDamage + attackLv * 10f;
        weaponSystem.fireRate = Mathf.Max(0.05f, weapon.baseFireRate * (1f - 0.04f * fireRateLv));
    }

    void Start()
    {
        UpdateAllUI();
    }

    public void ToggleMenu()
    {
        if (gameManager != null) gameManager.ToggleUpgradeMenu();
    }

    public void SetMenuVisible(bool visible, bool showCrosshair)
    {
        if (upgradePanel != null) upgradePanel.SetActive(visible);
        if (crosshairUI != null) crosshairUI.SetActive(showCrosshair);
        if (visible && upgradePanel != null)
        {
            if (comparison == null)
                comparison = GameManager.Panel(upgradePanel.transform, "Weapon preview",
                    new Vector2(1, .5f), new Vector2(298, -70), new Vector2(540, 290), 29);
            UpdateAllUI();
        }
    }

    public int[] GetUpgradeLevels() => new[] { speedLv, healthLv, attackLv, fireRateLv, weaponLv };

    public void RestoreUpgradeLevels(int[] levels)
    {
        speedLv = Mathf.Clamp(levels[0], 0, OTHER_MAX);
        healthLv = Mathf.Clamp(levels[1], 0, OTHER_MAX);
        attackLv = Mathf.Clamp(levels[2], 0, STAT_MAX);
        fireRateLv = Mathf.Clamp(levels[3], 0, STAT_MAX);
        weaponLv = Mathf.Clamp(levels[4], 0, weaponSystem.weaponLibrary.Length - 1);
        weaponSystem.SwitchWeaponModel(weaponLv);
        ApplyWeaponStats();
        ApplySpeedUpgrade();
        UpdateAllUI();
    }

    void ApplySpeedUpgrade()
    {
        playerMovement.walkSpeed = baseWalkSpeed + speedLv * 0.5f;
        playerMovement.runSpeed = baseRunSpeed + speedLv * 0.5f;
    }

    public void UpgradeAttack()
    {
        if (weaponSystem == null || UICoinsAmount.Instance == null) return;
        if (attackLv < STAT_MAX && UICoinsAmount.Instance.SpendCoins(CurrentWeapon.statCost))
        {
            attackLv++;
            ApplyWeaponStats();
            UpdateAllUI();
        }
    }

    public void UpgradeFireRate()
    {
        if (weaponSystem == null || UICoinsAmount.Instance == null) return;
        if (fireRateLv < STAT_MAX && UICoinsAmount.Instance.SpendCoins(CurrentWeapon.statCost))
        {
            fireRateLv++;
            ApplyWeaponStats();
            UpdateAllUI();
        }
    }

    public void UpgradeWeapon()
    {
        if (weaponSystem == null || UICoinsAmount.Instance == null) return;

        if (attackLv < UNLOCK_REQ || fireRateLv < UNLOCK_REQ) return;

        if (weaponLv < weaponSystem.weaponLibrary.Length - 1 &&
            UICoinsAmount.Instance.SpendCoins(CurrentWeapon.evolutionCost))
        {
            weaponLv++;
            weaponSystem.SwitchWeaponModel(weaponLv);

            attackLv = 0;
            fireRateLv = 0;

            UpdateAllUI();
        }
    }

    void UpdateAllUI()
    {
        SetText(speedTxt, "Move Speed", speedLv, OTHER_MAX, PlayerStatCost(speedLv));
        SetText(healthTxt, "Health", healthLv, OTHER_MAX, PlayerStatCost(healthLv));
        if (weaponSystem == null || weaponSystem.weaponLibrary == null ||
            weaponLv >= weaponSystem.weaponLibrary.Length) return;
        SetText(attackTxt, "Atk Damage", attackLv, STAT_MAX, CurrentWeapon.statCost);
        SetText(fireRateTxt, "Fire Rate", fireRateLv, STAT_MAX, CurrentWeapon.statCost);
        if (comparison != null) comparison.text = Preview();

        if (weaponTxt == null) return;
        if (weaponLv >= weaponSystem.weaponLibrary.Length - 1)
        {
            weaponTxt.text = "Weapon Evolution\n<color=yellow>MAX TIER</color>";
            return;
        }
        string next = weaponSystem.weaponLibrary[weaponLv + 1].weaponName;
        string requirement = attackLv < UNLOCK_REQ || fireRateLv < UNLOCK_REQ
            ? "<color=red>Need Atk/Rate Lv.5</color>"
            : PurchaseStatus(CurrentWeapon.evolutionCost, "Ready");
        weaponTxt.text = $"{next}  ${CurrentWeapon.evolutionCost}\n{requirement}";
    }

    public string Preview()
    {
        string Stats(string name, float damage, int count, float delay) =>
            $"<color=#FFD37A>{name}</color>\n{damage:0.#} DMG x {Mathf.Max(1, count)}    /    {1f / Mathf.Max(.05f, delay):0.##} shots/s";
        string current = Stats(WeaponName, weaponSystem.damage, CurrentWeapon.pelletCount, weaponSystem.fireRate);
        if (weaponLv + 1 >= weaponSystem.weaponLibrary.Length) return current + "\n\nMAX TIER";
        var next = weaponSystem.weaponLibrary[weaponLv + 1];
        return current + "\n\n<size=75%>AFTER EVOLUTION   /   ATK & RATE RESET</size>\n" +
            Stats(next.weaponName, next.baseDamage, next.pelletCount, next.baseFireRate);
    }

    static string PurchaseStatus(int cost, string available)
    {
        int balance = UICoinsAmount.Instance != null ? UICoinsAmount.Instance.GetCurrentCoins() : 0;
        return balance < cost
            ? $"<color=#FF9977>Need ${cost - balance} more</color>"
            : $"<color=yellow>{available}</color>";
    }

    void SetText(TextMeshProUGUI txt, string label, int lv, int max, int currentCost)
    {
        if (txt == null) return;
        if (lv >= max) txt.text = $"{label}\n<color=red>MAX</color>";
        else
        {
            string price = PurchaseStatus(currentCost, $"${currentCost}");
            txt.text = $"{label} Lv.{lv + 1}\n{price}";
        }
    }

    public void UpgradeSpeed()
    {
        if (playerMovement == null || UICoinsAmount.Instance == null) return;
        if (speedLv < OTHER_MAX && UICoinsAmount.Instance.SpendCoins(PlayerStatCost(speedLv)))
        {
            speedLv++;
            ApplySpeedUpgrade();
            UpdateAllUI();
        }
    }

    public void UpgradeHealth()
    {
        if (playerHealth == null || UICoinsAmount.Instance == null) return;
        if (healthLv < OTHER_MAX && UICoinsAmount.Instance.SpendCoins(PlayerStatCost(healthLv)))
        {
            playerHealth.UpgradeMaxHealth(30f);
            healthLv++;
            UpdateAllUI();
        }
    }
}

