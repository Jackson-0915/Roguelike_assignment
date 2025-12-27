//using UnityEngine;

//public class Bullet : MonoBehaviour
//{
//    public float speed = 20f;
//    public float lifeTime = 3f; // 3秒后自动销毁，防止子弹无限飞增加负担

//    void Start()
//    {
//        // 启动后自动销毁倒计时
//        Destroy(gameObject, lifeTime);
//    }

//    void Update()
//    {
//        // 每一帧向前飞行
//        transform.Translate(Vector3.forward * speed * Time.deltaTime);
//    }

//    void OnTriggerEnter(Collider other)
//    {
//        if (other.CompareTag("Enemy"))
//        {
//            // 尝试获取怪物血量脚本
//            MonsterHealth monster = other.GetComponent<MonsterHealth>();
//            if (monster != null)
//            {
//                monster.TakeDamage(10f); // 每一发子弹造成 10 点伤害
//            }
//            Destroy(gameObject); // 子弹撞到怪物后销毁
//        }
//        else if (other.CompareTag("Wall"))
//        {
//            Destroy(gameObject); // 撞到墙壁销毁
//        }
//    }
//}
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("子彈設定")]
    public float speed = 20f;
    public float lifeTime = 3f;
    public float damage = 10f; // 建議把傷害數值拉出來變變數，方便調整

    [Header("特效設定")]
    // 【新增 1】這裡用來放你的爆炸/擊中特效 Prefab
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
        // 情況 A：撞到敵人
        if (other.CompareTag("Enemy"))
        {
            MonsterHealth monster = other.GetComponent<MonsterHealth>();
            if (monster != null)
            {
                monster.TakeDamage(damage); // 使用上面的變數
            }

            // 【新增 2】呼叫生成特效的函式
            SpawnHitEffect();

            Destroy(gameObject); // 任務完成，銷毀子彈
        }
        // 情況 B：撞到牆壁 (或其他障礙物)
        else if (other.CompareTag("Wall") || other.CompareTag("Ground")) // 建議多加一個 Ground 地板
        {
            // 【新增 3】撞牆也要有特效
            SpawnHitEffect();

            Destroy(gameObject); // 撞到牆壁銷毀
        }
    }

    // 【新增 4】一個專門用來生成特效的小函式，避免程式碼重複
    void SpawnHitEffect()
    {
        // 先檢查你有沒有在 Inspector 裡放入特效，沒有就不執行，防止報錯
        if (hitEffectPrefab != null)
        {
            // 在子彈目前的位置 (transform.position)
            // 使用子彈目前的旋轉角度 (transform.rotation)
            // 生成特效 Prefab
            Instantiate(hitEffectPrefab, transform.position, transform.rotation);
        }
    }
}