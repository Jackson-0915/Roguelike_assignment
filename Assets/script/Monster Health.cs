using UnityEngine;

public class MonsterHealth : MonoBehaviour
{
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
        // 在这里可以播放死亡特效或掉落肉鸽游戏的经验球
        Destroy(gameObject);
    }
}