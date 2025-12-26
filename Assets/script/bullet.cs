using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 20f;
    public float lifeTime = 3f; // 3秒后自动销毁，防止子弹无限飞增加负担

    void Start()
    {
        // 启动后自动销毁倒计时
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        // 每一帧向前飞行
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Enemy"))
        {
            // 尝试获取怪物血量脚本
            MonsterHealth monster = other.GetComponent<MonsterHealth>();
            if (monster != null)
            {
                monster.TakeDamage(10f); // 每一发子弹造成 10 点伤害
            }
            Destroy(gameObject); // 子弹撞到怪物后销毁
        }
        else if (other.CompareTag("Wall"))
        {
            Destroy(gameObject); // 撞到墙壁销毁
        }
    }
}