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
    public EnemyType enemyType = EnemyType.Melee; // ★ 在 Inspector 這裡切換！

    [Header("目標設定")]
    public Transform player;
    public Transform gunTip;        // (遠程專用) 槍口位置，近戰可不填

    [Header("通用數值")]
    public float moveSpeed = 3.5f;
    public float chaseRange = 30f;       // 發現玩家的距離
    public float attackRange = 2f;       // 攻擊距離 (近戰設小，遠程設大)
    public float attackCooldown = 1.5f;  // 攻擊冷卻時間
    public int damage = 10;

    [Header("特效 (遠程專用)")]
    public GameObject bulletPrefab; //要發射的子彈 Prefab
    public ParticleSystem muzzleFlash;
    public GameObject impactEffect;

    [Header("玩家手感設定")]
    public float turnSmoothTime = 0.1f;

    // --- 內部變數 ---
    private NavMeshAgent agent;
    private Animator animator;
    private float nextAttackTime = 0f;
    private float turnSmoothVelocity;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        // 初始化 Agent
        agent.speed = moveSpeed;
        agent.updateRotation = false; // 手動控制旋轉
        agent.updatePosition = true;

        // ★ 關鍵差異 1：根據種類設定「停止距離」
        if (enemyType == EnemyType.Melee)
        {
            // 改成這樣：只要進入攻擊範圍就停，不要試圖再往前擠
            agent.stoppingDistance = 1.5f;
        }
        else
        {
            // 遠程：在射程邊緣就停 (例如 10.0)
            agent.stoppingDistance = attackRange - 1.0f;
        }
    }

    void Update()
    {
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);
        //Debug.Log("目前距離: " + distance + " / 攻擊範圍: " + attackRange);

        // --- 狀態機邏輯 (共用) ---

        // 1. 進入攻擊範圍 -> 攻擊
        if (distance <= attackRange)
        {
            HandleAttackState();
        }
        // 2. 超出攻擊但還在追逐範圍 -> 追逐
        else if (distance <= chaseRange)
        {
            HandleChaseState();
        }
        // 3. 太遠 -> 待機
        else
        {
            HandleIdleState();
        }
    }

    // --- 狀態處理 ---

    void HandleChaseState()
    {
        agent.isStopped = false;
        agent.SetDestination(player.position);
        animator.SetBool("IsRunning", true);

        // 移動時平滑轉身
        if (agent.velocity.magnitude > 0.1f)
        {
            Vector3 direction = agent.steeringTarget - transform.position;
            RotateSmoothly(direction);
        }
    }

    void HandleAttackState()
    {
        agent.isStopped = true;
        animator.SetBool("IsRunning", false);

        // 強制面向玩家 (瞄準)
        Vector3 dirToPlayer = player.position - transform.position;
        dirToPlayer.y = 0;
        RotateSmoothly(dirToPlayer);

        // 檢查冷卻
        if (Time.time >= nextAttackTime)
        {
            // ★ 關鍵差異 2：根據種類執行不同攻擊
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
        animator.SetBool("IsRunning", false);
    }

    // --- 攻擊行為 ---

    // A. 近戰攻擊 (揮拳/砍)
    void PerformMeleeAttack()
    {
        animator.SetTrigger("Attack");

        // --- 這裡有個小問題 ---
        // 你播放動畫的「瞬間」就造成傷害了
        // 玩家會覺得：「怪物的拳頭還沒揮出來，我就扣血了？」
        float dist = Vector3.Distance(transform.position, player.position);
        if (dist <= attackRange)
        {
            DealDamageToPlayer(); // 這行執行得太快了
        }
    }

    // B. 遠程攻擊 (射擊)
    void PerformRangedAttack()
    {
        animator.SetTrigger("Shoot");

        if (muzzleFlash != null) muzzleFlash.Play();

        // 檢查有沒有設定子彈和槍口
        if (bulletPrefab != null && gunTip != null)
        {
            // 1. 計算瞄準方向 (從槍口指像玩家身體中心)
            // 這裡加 Vector3.up 是瞄準胸口，不然容易打到腳或地板
            Vector3 targetPoint = player.position + Vector3.up * 1.5f;
            Vector3 aimDir = (targetPoint - gunTip.position).normalized;

            // 2. 生成子彈
            // 子彈的位置 = gunTip 的位置
            // 子彈的角度 = 面向玩家
            GameObject bullet = Instantiate(bulletPrefab, gunTip.position, Quaternion.LookRotation(aimDir));

            // 3. 把傷害數值傳給子彈 (這樣你在怪身上設多少傷害，子彈就是多少)
            MonsterBullet bulletScript = bullet.GetComponent<MonsterBullet>();
            if (bulletScript != null)
            {
                bulletScript.damage = damage;
            }
        }
        else
        {
            Debug.LogError("請設定 Bullet Prefab 和 Gun Tip！");
        }
    }

    // 共用的扣血功能
    void DealDamageToPlayer()
    {
        // 假設你的玩家腳本叫 PlayerHealth
        var ph = player.GetComponent<PlayerHealth>();
        if (ph != null)
        {
            ph.TakeDamage(damage);
        }
        Debug.Log(enemyType + " 攻擊擊中玩家！");
    }

    // --- 工具 ---
    void RotateSmoothly(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.01f) return;
        float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);
        transform.rotation = Quaternion.Euler(0f, angle, 0f);
    }

    void OnDrawGizmosSelected()
    {
        // 畫出追逐圈 (黃色)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRange);

        // 畫出攻擊圈 (根據類型變色)
        Gizmos.color = enemyType == EnemyType.Melee ? Color.red : Color.cyan;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}