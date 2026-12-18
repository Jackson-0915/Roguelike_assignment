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
    private float nextAttackTime;
    public float RemainingAttackDelay
    {
        get => Mathf.Max(0f, nextAttackTime - Time.time);
        set => nextAttackTime = Time.time + Mathf.Clamp(value, 0f, attackCooldown);
    }
    private float turnSmoothVelocity;
    private float nextPathUpdate;
    private float nextBreachCheck;
    SkinnedMeshRenderer body;
    Material full, simple;
    MeshRenderer weaponRenderer;
    Material weaponFull, weaponSimple;
    bool simplified;
    MonsterSpawner spawner;
    float nextDetailUpdate;

    public void SetupRendering(MonsterSpawner source)
    {
        spawner = source;
        body = GetComponentInChildren<SkinnedMeshRenderer>();
        if (body == null) return;
        full = body.sharedMaterial;
        simple = source.CrowdMaterial(full);
        if (enemyType == EnemyType.Ranged && gunTip != null)
        {
            weaponRenderer = gunTip.GetComponentInParent<MeshRenderer>();
            if (weaponRenderer != null)
            {
                weaponFull = weaponRenderer.sharedMaterial;
                weaponSimple = source.CrowdMaterial(weaponFull);
            }
        }
    }

    void SetDetail(float distance)
    {
        if (body == null || full == simple || Time.time < nextDetailUpdate) return;
        nextDetailUpdate = Time.time + .25f;
        int count = spawner.CrowdSize();
        bool useSimple = count >= 40 || count >= 24 && distance > (simplified ? 4f : 5f);
        if (useSimple == simplified) return;
        simplified = useSimple;
        body.sharedMaterial = simplified ? simple : full;
        body.quality = simplified ? SkinQuality.Bone2 : SkinQuality.Auto;
        body.shadowCastingMode = simplified ? UnityEngine.Rendering.ShadowCastingMode.Off :
            UnityEngine.Rendering.ShadowCastingMode.On;
        if (weaponRenderer != null)
        {
            weaponRenderer.sharedMaterial = simplified ? weaponSimple : weaponFull;
            weaponRenderer.shadowCastingMode = body.shadowCastingMode;
        }
    }
    private Vector3 lastDestination;
    private Vector3 previousPosition;
    private float lastStepTime;
    private CharacterController playerBody;
    private static readonly int RunningId = Animator.StringToHash("IsRunning");
    private static readonly int StrideId = Animator.StringToHash("StrideRate");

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
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        previousPosition = transform.position;
        lastStepTime = float.NegativeInfinity;
        if (player == null || !player.gameObject.scene.IsValid())
        {
            PlayerHealth target = FindObjectOfType<PlayerHealth>();
            if (target != null) player = target.transform;
        }


        if (player != null) playerBody = player.GetComponent<CharacterController>();
        agent.speed = moveSpeed;
        agent.updateRotation = false; 
        agent.updatePosition = true;

        // Update stops the agent when an attack is possible. Keep following
        // the path around corners even inside the nominal attack range.
        agent.stoppingDistance = 0.1f;
    }

    Vector3 TargetPoint => playerBody != null && playerBody.transform == player
        ? playerBody.bounds.center : player.position;

    bool CanAttack()
    {
        Vector3 chest = transform.position + Vector3.up;
        Vector3 target = TargetPoint;
        if (enemyType == EnemyType.Ranged && WorldCycle.Current != null &&
            Vector3.Distance(chest, target) > WorldCycle.Current.SightRange) return false;
        if (enemyType == EnemyType.Melee) return !CombatPath.MeleeBlocked(chest, target);
        if (CombatPath.Blocked(chest, target)) return false;
        return (gunTip != null &&
            !CombatPath.Blocked(chest, gunTip.position) && !CombatPath.Blocked(gunTip.position, target));
    }

    void Update()
    {
        Vector3 step = transform.position - previousPosition;
        previousPosition = transform.position;
        if (player == null || !agent.isOnNavMesh || GameManager.IsGameplayBlocked || Time.deltaTime <= 0f) return;
        step.y = 0f;
        float speed = step.magnitude / Time.deltaTime;
        // Navigation can push a stopped agent aside. Animate the displacement
        // even when the AI is at the attack boundary or avoiding another agent.
        bool stepping = speed > 0.04f;
        if (stepping) lastStepTime = Time.time;
        bool moving = stepping || (!agent.isStopped && Time.time - lastStepTime < 0.08f);
        SetRunning(moving, speed);

        float distance = Vector3.Distance(transform.position, player.position);
        SetDetail(distance);


        if (distance <= chaseRange && Time.time >= nextBreachCheck)
        {
            if (TryBreach()) return;
            nextBreachCheck = Time.time + .09f;
        }
        if (distance <= attackRange && CanAttack())
        {
            HandleAttackState(stepping);
        }
        else if (distance <= chaseRange)
        {
            HandleChaseState(stepping ? step / Time.deltaTime : agent.velocity);
        }
        else
        {
            HandleIdleState();
        }
    }


    internal bool TryBreach()
    {
        if (GameManager.IsGameplayBlocked || Construction.Current == null ||
            Construction.Current.Pieces.Count == 0) return false;
        Vector3 chest = transform.position + Vector3.up;
        Vector3 delta = TargetPoint - chest;
        float reach = enemyType == EnemyType.Melee ? attackRange : Mathf.Min(attackRange,
            WorldCycle.Current == null ? attackRange : WorldCycle.Current.SightRange);
        var cover = CombatPath.FirstCover(chest, chest + Vector3.ClampMagnitude(delta, reach));
        if (cover == null && enemyType == EnemyType.Melee)
        {
            var waist = chest - Vector3.up * .55f;
            cover = CombatPath.FirstCover(waist, waist + Vector3.ClampMagnitude(delta, reach));
        }
        if (cover == null || !cover.TryGetComponent<BuildPiece>(out var wall)) return false;
        if (!agent.isStopped) agent.isStopped = true;
        SetRunning(false, 0);
        delta.y = 0;
        RotateSmoothly(delta);
        if (Time.time < nextAttackTime || Vector3.Dot(transform.forward, delta.normalized) < .75f) return true;
        if (enemyType == EnemyType.Melee)
        {
            if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger("Attack");
            wall.Damage(damage);
        }
        else if (gunTip != null && !CombatPath.Blocked(chest, gunTip.position))
            PerformRangedAttack();
        else return false;
        nextAttackTime = Time.time + attackCooldown;
        return true;
    }

    // Ground contact speed of the chase clip at 1x on the Insurgent avatar.
    const float StrideSpeed = 4.38f;

    void SetRunning(bool moving, float speed)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool(RunningId, moving);
            if (moving && speed > 0.04f)
                animator.SetFloat(StrideId, Mathf.Clamp(speed / StrideSpeed, 0.12f, 2f));
        }
    }

    void HandleChaseState(Vector3 velocity)
    {
        bool resume = agent.isStopped;
        if (resume) agent.isStopped = false;
        Vector3 target = player.position;
        // Reuse the current path until the target moves or navigation changes.
        if (resume || (!agent.pathPending && Time.time >= nextPathUpdate &&
            (!agent.hasPath || agent.isPathStale || (target - lastDestination).sqrMagnitude > 0.04f)))
        {
            if (agent.SetDestination(target)) lastDestination = target;
            nextPathUpdate = Time.time + 0.12f;
        }
        RotateSmoothly(velocity);
    }

    void HandleAttackState(bool stepping)
    {
        if (!agent.isStopped) agent.isStopped = true;

        Vector3 dirToPlayer = player.position - transform.position;
        dirToPlayer.y = 0;
        RotateSmoothly(dirToPlayer);

        if (!stepping && Time.time >= nextAttackTime && CanAttack())
        {
            if (enemyType == EnemyType.Melee)
            {
                // Keep turning without spending the cooldown on a sideways swing.
                var health = player.GetComponent<PlayerHealth>();
                if (health == null || !health.WithinMeleeStrike(transform.position + Vector3.up,
                    transform.forward, attackRange)) return;
                if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger("Attack");
                health.TakeDamage(damage, transform.position - health.transform.position);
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
        if (!agent.isStopped) agent.isStopped = true;
    }

   
    void PerformRangedAttack()
    {
        if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger("Shoot");

        if (muzzleFlash != null) muzzleFlash.Play();

        if (bulletPrefab != null && gunTip != null)
        {
            
            Vector3 targetPoint = TargetPoint;
            Vector3 aimDir = (targetPoint - gunTip.position).normalized;

            
            GameObject bullet = ProjectilePool.Spawn(bulletPrefab, gunTip.position, Quaternion.LookRotation(aimDir));

            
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
