using UnityEngine;

public class WeaponSystem : MonoBehaviour
{
    [Header("发射设置")]
    public GameObject bulletPrefab;   // 把你的子弹 Prefab 拖到这里
    public Transform firePoint;      // 在枪口位置创建一个空物体，拖到这里
    public float fireRate = 0.2f;// 射速（秒/发）
    // 添加这一行逻辑
    [Header("伤害数值")]
    public float damage = 10f;
    [Header("武器模型库")]
    // 将你所有的武器模型（作为子物体）拖入这个数组
    public GameObject[] weaponModels;

    private float nextFireTime = 0f;

    void Update()
    {
        // 检测鼠标左键点击或长按
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

   

    // 切换武器模型的方法
    public void SwitchWeaponModel(int level)
    {
        // 1. 检查索引是否越界
        if (level >= weaponModels.Length) return;

        // 2. 隐藏所有武器
        foreach (GameObject model in weaponModels)
        {
            model.SetActive(false);
        }

        // 3. 显示当前等级对应的武器
        weaponModels[level].SetActive(true);

        // 4. (可选) 重新指定火口位置
        // 如果每个模型火口位置不同，可以在子物体上挂个脚本找 FirePoint
        Transform newFirePoint = weaponModels[level].transform.Find("FirePoint");
        if (newFirePoint != null) firePoint = newFirePoint;
    }

    void Shoot()
    {
        // 1. 在枪口位置实例化子弹
        // 2. Quaternion.identity 表示使用默认旋转，或者使用 firePoint 的旋转
        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);

        // 确保子弹的角度和枪口一致
        // 因为 Player 已经看向鼠标了，所以枪口也会看向鼠标
    }
    public void EvolveWeapon(GameObject newBullet, float newFireRate)
    {
        bulletPrefab = newBullet;
        fireRate = newFireRate;
        Debug.Log("武器已进化！");
    }
}