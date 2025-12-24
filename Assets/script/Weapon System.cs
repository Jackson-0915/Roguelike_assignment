using UnityEngine;

public class WeaponSystem : MonoBehaviour
{
    [Header("发射设置")]
    public GameObject bulletPrefab;   // 把你的子弹 Prefab 拖到这里
    public Transform firePoint;      // 在枪口位置创建一个空物体，拖到这里
    public float fireRate = 0.2f;    // 射速（秒/发）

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

    void Shoot()
    {
        // 1. 在枪口位置实例化子弹
        // 2. Quaternion.identity 表示使用默认旋转，或者使用 firePoint 的旋转
        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);

        // 确保子弹的角度和枪口一致
        // 因为 Player 已经看向鼠标了，所以枪口也会看向鼠标
    }
}