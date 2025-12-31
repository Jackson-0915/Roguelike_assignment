using UnityEngine;

public class WeaponSystem : MonoBehaviour
{
    [System.Serializable]
    public struct WeaponData
    {
        public string weaponName;
        public GameObject model;    // 必须是从 Hierarchy 拖入的场景物体
        public float baseDamage;
        public float baseFireRate;
        [Header("霰弹枪设置")]
        public int pelletCount;     // 子弹数量 (普通枪填 1)
        public float spreadAngle;   // 散发角度
    }

    [Header("武器库设置")]
    public WeaponData[] weaponLibrary;

    [Header("当前实时数值 (自动同步)")]
    public float damage;
    public float fireRate;
    public int currentPelletCount;
    public float currentSpreadAngle;

    public GameObject bulletPrefab;
    public Transform firePoint;
    private float nextFireTime = 0f;

    void Start()
    {
        // 游戏开始时初始化第一把武器
        if (weaponLibrary != null && weaponLibrary.Length > 0)
        {
            SwitchWeaponModel(0);
        }
        else
        {
            Debug.LogError("武器库是空的！请在 Inspector 中添加武器数据。");
        }
    }

    void Update()
    {
        // 只有 fireRate 大于 0 且冷却结束时才射击 (解决射速极快问题)
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime && fireRate > 0)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    public void SwitchWeaponModel(int level)
    {
        if (weaponLibrary == null || level >= weaponLibrary.Length) return;

        // 1. 切换模型显示状态
        for (int i = 0; i < weaponLibrary.Length; i++)
        {
            if (weaponLibrary[i].model != null)
                weaponLibrary[i].model.SetActive(i == level);
        }

        // 2. 将数值重置为新武器的基础属性 (实现重置逻辑)
        damage = weaponLibrary[level].baseDamage;
        fireRate = weaponLibrary[level].baseFireRate;
        currentPelletCount = weaponLibrary[level].pelletCount;
        currentSpreadAngle = weaponLibrary[level].spreadAngle;

        // 3. 更新枪口位置
        Transform newFirePoint = weaponLibrary[level].model.transform.Find("FirePoint");
        if (newFirePoint != null) firePoint = newFirePoint;

        Debug.Log("已切换至武器：" + weaponLibrary[level].weaponName);
    }

    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null) return;

        for (int i = 0; i < Mathf.Max(1, currentPelletCount); i++)
        {
            // 计算散发偏移
            float randomOffset = Random.Range(-currentSpreadAngle / 2f, currentSpreadAngle / 2f);
            Quaternion bulletRotation = firePoint.rotation * Quaternion.Euler(0, randomOffset, 0);

            GameObject bulletObj = Instantiate(bulletPrefab, firePoint.position, bulletRotation);

            // 将伤害传给子弹
            Bullet bulletScript = bulletObj.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.damage = this.damage;
            }
        }
    }
}