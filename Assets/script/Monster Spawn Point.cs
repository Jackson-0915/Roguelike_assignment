using UnityEngine;
using UnityEngine.AI;

public class MonsterSpawner : MonoBehaviour
{
    [Header("引用设置")]
    // 1. 将原来的 GameObject 改为数组 []
    public GameObject[] monsterPrefabs;
    public Transform player;

    [Header("生成区域设置")]
    public float minSpawnRadius = 15f;
    public float maxSpawnRadius = 25f;
    public float spawnInterval = 3f;

    [Header("动态难度设置")]
    public int baseSpawnAmount = 1;
    public int amountIncrease = 5;
    public float difficultyStageTime = 60f;

    private float nextSpawnTime;
    private float gameTimer;
    private int currentStage = 0;

    void Update()
    {
        if (player == null || monsterPrefabs == null || monsterPrefabs.Length == 0) return;

        gameTimer += Time.deltaTime;

        int stage = Mathf.FloorToInt(gameTimer / difficultyStageTime);
        if (stage > currentStage)
        {
            currentStage = stage;
            Debug.Log($"难度增加！当前阶段: {currentStage}");
        }

        if (Time.time >= nextSpawnTime)
        {
            SpawnWave();
            nextSpawnTime = Time.time + spawnInterval;
        }
    }

    void SpawnWave()
    {
        int totalToSpawn = baseSpawnAmount + (currentStage * amountIncrease);

        for (int i = 0; i < totalToSpawn; i++)
        {
            SpawnMonster();
        }
    }

    void SpawnMonster()
    {
        // 2. 从数组中随机挑选一种怪物
        int randomIndex = Random.Range(0, monsterPrefabs.Length);
        GameObject selectedMonster = monsterPrefabs[randomIndex];

        Vector2 randomPoint = Random.insideUnitCircle.normalized;
        float randomDist = Random.Range(minSpawnRadius, maxSpawnRadius);
        Vector3 spawnPos = player.position + new Vector3(randomPoint.x, 0, randomPoint.y) * randomDist;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(spawnPos, out hit, 10f, NavMesh.AllAreas))
        {
            // 3. 生成选中的怪物
            Instantiate(selectedMonster, hit.position, Quaternion.identity);
        }
    }
}