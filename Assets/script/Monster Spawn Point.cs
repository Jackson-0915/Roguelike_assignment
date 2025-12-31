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

    void Start()
    {
        // 游戏开始第 5 秒出第一只怪
        nextSpawnTime = 5f;
    }

    void Update()
    {
        if (player == null || monsterPrefabs == null || monsterPrefabs.Length == 0) return;

        gameTimer += Time.deltaTime;

        // --- 核心逻辑 1：调整生成间隔 ---
        // 每 2 分钟 (120s) 降 1 秒，最低 3 秒
        int intervalStage = Mathf.FloorToInt(gameTimer / 120f);
        spawnInterval = Mathf.Max(3f, 10f - intervalStage);

        // --- 核心逻辑 2：调整每波数量 ---
        // 每 5 分钟 (300s) 增加一个怪物量
        // 使用 Mathf.Min(6, ...) 确保最大数量不超过 6
        amountPerWave = Mathf.Min(6, 1 + Mathf.FloorToInt(gameTimer / 300f));

        // --- 执行生成计时 ---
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

        Vector2 randomPoint = Random.insideUnitCircle.normalized;
        float randomDist = Random.Range(minSpawnRadius, maxSpawnRadius);
        Vector3 spawnPos = player.position + new Vector3(randomPoint.x, 0, randomPoint.y) * randomDist;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(spawnPos, out hit, 10f, NavMesh.AllAreas))
        {
            GameObject newMonster = Instantiate(selectedMonster, hit.position, Quaternion.identity);
            MonsterMovement aiScript = newMonster.GetComponent<MonsterMovement>();

            if (aiScript != null)
            {
                aiScript.player = this.player;
            }
        }
    }
}