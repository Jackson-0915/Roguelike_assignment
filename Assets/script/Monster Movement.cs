using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class EnemyMovement : MonoBehaviour
{
    [Header("目標設定")]
    public Transform player;

    [Header("數值設定")]
    public float moveSpeed = 4f;       // 移動速度
    public float chaseRange = 50f;     // 追逐範圍
    public float attackRange = 1.5f;   // 攻擊範圍
    public float attackCooldown = 1.5f;// 攻擊冷卻

    [Header("玩家手感設定 (Player Feel)")]
    public float turnSmoothTime = 0.1f; // 轉身平滑時間 (越小越快，0.1 像玩家)
    float turnSmoothVelocity;           // 轉身運算用的暫存變數

    // --- 內部組件 ---
    private NavMeshAgent agent;
    private Animator animator;
    private float lastAttackTime;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        // 設定 Agent 參數
        agent.speed = moveSpeed;
        agent.stoppingDistance = attackRange - 0.2f; // 稍微比攻擊距離近一點點
        agent.updateRotation = false; // 關閉內建旋轉 (關鍵！由我們手動控制)
        agent.updatePosition = true;  // 讓 Agent 帶動角色位移
    }

    void Update()
    {
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);

        // 1. 判斷狀態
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

    // --- 狀態處理 (像 PlayerController 一樣分開寫) ---

    void HandleChaseState()
    {
        agent.isStopped = false;
        agent.SetDestination(player.position);

        // A. 處理移動與動畫
        // 只有當 Agent 真的在移動時才播放跑步動畫
        bool isMoving = agent.velocity.magnitude > 0.1f;
        animator.SetBool("IsRunning", isMoving);

        // B. 處理轉身 (使用 Player 風格的平滑旋轉)
        if (isMoving)
        {
            // 取得導航要走的方向
            Vector3 direction = agent.steeringTarget - transform.position;
            RotateSmoothly(direction);
        }
    }

    void HandleAttackState()
    {
        // 强制停止 Agent 的位移计算
        agent.velocity = Vector3.zero;
        agent.isStopped = true;

        animator.SetBool("IsRunning", false);

        Vector3 directionToPlayer = player.position - transform.position;
        directionToPlayer.y = 0; // 确保不会因为玩家跳起来导致怪物仰头
        RotateSmoothly(directionToPlayer);

        if (Time.time >= lastAttackTime + attackCooldown)
        {
            PerformAttack();
        }
    }

    void HandleIdleState()
    {
        agent.isStopped = true;
        animator.SetBool("IsRunning", false);
        // 待機時不轉身，保持原地
    }

    // --- 核心功能 (Player Movement 的精髓) ---

    // 這是讓 AI 像玩家一樣轉身的關鍵函式
    void RotateSmoothly(Vector3 direction)
    {
        // 1. 算出目標角度 (Atan2 是計算方向角的標準數學)
        float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        // 2. 使用 SmoothDampAngle 做出有慣性的轉身
        float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);

        // 3. 套用旋轉
        transform.rotation = Quaternion.Euler(0f, angle, 0f);
    }

    void PerformAttack()
    {
        animator.SetTrigger("Attack");
        lastAttackTime = Time.time;
        // Debug.Log("Punch!");
    }

    // --- 除錯畫線 ---
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}