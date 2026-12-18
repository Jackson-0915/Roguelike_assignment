using System.Collections.Generic;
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

    [Min(1)] public int maxActiveEnemies = 64;
    private readonly List<MonsterHealth> spawned = new List<MonsterHealth>();
    public IReadOnlyList<MonsterHealth> Enemies => spawned;
    public int ActiveCount { get; private set; }
    float countedAt = -1;

    public int CrowdSize()
    {
        if (Time.time < countedAt + .25f) return ActiveCount;
        countedAt = Time.time;
        ActiveCount = 0;
        foreach (var enemy in spawned)
            if (enemy != null && enemy.isActiveAndEnabled && !enemy.IsDead) ActiveCount++;
        return ActiveCount;
    }
    readonly Dictionary<Material, Material> crowdMaterials = new Dictionary<Material, Material>();
    Shader crowdShader;

    void OnDestroy()
    {
        foreach (var material in crowdMaterials.Values) Destroy(material);
    }

    internal Material CrowdMaterial(Material source)
    {
        if (source == null || crowdShader == null || !crowdShader.isSupported) return source;
        if (!crowdMaterials.TryGetValue(source, out var material))
        {
            material = new Material(crowdShader) { mainTexture = source.mainTexture, color = source.color };
            crowdMaterials.Add(source, material);
        }
        return material;
    }
    private float nextSpawnTime;
    private float gameTimer;

    public float SecondsUntilNextWave => Mathf.Max(0f, nextSpawnTime - gameTimer);

    void Awake()
    {
        crowdShader = Resources.Load<Shader>("Crowd");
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
        var health = monster.GetComponent<MonsterHealth>();
        monster.GetComponent<MonsterMovement>().SetupRendering(this);
        spawned.Add(health);
        return health;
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
        // Retire distant stragglers outside every chase radius. Never award loot for this.
        float retireDistance = Mathf.Max(90f, maxSpawnRadius * 2f);
        for (int i = spawned.Count - 1; i >= 0; i--)
        {
            MonsterHealth enemy = spawned[i];
            if (enemy != null && enemy.isActiveAndEnabled && !enemy.IsDead)
            {
                if ((enemy.transform.position - player.position).sqrMagnitude < retireDistance * retireDistance)
                    continue;
                Destroy(enemy.gameObject);
            }
            spawned.RemoveAt(i);
        }

        for (int i = 0; i < amountPerWave && spawned.Count < maxActiveEnemies; i++)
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
        for (int attempt = 0; attempt < 5; attempt++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            float distance = Random.Range(Mathf.Min(minSpawnRadius, radius), radius);
            Vector3 candidate = player.position + new Vector3(direction.x, 0, direction.y) * distance;
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 4f, NavMesh.AllAreas)) continue;
            float actualDistance = Vector3.Distance(player.position, hit.position);
            if (actualDistance > movement.chaseRange || actualDistance < radius * 0.65f) continue;
            if (Physics.CheckCapsule(hit.position + Vector3.up * 0.6f, hit.position + Vector3.up * 1.8f,
                0.4f, Physics.AllLayers, QueryTriggerInteraction.Ignore)) continue;
            Spawn(selectedMonster, hit.position, Quaternion.identity);
            return;
        }
    }
}
