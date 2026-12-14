using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("子彈設定")]
    public float speed = 20f;
    public float lifeTime = 3f;
    public float damage; // 不要在这里给初始值，让 WeaponSystem 来给

    [Header("特效設定")]
    public GameObject hitEffectPrefab;
    private bool hasHit;

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;

        MonsterHealth monster = other.GetComponentInParent<MonsterHealth>();
        if (monster == null && !other.CompareTag("Wall") && !other.CompareTag("Ground")) return;

        hasHit = true;
        if (monster != null) monster.TakeDamage(damage);
        SpawnHitEffect();
        Destroy(gameObject);
    }

    void SpawnHitEffect()
    {
        if (hitEffectPrefab != null)
        {
            Instantiate(hitEffectPrefab, transform.position, transform.rotation);
        }
    }
}