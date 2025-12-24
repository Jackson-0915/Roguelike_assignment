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
        // 撞到敌人或墙壁时销毁（这里可以扩展伤害逻辑）
        if (other.CompareTag("Enemy") || other.CompareTag("Wall"))
        {
            // 在这里处理伤害逻辑
            Destroy(gameObject);
        }
    }
}