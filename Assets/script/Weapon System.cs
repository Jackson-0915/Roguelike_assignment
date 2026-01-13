using UnityEngine;

public class WeaponSystem : MonoBehaviour
{
    [System.Serializable]
    public struct WeaponData
    {
        public string weaponName;
        public GameObject model;    
        public float baseDamage;
        public float baseFireRate;
        [Header("霰弹枪设置")]
        public int pelletCount;     
        public float spreadAngle;   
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
        if (weaponLibrary != null && weaponLibrary.Length > 0)
        {
            SwitchWeaponModel(0);
        }
        else
        {
            Debug.LogError("empty");
        }
    }

    void Update()
    {
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime && fireRate > 0)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    public void SwitchWeaponModel(int level)
    {
        if (weaponLibrary == null || level >= weaponLibrary.Length) return;

        for (int i = 0; i < weaponLibrary.Length; i++)
        {
            if (weaponLibrary[i].model != null)
                weaponLibrary[i].model.SetActive(i == level);
        }

       
        damage = weaponLibrary[level].baseDamage;
        fireRate = weaponLibrary[level].baseFireRate;
        currentPelletCount = weaponLibrary[level].pelletCount;
        currentSpreadAngle = weaponLibrary[level].spreadAngle;

        Transform newFirePoint = weaponLibrary[level].model.transform.Find("FirePoint");
        if (newFirePoint != null) firePoint = newFirePoint;

        Debug.Log("change weapon:" + weaponLibrary[level].weaponName);
    }

    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null) return;

        for (int i = 0; i < Mathf.Max(1, currentPelletCount); i++)
        {
            float randomOffset = Random.Range(-currentSpreadAngle / 2f, currentSpreadAngle / 2f);
            Quaternion bulletRotation = firePoint.rotation * Quaternion.Euler(0, randomOffset, 0);

            GameObject bulletObj = Instantiate(bulletPrefab, firePoint.position, bulletRotation);

            Bullet bulletScript = bulletObj.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.damage = this.damage;
            }
        }
    }
}