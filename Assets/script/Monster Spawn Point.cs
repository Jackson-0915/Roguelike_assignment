using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class MonsterSpawner : MonoBehaviour
{
    [Header("Monster Settings")]
    public GameObject monsterPrefab;
    public int initialSpawnPoints = 5;
    public int maxSpawnPoints = 50;
    public int maxMonsters = 500;

    [Header("Spawn Timing")]
    public float initialSpawnInterval = 30f;
    public float minSpawnInterval = 5f;
    public float intervalDecreaseStep = 5f;
    public float intervalDecreaseTime = 300f;
    public int spawnPointIncreaseStep = 5;
    public float firstSpawnDelay = 5f;

    [Header("Spawn Range")]
    public Transform playerTransform;
    public Camera playerCamera;
    public float minDistanceFromPlayer = 15f;
    public float maxDistanceFromPlayer = 20f;
    [Range(0f, 180f)]
    public float forbidForwardAngle = 60f;

    private float currentSpawnInterval;
    private int currentSpawnPoints;
    private float timer;
    private float difficultyTimer;
    private List<GameObject> activeMonsters = new List<GameObject>();

    void Start()
    {
        if (playerTransform == null) playerTransform = Camera.main.transform.root;
        if (playerCamera == null) playerCamera = Camera.main;

        currentSpawnInterval = initialSpawnInterval;
        currentSpawnPoints = initialSpawnPoints;
        timer = firstSpawnDelay;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        difficultyTimer += Time.deltaTime;

        activeMonsters.RemoveAll(m => m == null);
        if (activeMonsters.Count >= maxMonsters) return;

        if (timer <= 0f)
        {
            SpawnMonsters();
            timer = currentSpawnInterval;
        }

        if (difficultyTimer >= intervalDecreaseTime)
        {
            IncreaseDifficulty();
            difficultyTimer = 0f;
        }
    }

    void SpawnMonsters()
    {
        int spawned = 0;
        for (int i = 0; i < currentSpawnPoints; i++)
        {
            if (activeMonsters.Count >= maxMonsters) break;

            Vector3 pos = GetValidSpawnPosition_NoFront();
            if (pos != Vector3.zero)
            {
                GameObject monster = Instantiate(monsterPrefab, pos, Quaternion.identity);

                var move = monster.GetComponent<MonsterMovement>();
                if (move) move.target = playerTransform;

                var agent = monster.GetComponent<NavMeshAgent>();
                if (agent) agent.Warp(pos);

                activeMonsters.Add(monster);
                spawned++;
            }
        }
        Debug.Log($"[MonsterSpawner] 本波生成 {spawned} 只 | 场上总数 {activeMonsters.Count}");
    }

    /// <summary>
    /// </summary>
    Vector3 GetValidSpawnPosition_NoFront()
    {
        Vector3 playerPos = playerTransform.position;
        Vector3 forward = playerCamera.transform.forward;
        forward.y = 0f;
        forward.Normalize();

        int attempts = 0;
        const int maxAttempts = 40;

        while (attempts < maxAttempts)
        {
            Vector2 circle = Random.insideUnitCircle.normalized;
            float distance = Random.Range(minDistanceFromPlayer, maxDistanceFromPlayer);
            Vector3 direction = new Vector3(circle.x, 0, circle.y);
            Vector3 candidate = playerPos + direction * distance;
            candidate.y += 10f;

            Vector3 toCandidate = (candidate - playerPos).normalized;
            toCandidate.y = 0f;
            float dot = Vector3.Dot(forward, toCandidate);

            float forbidCos = Mathf.Cos(forbidForwardAngle * 0.5f * Mathf.Deg2Rad);
            if (dot > forbidCos)
            {
                attempts++;
                continue;
            }

            if (Physics.Raycast(candidate, Vector3.down, out RaycastHit hit, 30f))
            {
                Vector3 groundPos = hit.point + Vector3.up * 0.5f;
                if (NavMesh.SamplePosition(groundPos, out NavMeshHit navHit, 2f, NavMesh.AllAreas))
                {
                    return navHit.position;
                }
            }
            attempts++;
        }

        Vector3 backDir = -forward * Random.Range(15f, 20f);
        if (NavMesh.SamplePosition(playerPos + backDir, out NavMeshHit backHit, 10f, NavMesh.AllAreas))
            return backHit.position;

        return playerPos + Vector3.up * 5f;
    }

    void IncreaseDifficulty()
    {
        currentSpawnInterval = Mathf.Max(minSpawnInterval, currentSpawnInterval - intervalDecreaseStep);
        currentSpawnPoints = Mathf.Min(maxSpawnPoints, currentSpawnPoints + spawnPointIncreaseStep);
        Debug.Log($"[MonsterSpawner] 难度提升 → 间隔 {currentSpawnInterval:F1}s | 每波 {currentSpawnPoints} 只");
    }

    void OnDrawGizmosSelected()
    {
        if (playerCamera == null) return;
        Vector3 pos = playerTransform.position;
        Gizmos.color = new Color(1, 0, 0, 0.2f);
        float angle = forbidForwardAngle;
        int segments = 20;
        float step = angle / segments;
        Vector3 prev = Vector3.zero;
        for (int i = 0; i <= segments; i++)
        {
            float a = -angle / 2 + i * step;
            Vector3 dir = Quaternion.Euler(0, a, 0) * playerCamera.transform.forward * maxDistanceFromPlayer;
            Vector3 point = pos + dir;
            if (i > 0) Gizmos.DrawLine(pos + prev, point);
            prev = dir;
        }
    }
}