using UnityEngine;

public class MonsterAttack : MonoBehaviour
{
    public float damage = 10f;
    public float attackRate = 1.5f; // 每 1.5 秒攻击一次
    public float attackRange = 2f;

    private float nextAttackTime = 0f;
    private PlayerHealth playerHealth;

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerHealth = player.GetComponent<PlayerHealth>();
    }

    void Update()
    {
        if (playerHealth == null || GameManager.IsGameplayBlocked) return;

        float distance = Vector3.Distance(transform.position, playerHealth.transform.position);

        if (distance <= attackRange && Time.time >= nextAttackTime &&
            !CombatPath.MeleeBlocked(transform.position + Vector3.up, playerHealth.transform.position))
        {
            playerHealth.TakeDamage(damage, transform.position - playerHealth.transform.position);
            nextAttackTime = Time.time + attackRate;
        }
    }
}
