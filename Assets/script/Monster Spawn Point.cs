using UnityEngine;
using UnityEngine.AI;

public class MonsterSpawner : MonoBehaviour
{
    [Header("引用设置")]
    public GameObject[] monsterPrefabs;
    public Transform player;

    [Header("生成区域设置")]
    public float minSpawnRadius = 15f;
    public float maxSpawnRadius = 25f;

    [Header("动态难度监控")]
    public float spawnInterval = 10f;
    public int amountPerWave = 1;

    private float nextSpawnTime;
    private float gameTimer;

    public float SecondsUntilNextWave => Mathf.Max(0f, nextSpawnTime - gameTimer);

    void Awake()
    {
        nextSpawnTime = 5f;
    }

    public void RestoreWave(float elapsed, float delay)
    {
        gameTimer = elapsed;
        nextSpawnTime = elapsed + delay;
    }

    public MonsterHealth Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        GameObject monster = Instantiate(prefab, position, rotation);
        monster.GetComponent<MonsterMovement>().player = player;
        return monster.GetComponent<MonsterHealth>();
    }

    public static bool IsEnemyPrefab(GameObject prefab)
    {
        return prefab != null && prefab.TryGetComponent<MonsterMovement>(out _) &&
            prefab.TryGetComponent<MonsterHealth>(out _);
    }

    void Update()
    {
        if (GameManager.IsGameplayBlocked || player == null || monsterPrefabs == null || monsterPrefabs.Length == 0) return;

        gameTimer += Time.deltaTime;

        
        int intervalStage = Mathf.FloorToInt(gameTimer / 120f);
        spawnInterval = Mathf.Max(4f, 10f - intervalStage);

        
        amountPerWave = Mathf.Min(6, 1 + Mathf.FloorToInt(gameTimer / 300f));

        if (gameTimer >= nextSpawnTime)
        {
            SpawnWave();
            nextSpawnTime = gameTimer + spawnInterval;
        }
    }

    void SpawnWave()
    {
        for (int i = 0; i < amountPerWave; i++)
        {
            SpawnMonster();
        }
    }

    void SpawnMonster()
    {
        int randomIndex = Random.Range(0, monsterPrefabs.Length);
        GameObject selectedMonster = monsterPrefabs[randomIndex];

        if (!IsEnemyPrefab(selectedMonster))
        {
            Debug.LogWarning("Enemy prefabs need MonsterMovement and MonsterHealth on their root.", this);
            return;
        }

        float radius = maxSpawnRadius;
        MonsterMovement movement = selectedMonster.GetComponent<MonsterMovement>();
        float chaseDistance = Mathf.Max(0f, movement.chaseRange - 0.5f);
        radius = Mathf.Min(radius, chaseDistance);
        Vector2 direction = Random.insideUnitCircle.normalized;
        float distance = Random.Range(Mathf.Min(minSpawnRadius, radius), radius);
        Vector3 spawnPosition = player.position + new Vector3(direction.x, 0, direction.y) * distance;

        if (NavMesh.SamplePosition(spawnPosition, out NavMeshHit hit, 10f, NavMesh.AllAreas) &&
            Vector3.Distance(player.position, hit.position) <= movement.chaseRange)
        {
            Spawn(selectedMonster, hit.position, Quaternion.identity);
        }
    }
}
