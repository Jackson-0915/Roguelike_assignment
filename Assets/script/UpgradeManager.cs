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

    // 记录各项当前等级 (0-9)
    private int speedLv, healthLv, attackLv, fireRateLv, weaponLv = 0;
    private const int MAX_LEVEL = 10;

    [Header("价格配置 (Inspector 中设置 Size 为 10)")]
    public int[] speedCosts = new int[MAX_LEVEL];
    public int[] healthCosts = new int[MAX_LEVEL];
    public int[] attackCosts = new int[MAX_LEVEL];
    public int[] fireRateCosts = new int[MAX_LEVEL];
    public int[] weaponCosts = new int[MAX_LEVEL];

    [Header("按钮文字引用 (TMP)")]
    public TextMeshProUGUI speedTxt;
    public TextMeshProUGUI healthTxt;
    public TextMeshProUGUI attackTxt;
    public TextMeshProUGUI fireRateTxt;
    public TextMeshProUGUI weaponTxt;

    [Header("武器进化设置")]
    public GameObject[] bulletPrefabs; // 拖入 10 种不同的子弹预制件

    private bool isPaused = false;

    void Start()
    {
        upgradePanel.SetActive(false);
        UpdateAllUI();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab)) ToggleMenu();
    }

    public void ToggleMenu()
    {
        isPaused = !isPaused;
        upgradePanel.SetActive(isPaused);
        Time.timeScale = isPaused ? 0f : 1f;
        Cursor.visible = isPaused;
        Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Confined;
        if (isPaused) UpdateAllUI();
    }

    // --- 升级按钮点击事件 ---

    public void UpgradeSpeed()
    {
        if (speedLv < MAX_LEVEL && UICoinsAmount.Instance.SpendCoins(speedCosts[speedLv]))
        {
            playerMovement.walkSpeed += 1.0f; // 这里的修改会直接反映在上面的 PlayerMovement 里
            playerMovement.runSpeed += 1.2f;
            speedLv++;
            UpdateAllUI();
        }
    }

    public void UpgradeHealth()
    {
        if (healthLv < MAX_LEVEL && UICoinsAmount.Instance.SpendCoins(healthCosts[healthLv]))
        {
            playerHealth.UpgradeMaxHealth(20f); // 调用刚才新写的健康升级方法
            healthLv++;
            UpdateAllUI();
        }
    }

    public void UpgradeAttack()
    {
        if (attackLv < MAX_LEVEL && UICoinsAmount.Instance.SpendCoins(attackCosts[attackLv]))
        {
            weaponSystem.damage += 5f; // 确保 WeaponSystem 里有 public float damage
            attackLv++;
            UpdateAllUI();
        }
    }

    public void UpgradeFireRate()
    {
        if (fireRateLv < MAX_LEVEL && UICoinsAmount.Instance.SpendCoins(fireRateCosts[fireRateLv]))
        {
            weaponSystem.fireRate *= 0.9f;
            fireRateLv++;
            UpdateAllUI();
        }
    }

    public void UpgradeWeapon()
    {
        // 检查金币和等级上限
        if (weaponLv < MAX_LEVEL && UICoinsAmount.Instance.SpendCoins(weaponCosts[weaponLv]))
        {

            // 1. 切换逻辑上的子弹（如果你有不同子弹的话）
            if (weaponLv < bulletPrefabs.Length)
                weaponSystem.bulletPrefab = bulletPrefabs[weaponLv];

            // 2. 切换视觉上的模型
            weaponSystem.SwitchWeaponModel(weaponLv);

            // 3. 等级增加
            weaponLv++;
            UpdateAllUI();
        }
    }

    // --- UI 刷新逻辑 ---

    void UpdateAllUI()
    {
        SetText(speedTxt, "移动速度", speedLv, speedCosts);
        SetText(healthTxt, "生命上限", healthLv, healthCosts);
        SetText(attackTxt, "攻击伤害", attackLv, attackCosts);
        SetText(fireRateTxt, "攻击频率", fireRateLv, fireRateCosts);
        SetText(weaponTxt, "武器进化", weaponLv, weaponCosts);
    }

    void SetText(TextMeshProUGUI txt, string label, int lv, int[] costs)
    {
        if (txt == null) return;
        if (lv >= MAX_LEVEL) txt.text = $"{label}\n<color=red>MAX</color>";
        else txt.text = $"{label} Lv.{lv + 1}\n<color=yellow>${costs[lv]}</color>";
    }
}