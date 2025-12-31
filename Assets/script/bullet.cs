using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("子彈設定")]
    public float speed = 20f;
    public float lifeTime = 3f;
    public float damage; // 不要在这里给初始值，让 WeaponSystem 来给

    [Header("特效設定")]
    public GameObject hitEffectPrefab;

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
        if (other.CompareTag("Enemy"))
        {
            MonsterHealth monster = other.GetComponent<MonsterHealth>();
            if (monster != null)
            {
                monster.TakeDamage(damage); // 这里的 damage 是枪传进来的实时数值
            }
            SpawnHitEffect();
            Destroy(gameObject);
        }
        else if (other.CompareTag("Wall") || other.CompareTag("Ground"))
        {
            SpawnHitEffect();
            Destroy(gameObject);
        }
    }

    void SpawnHitEffect()
    {
        if (hitEffectPrefab != null)
        {
            Instantiate(hitEffectPrefab, transform.position, transform.rotation);
        }
    }
}