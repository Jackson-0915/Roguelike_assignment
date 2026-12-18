using UnityEngine;

[DefaultExecutionOrder(100)]
public class WeaponSystem : MonoBehaviour
{
    [System.Serializable]
    public struct WeaponData
    {
        public string weaponName;
        public GameObject model;
        public Transform firePoint;
        [Min(1)] public int statCost;
        [Min(0)] public int evolutionCost;
        public float baseDamage;
        public float baseFireRate;
        [Header("霰弹枪设置")]
        public int pelletCount;     
        public Vector3 leftWristOffset;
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
    public Animator animator;
    private float nextFireTime;
    private PlayerMovement player;
    private SupportHand supportHand;

    void Awake()
    {
        player = GetComponent<PlayerMovement>();
        if (animator != null && animator.isHuman)
            supportHand = animator.gameObject.AddComponent<SupportHand>();
        if (weaponLibrary != null && weaponLibrary.Length > 0) SwitchWeaponModel(0);
    }

    void LateUpdate()
    {
        if (GameManager.IsGameplayBlocked || (Construction.Current != null && Construction.Current.Busy)) return;
        if ((Input.GetMouseButtonDown(0) || Input.GetMouseButton(0)) && Time.time >= nextFireTime && fireRate > 0)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    public void SwitchWeaponModel(int level)
    {
        if (weaponLibrary == null || level < 0 || level >= weaponLibrary.Length) return;
        WeaponData weapon = weaponLibrary[level];

        for (int i = 0; i < weaponLibrary.Length; i++)
        {
            if (weaponLibrary[i].model != null)
                weaponLibrary[i].model.SetActive(i == level);
        }

        if (supportHand != null)
        {
            supportHand.grip = weapon.model != null ? weapon.model.transform.parent : null;
            supportHand.offset = weapon.leftWristOffset;
        }

        damage = weapon.baseDamage;
        fireRate = weapon.baseFireRate;
        currentPelletCount = weapon.pelletCount;
        currentSpreadAngle = weapon.spreadAngle;
        firePoint = weapon.firePoint;
        if (firePoint == null && weapon.model != null)
            firePoint = weapon.model.transform.Find("FirePoint");
        if (firePoint == null)
            Debug.LogWarning($"Missing FirePoint for {weapon.weaponName}.", this);
    }

    public float RemainingFireDelay => Mathf.Max(0f, nextFireTime - Time.time);

    public void RestoreCooldown(float delay)
    {
        // An upgrade can shorten the interval while the previous shot is cooling down.
        float longestInterval = fireRate;
        foreach (var weapon in weaponLibrary)
            longestInterval = Mathf.Max(longestInterval, weapon.baseFireRate);
        nextFireTime = Time.time + Mathf.Clamp(delay, 0f, longestInterval);
    }

    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null) return;
        if (animator != null) animator.SetTrigger("Shoot");

        Vector3 muzzlePosition = firePoint.position;
        // The animated muzzle can extend through cover at point-blank range.
        if (CombatPath.Blocked(transform.position, muzzlePosition)) return;
        CombatFeedback.Current?.Shot();
        Quaternion aimRotation = firePoint.rotation;
        if (player != null && PlayerMovement.TryGetAimPoint(muzzlePosition.y, out Vector3 target))
        {
            Vector3 direction = target - muzzlePosition;
            if (direction.sqrMagnitude > 0.04f)
                aimRotation = Quaternion.LookRotation(direction);
            else
                aimRotation = player.transform.rotation;
        }

        for (int i = 0; i < Mathf.Max(1, currentPelletCount); i++)
        {
            float randomOffset = Random.Range(-currentSpreadAngle / 2f, currentSpreadAngle / 2f);
            Quaternion bulletRotation = aimRotation * Quaternion.Euler(0, randomOffset, 0);

            GameObject bulletObj = ProjectilePool.Spawn(bulletPrefab, muzzlePosition, bulletRotation);

            Bullet bulletScript = bulletObj.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.damage = this.damage;
            }
        }
    }
}
