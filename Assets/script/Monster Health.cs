using UnityEngine;

public class MonsterHealth : MonoBehaviour
{
    [Header("掉落物設定")]
    public GameObject coinPrefab; // 這裡放你的金幣 Prefab
    public Vector3 dropOffset = new Vector3(0, 0.5f, 0); // 掉落高度修正(避免金幣卡在地板)

    public float maxHealth = 50f;
    private float currentHealth;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        Debug.Log(gameObject.name + " 剩余血量: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        Debug.Log("怪物已死亡！");
        // 1. 生成金幣
        if (coinPrefab != null)
        {
            // 在怪物的位置 + 高度修正 生成金幣
            Instantiate(coinPrefab, transform.position + dropOffset, Quaternion.identity);
        }
        else
        {
            Debug.LogWarning("你忘了把金幣 Prefab 拉進腳本裡了！");
        }

        // 2. 銷毀怪物自己
        Destroy(gameObject);
    }
}