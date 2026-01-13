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
    public int basePrice = 10;     
    public int priceStep = 15;      
    public float weaponPriceMultiplier = 2.0f;

    [Header("武器进化计价")]
    public int weaponEvoBasePrice = 100;    
    public float weaponEvoExponent = 2.5f;  

    private int speedLv, healthLv, attackLv, fireRateLv, weaponLv = 0;

    private const int STAT_MAX = 5;      
    private const int OTHER_MAX = 20;   
    private const int UNLOCK_REQ = 5;    

    [Header("按钮文字引用 (TMP)")]
    public TextMeshProUGUI speedTxt, healthTxt, attackTxt, fireRateTxt, weaponTxt;
    [Header("UI 准星引用")]
    public GameObject crosshairUI; 
    private bool isPaused = false;

    int GetStatCost(int lv, int wLv)
    {
        int basicCost = basePrice + (lv * priceStep);
        return Mathf.RoundToInt(basicCost * (1 + wLv * weaponPriceMultiplier));
    }

   
    int GetWeaponEvoCost(int wLv)
    {
        return Mathf.RoundToInt(weaponEvoBasePrice * Mathf.Pow(weaponEvoExponent, wLv));
    }

    void Start()
    {
        if (weaponSystem == null) Debug.LogError("");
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

        if (crosshairUI != null)
        {
            crosshairUI.SetActive(!isPaused);
        }

        Time.timeScale = isPaused ? 0f : 1f;

        Cursor.visible = isPaused; 
        Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Confined; 

        if (isPaused) UpdateAllUI();
    }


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

        if (attackLv < UNLOCK_REQ || fireRateLv < UNLOCK_REQ) return;

        int evoCost = GetWeaponEvoCost(weaponLv);

        if (weaponLv < weaponSystem.weaponLibrary.Length - 1 &&
            UICoinsAmount.Instance.SpendCoins(evoCost))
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
}

