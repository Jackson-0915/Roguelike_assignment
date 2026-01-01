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

    [Header("属性计价 (Atk/Rate/Speed/Health)")]
    public int basePrice = 10;      // 基础起始价格
    public int priceStep = 15;      // 属性每级增量
    public float weaponPriceMultiplier = 2.0f; // 换枪后，属性升级价格的翻倍系数

    [Header("武器进化计价")]
    public int weaponEvoBasePrice = 100;    // 第一次进化的基础价格
    public float weaponEvoExponent = 2.5f;  // 价格指数增长系数 (数值越高后期越贵)

    private int speedLv, healthLv, attackLv, fireRateLv, weaponLv = 0;

    private const int STAT_MAX = 5;      // 攻击和射速满5级可进化
    private const int OTHER_MAX = 20;    // 速度和血量上限
    private const int UNLOCK_REQ = 5;    // 进化门槛

    [Header("按钮文字引用 (TMP)")]
    public TextMeshProUGUI speedTxt, healthTxt, attackTxt, fireRateTxt, weaponTxt;

    private bool isPaused = false;

    // --- 属性计价公式 ---
    int GetStatCost(int lv, int wLv)
    {
        int basicCost = basePrice + (lv * priceStep);
        return Mathf.RoundToInt(basicCost * (1 + wLv * weaponPriceMultiplier));
    }

    // --- 武器进化计价公式 (新增/修改) ---
    // 公式：基础进化价 * (系数 ^ 当前武器等级)
    // 例如：100 * (2.5^0) = 100, 100 * (2.5^1) = 250, 100 * (2.5^2) = 625...
    int GetWeaponEvoCost(int wLv)
    {
        return Mathf.RoundToInt(weaponEvoBasePrice * Mathf.Pow(weaponEvoExponent, wLv));
    }

    void Start()
    {
        if (weaponSystem == null) Debug.LogError("UpgradeManager: 缺少 WeaponSystem 引用！");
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

        // 1. 暫停時間 (停止物理、動畫、怪物移動)
        Time.timeScale = isPaused ? 0f : 1f;

        // 2. 處理滑鼠游標
        Cursor.visible = isPaused;
        // 暫停時解除鎖定，遊戲時鎖定游標 (通常用 Locked 比 Confined 更好)
        Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;

        // 3. ★關鍵修改：直接禁用玩家的操作腳本
        // 這樣暫停時就不能轉視角、不能走路、不能開槍
        if (playerMovement != null)
            playerMovement.enabled = !isPaused; // 暫停時 false(關)，遊戲時 true(開)

        if (weaponSystem != null)
            weaponSystem.enabled = !isPaused;   // 暫停時 false(關)，遊戲時 true(開)

        // 4. 如果你有額外的「滑鼠視角腳本」(例如 MouseLook)，也要在這裡關掉
        // Camera.main.GetComponent<MouseLook>().enabled = !isPaused;

        if (isPaused) UpdateAllUI();
    }

    // --- 升级逻辑 ---

    public void UpgradeAttack()
    {
        if (weaponSystem == null || UICoinsAmount.Instance == null) return;
        if (attackLv < STAT_MAX && UICoinsAmount.Instance.SpendCoins(GetStatCost(attackLv, weaponLv)))
        {
            weaponSystem.damage += 10f;
            attackLv++;
            UpdateAllUI();
        }
    }

    public void UpgradeFireRate()
    {
        if (weaponSystem == null || UICoinsAmount.Instance == null) return;
        if (fireRateLv < STAT_MAX && weaponSystem.fireRate > 0.05f)
        {
            if (UICoinsAmount.Instance.SpendCoins(GetStatCost(fireRateLv, weaponLv)))
            {
                weaponSystem.fireRate -= 0.02f;
                fireRateLv++;
                UpdateAllUI();
            }
        }
    }

    public void UpgradeWeapon()
    {
        if (weaponSystem == null || UICoinsAmount.Instance == null) return;

        // 1. 满足 Lv.5 门槛
        if (attackLv < UNLOCK_REQ || fireRateLv < UNLOCK_REQ) return;

        // 2. 获取当前进化需要的费用
        int evoCost = GetWeaponEvoCost(weaponLv);

        // 3. 检查武器库是否有下一级模型
        if (weaponLv < weaponSystem.weaponLibrary.Length - 1 &&
            UICoinsAmount.Instance.SpendCoins(evoCost))
        {
            weaponLv++;
            weaponSystem.SwitchWeaponModel(weaponLv);

            // 4. 重置属性等级
            attackLv = 0;
            fireRateLv = 0;

            UpdateAllUI();
        }
    }

    // --- UI 刷新 ---

    void UpdateAllUI()
    {
        SetText(speedTxt, "Move Speed", speedLv, OTHER_MAX, 0);
        SetText(healthTxt, "Health", healthLv, OTHER_MAX, 0);
        SetText(attackTxt, "Atk Damage", attackLv, STAT_MAX, weaponLv);
        SetText(fireRateTxt, "Fire Rate", fireRateLv, STAT_MAX, weaponLv);

        if (weaponTxt != null && weaponSystem != null)
        {
            if (attackLv < UNLOCK_REQ || fireRateLv < UNLOCK_REQ)
                weaponTxt.text = $"Weapon Evolution\n<color=red>Need Atk/Rate Lv.5</color>";
            else if (weaponLv >= weaponSystem.weaponLibrary.Length - 1)
                weaponTxt.text = $"Weapon Evolution\n<color=red>MAX TIER</color>";
            else
                weaponTxt.text = $"Weapon Evolution\n<color=yellow>${GetWeaponEvoCost(weaponLv)}</color>";
        }
    }

    void SetText(TextMeshProUGUI txt, string label, int lv, int max, int wLv)
    {
        if (txt == null) return;
        if (lv >= max) txt.text = $"{label}\n<color=red>MAX</color>";
        else
        {
            int currentCost = GetStatCost(lv, wLv);
            txt.text = $"{label} Lv.{lv + 1}\n<color=yellow>${currentCost}</color>";
        }
    }

    

    public void UpgradeSpeed()
    {
        if (playerMovement == null || UICoinsAmount.Instance == null) return;
        if (speedLv < OTHER_MAX && UICoinsAmount.Instance.SpendCoins(GetStatCost(speedLv, 0))) // 速度不随武器变贵
        {
            playerMovement.walkSpeed += 0.5f;
            speedLv++;
            UpdateAllUI();
        }
    }

    public void UpgradeHealth()
    {
        if (playerHealth == null || UICoinsAmount.Instance == null) return;
        if (healthLv < OTHER_MAX && UICoinsAmount.Instance.SpendCoins(GetStatCost(healthLv, 0)))
        {
            playerHealth.UpgradeMaxHealth(30f);
            healthLv++;
            UpdateAllUI();
        }
    }
    // 1. 抓取目前的等級數據打包
    public int[] GetUpgradeLevels()
    {
        // 回傳順序：速度, 血量, 攻擊, 射速, 武器階級
        return new int[] { speedLv, healthLv, attackLv, fireRateLv, weaponLv };
    }

    // 2. 讀檔時載入等級數據
    public void LoadUpgradeLevels(int[] lvs)
    {
        if (lvs == null || lvs.Length < 5) return;

        speedLv = lvs[0];
        healthLv = lvs[1];
        attackLv = lvs[2];
        fireRateLv = lvs[3];
        weaponLv = lvs[4];

        // 同步更新武器模型
        if (weaponSystem != null) weaponSystem.SwitchWeaponModel(weaponLv);

        UpdateAllUI();
    }
}

