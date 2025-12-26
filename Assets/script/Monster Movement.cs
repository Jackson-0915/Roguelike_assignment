using UnityEngine;
using UnityEngine.AI;

// 只保留 NavMeshAgent 的依赖
[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement : MonoBehaviour
{
    public Transform target;
    public float chaseRange = 50f;

    [Header("Movement Settings")]
    public float moveSpeed = 3f;
    public float turnSpeed = 300f;
    public float acceleration = 20f;
    public float stopDistance = 2f;

    private NavMeshAgent agent;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        // 强制应用参数
        agent.speed = moveSpeed;
        agent.angularSpeed = turnSpeed;
        agent.acceleration = acceleration;
        agent.stoppingDistance = stopDistance;
    }

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }
    }

    void Update()
    {
        if (target == null || agent == null) return;

        // 如果怪物不在网格上，打印红色报错并跳过
        if (!agent.isOnNavMesh)
        {
            Debug.LogError(gameObject.name + " 不在 NavMesh 网格上！请把它往地面试着挪一挪。");
            return;
        }

        float distance = Vector3.Distance(transform.position, target.position);

        if (distance <= chaseRange)
        {
            agent.isStopped = false;
            agent.SetDestination(target.position);
        }
        else
        {
            agent.isStopped = true;
        }
    }
}