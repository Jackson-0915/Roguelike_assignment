using UnityEngine;
using UnityEngine.AI;

// 定義敵人種類：近戰 或 遠程
public enum EnemyType
{
    Melee,  // 近戰 (拳頭/刀)
    Ranged  // 遠程 (槍/弓)
}

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class MonsterMovement : MonoBehaviour
{
    [Header("敵人種類設定")]
    public EnemyType enemyType = EnemyType.Melee; 

    [Header("目標設定")]
    public Transform player;
    public Transform gunTip;       

    [Header("通用數值")]
    public float moveSpeed = 3.5f;
    public float chaseRange = 30f;       
    public float attackRange = 2f;       
    public float attackCooldown = 1.5f;  
    public int damage = 10;

    [Header("特效 (遠程專用)")]
    public GameObject bulletPrefab; 
    public ParticleSystem muzzleFlash;
    public GameObject impactEffect;

    [Header("玩家手感設定")]
    public float turnSmoothTime = 0.1f;

    private NavMeshAgent agent;
    private Animator animator;
    private float nextAttackTime = 0f;
    private float turnSmoothVelocity;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        if (animator.runtimeAnimatorController == null)
        {
            Animator childAnimator = GetComponentInChildren<Animator>();
            foreach (Animator candidate in GetComponentsInChildren<Animator>())
            {
                if (candidate.runtimeAnimatorController == null) continue;
                childAnimator = candidate;
                break;
            }
            animator = childAnimator;
        }
        if (animator != null) animator.applyRootMotion = false;
        if (player == null || !player.gameObject.scene.IsValid())
        {
            PlayerHealth target = FindObjectOfType<PlayerHealth>();
            if (target != null) player = target.transform;
        }


        agent.speed = moveSpeed;
        agent.updateRotation = false; 
        agent.updatePosition = true;

        if (enemyType == EnemyType.Melee)
        {
            
            agent.stoppingDistance = 1.5f;
        }
        else
        {
            agent.stoppingDistance = attackRange - 1.0f;
        }
    }

    void Update()
    {
        if (player == null || !agent.isOnNavMesh || GameManager.IsGameplayBlocked) return;

        float distance = Vector3.Distance(transform.position, player.position);


        if (distance <= attackRange)
        {
            HandleAttackState();
        }
        else if (distance <= chaseRange)
        {
            HandleChaseState();
        }
        else
        {
            HandleIdleState();
        }
    }


    void SetRunning(bool running)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetBool("IsRunning", running);
    }

    void HandleChaseState()
    {
        agent.isStopped = false;
        agent.SetDestination(player.position);
        SetRunning(agent.velocity.sqrMagnitude > 0.01f);

        if (agent.velocity.magnitude > 0.1f)
        {
            Vector3 direction = agent.steeringTarget - transform.position;
            RotateSmoothly(direction);
        }
    }

    void HandleAttackState()
    {
        agent.isStopped = true;
        SetRunning(false);

        Vector3 dirToPlayer = player.position - transform.position;
        dirToPlayer.y = 0;
        RotateSmoothly(dirToPlayer);

        if (Time.time >= nextAttackTime)
        {
            if (enemyType == EnemyType.Melee)
            {
                PerformMeleeAttack();
            }
            else
            {
                PerformRangedAttack();
            }

            nextAttackTime = Time.time + attackCooldown;
        }
    }

    void HandleIdleState()
    {
        agent.isStopped = true;
        SetRunning(false);
    }

   
    void PerformMeleeAttack()
    {
        if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger("Attack");

       
        float dist = Vector3.Distance(transform.position, player.position);
        if (dist <= attackRange)
        {
            DealDamageToPlayer(); 
        }
    }

    void PerformRangedAttack()
    {
        if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger("Shoot");

        if (muzzleFlash != null) muzzleFlash.Play();

        if (bulletPrefab != null && gunTip != null)
        {
            
            Vector3 targetPoint = player.position + Vector3.up * 1.5f;
            Vector3 aimDir = (targetPoint - gunTip.position).normalized;

            
            GameObject bullet = Instantiate(bulletPrefab, gunTip.position, Quaternion.LookRotation(aimDir));

            
            MonsterBullet bulletScript = bullet.GetComponent<MonsterBullet>();
            if (bulletScript != null)
            {
                bulletScript.damage = damage;
            }
        }
        else
        {
            Debug.LogError("empty");
        }
    }

    void DealDamageToPlayer()
    {
        var ph = player.GetComponent<PlayerHealth>();
        if (ph != null)
        {
            ph.TakeDamage(damage);
        }
        Debug.Log(enemyType + " hit player");
    }

    void RotateSmoothly(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.01f) return;
        float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);
        transform.rotation = Quaternion.Euler(0f, angle, 0f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRange);

        Gizmos.color = enemyType == EnemyType.Melee ? Color.red : Color.cyan;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}