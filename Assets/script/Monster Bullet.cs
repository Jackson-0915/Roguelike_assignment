using UnityEngine;

public class MonsterBullet : MonoBehaviour
{
    public float speed = 10f;    // 子彈飛行速度
    public int damage = 10;      // 傷害
    public float lifeTime = 3f;  // 幾秒後自動銷毀 (避免飛到天荒地老)

    void Start()
    {
        // 時間到自動銷毀
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        // 讓子彈一直往「前方」飛
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    // 當子彈撞到東西時
    void OnTriggerEnter(Collider other)
    {
        // 1. 如果撞到玩家
        if (other.CompareTag("Player"))
        {
            // 呼叫玩家扣血
            PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
            }

            // 撞到人就銷毀子彈
            Destroy(gameObject);
        }
        // 2. 如果撞到牆壁或其他障礙物 (除了敵人自己)
        else if (!other.CompareTag("Enemy"))
        {
            Destroy(gameObject);
        }
    }
}
