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
        // 2. 從陣列中隨機挑選一種怪物
        int randomIndex = Random.Range(0, monsterPrefabs.Length);
        GameObject selectedMonster = monsterPrefabs[randomIndex];

        Vector2 randomPoint = Random.insideUnitCircle.normalized;
        float randomDist = Random.Range(minSpawnRadius, maxSpawnRadius);
        Vector3 spawnPos = player.position + new Vector3(randomPoint.x, 0, randomPoint.y) * randomDist;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(spawnPos, out hit, 10f, NavMesh.AllAreas))
        {
            // 3. 生成選中的怪物 (並暫存到變數 newMonster)
            GameObject newMonster = Instantiate(selectedMonster, hit.position, Quaternion.identity);

            // --- 新增這段：自動幫敵人設定目標 ---
            // 嘗試取得敵人身上的 AI 腳本 (假設你的腳本叫 EnemyAI)
            MonsterMovement aiScript = newMonster.GetComponent<MonsterMovement>();

            if (aiScript != null)
            {
                // 把 Spawner 記錄的 player 傳給敵人
                aiScript.player = this.player;
            }
            // ----------------------------------
        }
    }
}