using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Bullet : MonoBehaviour
{
    [Header("子彈設定")]
    public float speed = 20f;
    public float lifeTime = 3f;
    public float damage; // 不要在这里给初始值，让 WeaponSystem 来给

    [Header("特效設定")]
    public GameObject hitEffectPrefab;
    private bool hasHit;
    private BoxCollider hitBox;

    void Awake() => hitBox = GetComponent<BoxCollider>();

    float expires;
    void OnEnable()
    {
        hasHit = false;
        expires = Time.time + lifeTime;
    }

    void Update()
    {
        if (hasHit || Time.deltaTime <= 0f) return;
        if (Time.time >= expires) { ProjectilePool.Release(gameObject); return; }
        Collider hit = CombatPath.Sweep<MonsterHealth>(hitBox, speed * Time.deltaTime);
        if (hit != null) OnTriggerEnter(hit);
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;

        MonsterHealth monster = other.GetComponentInParent<MonsterHealth>();
        if (monster == null && !CombatPath.IsCover(other)) return;

        hasHit = true;
        if (monster != null && !monster.IsDead && damage > 0)
        {
            monster.TakeDamage(damage);
            CombatFeedback.Current?.Hit(monster.IsDead);
        }
        SpawnHitEffect();
        ProjectilePool.Release(gameObject);
    }

    void SpawnHitEffect()
    {
        if (hitEffectPrefab != null)
            ProjectilePool.Impact(hitEffectPrefab, transform.position, transform.rotation);
    }
}
