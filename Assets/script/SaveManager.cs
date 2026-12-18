using System;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    private const int SaveVersion = 1;
    public MonsterSpawner spawner;
    public UpgradeManager upgrades;
    public timer survivalTimer;
    public GameObject droppedCoinPrefab;

    private string notice;
    private float noticeUntil;

    void Notify(string message)
    {
        notice = message;
        noticeUntil = Time.unscaledTime + 3f;
    }

    void OnGUI()
    {
        if (Time.unscaledTime >= noticeUntil) return;
        GUI.Box(new Rect((Screen.width - 320f) / 2f, Screen.height * 0.8f, 320f, 36f), notice);
    }

#if UNITY_EDITOR
    internal static string TestPath;
    static string SavePath => TestPath ?? DefaultPath;
#else
    static string SavePath => DefaultPath;
#endif
    static string DefaultPath => Path.Combine(Application.persistentDataPath, "FullGameSave.json");
    public static bool HasSave => File.Exists(SavePath);

    void Start()
    {
        bool loadOnStart = PlayerPrefs.GetInt("IsLoadingGame") == 1;
        PlayerPrefs.DeleteKey("IsLoadingGame");
        if (loadOnStart) LoadGame();
    }

    void Update()
    {
        if (GameManager.IsGameplayBlocked) return;
        if (Input.GetKeyDown(KeyCode.F9)) LoadGame();
        else if (Input.GetKeyDown(KeyCode.F5)) SaveGame();
    }

    bool HasSceneReferences()
    {
        return spawner != null && spawner.monsterPrefabs != null &&
            upgrades != null && upgrades.playerMovement != null && upgrades.playerHealth != null &&
            upgrades.weaponSystem != null && upgrades.weaponSystem.weaponLibrary != null &&
            upgrades.weaponSystem.weaponLibrary.Length > 0 && survivalTimer != null &&
            droppedCoinPrefab != null && UICoinsAmount.Instance != null;
    }

    public void SaveGame()
    {
        if (GameManager.IsGameplayBlocked) return;
        if (!HasSceneReferences())
        {
            Notify("Save failed. Game data unavailable.");
            return;
        }

        PlayerHealth player = upgrades.playerHealth;
        GameSaveData data = new GameSaveData
        {
            version = SaveVersion,
            playerHealth = player.currentHealth,
            playerMaxHealth = player.maxHealth,
            remainingProtection = player.RemainingProtection,
            remainingFireDelay = upgrades.weaponSystem.RemainingFireDelay,
            playerPosition = player.transform.position,
            playerYaw = player.transform.eulerAngles.y,
            survivalTime = survivalTimer.currentSurvivalTime,
            nextWaveDelay = spawner.SecondsUntilNextWave,
            coins = UICoinsAmount.Instance.GetCurrentCoins(),
            kills = GameManager.Kills,
            earned = GameManager.Earned,
            weatherSeed = WorldCycle.Current != null ? WorldCycle.Current.Seed : 0,
            lampMode = WorldCycle.Current != null ? WorldCycle.Current.LampMode : 0,
            upgradeLevels = upgrades.GetUpgradeLevels()
        };

        if (Construction.Current != null) Construction.Current.Save(data);
        foreach (MonsterHealth monster in FindObjectsOfType<MonsterHealth>())
        {
            if (monster.IsDead) continue;
            string name = monster.gameObject.name;
            const string cloneSuffix = "(Clone)";
            if (name.EndsWith(cloneSuffix, StringComparison.Ordinal))
                name = name.Substring(0, name.Length - cloneSuffix.Length);

            data.monsters.Add(new MonsterData
            {
                type = name,
                position = monster.transform.position,
                yaw = monster.transform.eulerAngles.y,
                health = monster.currentHealth,
                maxHealth = monster.MaxHealth,
                remainingAttackDelay = monster.GetComponent<MonsterMovement>().RemainingAttackDelay
            });
        }

        foreach (CoinPickUp coin in FindObjectsOfType<CoinPickUp>())
        {
            if (coin.Collected) continue;
            data.droppedCoins.Add(coin.transform.position);
            data.droppedCoinValues.Add(coin.Value);
        }

        if (!IsValid(data))
        {
            Notify("Save failed. Invalid game state.");
            Debug.LogWarning("The current game state could not be saved.", this);
            return;
        }

        try
        {
            string temporaryPath = SavePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(data));
            if (HasSave) File.Replace(temporaryPath, SavePath, null);
            else File.Move(temporaryPath, SavePath);
            Notify("Game saved.");
            Debug.Log("Game saved.", this);
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Notify("Save failed. Could not write file.");
            Debug.LogWarning($"Could not save the game: {exception.Message}", this);
        }
    }

    public void LoadGame()
    {
        if (GameManager.IsGameplayBlocked) return;
        if (!HasSceneReferences() || !HasSave)
        {
            Notify(HasSave ? "Load failed. Game data unavailable." : "No saved game found.");
            return;
        }

        GameSaveData data;
        try
        {
            data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(SavePath));
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                                         exception is ArgumentException)
        {
            Notify("Load failed. Could not read file.");
            Debug.LogWarning($"Could not read the save: {exception.Message}", this);
            return;
        }

        if (!IsValid(data))
        {
            Notify("Load failed. Invalid or incompatible save.");
            Debug.LogWarning("The save is invalid or uses an unsupported version.", this);
            return;
        }

        if (data.version == SaveVersion && Construction.Current != null) Construction.Current.Restore(data);
        var forest = FindObjectOfType<TreeCollision>();
        if (forest != null)
            data.playerPosition = forest.ClearSavedPosition(data.playerPosition, 0f, 0.5f);

        if (data.version == SaveVersion)
        {
            survivalTimer.RestoreTime(data.survivalTime);
            GameManager.RestoreStats(data.kills, data.earned);
            if (WorldCycle.Current != null)
                WorldCycle.Current.Restore(data.weatherSeed, data.lampMode);
            spawner.RestoreWave(data.survivalTime, data.nextWaveDelay);
            UICoinsAmount.Instance.SetCoins(data.coins);
            upgrades.RestoreUpgradeLevels(data.upgradeLevels);
            ClearObjects(FindObjectsOfType<MonsterHealth>());
            ClearObjects(FindObjectsOfType<CoinPickUp>());
            foreach (var bullet in FindObjectsOfType<Bullet>()) ProjectilePool.Release(bullet.gameObject);
            foreach (var bullet in FindObjectsOfType<MonsterBullet>()) ProjectilePool.Release(bullet.gameObject);
            upgrades.weaponSystem.RestoreCooldown(data.remainingFireDelay);

            foreach (MonsterData monster in data.monsters)
            {
                Vector3 spawnPosition = forest != null
                    ? forest.ClearSavedPosition(monster.position, 1f, 0.8f) : monster.position;
                MonsterHealth restored = spawner.Spawn(FindPrefab(monster.type), spawnPosition,
                    Quaternion.Euler(0f, monster.yaw, 0f));
                restored.RestoreHealth(monster.maxHealth, monster.health);
                restored.GetComponent<MonsterMovement>().RemainingAttackDelay = monster.remainingAttackDelay;
            }

            for (int i = 0; i < data.droppedCoins.Count; i++)
            {
                int value = data.droppedCoinValues == null || data.droppedCoinValues.Count == 0
                    ? CoinPickUp.BaseValue : data.droppedCoinValues[i];
                CoinPickUp.Drop(droppedCoinPrefab, data.droppedCoins[i], value);
            }
        }

        float yaw = data.version == 0 ? upgrades.playerMovement.transform.eulerAngles.y : data.playerYaw;
        upgrades.playerMovement.RestorePosition(data.playerPosition, yaw);
        upgrades.playerHealth.RestoreHealth(data.playerMaxHealth, data.playerHealth,
            data.version == 0 ? 0f : data.remainingProtection);
        CombatFeedback.Current?.ClearFeedback();
        Notify("Game loaded.");
        Debug.Log("Game loaded.", this);
    }

    bool IsValid(GameSaveData data)
    {
        if (data == null || !IsPositionValid(data.playerPosition) ||
            !IsNonNegative(data.playerHealth) || data.playerHealth == 0f ||
            !IsNonNegative(data.playerMaxHealth) || data.playerHealth > data.playerMaxHealth)
            return false;

        // The original save only recorded the player's position and health.
        if (data.version == 0) return true;

        if (data.version != SaveVersion || data.coins < 0 ||
            (Construction.Current != null && !Construction.Current.IsValid(data)) ||
            data.kills < 0 || data.earned < 0 || data.lampMode < 0 || data.lampMode > 2 ||
            !IsNonNegative(data.remainingProtection) || !IsNonNegative(data.remainingFireDelay) ||
            !IsFinite(data.playerYaw) || !IsNonNegative(data.survivalTime) || !IsNonNegative(data.nextWaveDelay) ||
            data.upgradeLevels == null || data.upgradeLevels.Length != 5 ||
            data.monsters == null || data.droppedCoins == null)
            return false;

        foreach (MonsterData monster in data.monsters)
        {
            if (monster == null || !MonsterSpawner.IsEnemyPrefab(FindPrefab(monster.type)) ||
                !IsPositionValid(monster.position) || !IsFinite(monster.yaw) ||
                !IsNonNegative(monster.remainingAttackDelay) ||
                !IsNonNegative(monster.health) || monster.health == 0f ||
                !IsNonNegative(monster.maxHealth) || monster.health > monster.maxHealth)
                return false;
        }

        if (data.droppedCoinValues != null && data.droppedCoinValues.Count != 0)
        {
            if (data.droppedCoinValues.Count != data.droppedCoins.Count) return false;
            long total = data.coins;
            foreach (int value in data.droppedCoinValues)
            {
                total += value;
                if (value <= 0 || total > int.MaxValue) return false;
            }
        }
        return data.droppedCoins.TrueForAll(IsPositionValid);
    }

    GameObject FindPrefab(string type) =>
        Array.Find(spawner.monsterPrefabs, prefab => prefab != null && prefab.name == type);

    static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    static bool IsNonNegative(float value) => IsFinite(value) && value >= 0f;
    static bool IsPositionValid(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

    static void ClearObjects<T>(T[] objects) where T : Component
    {
        foreach (T component in objects)
        {
            component.gameObject.SetActive(false);
            Destroy(component.gameObject);
        }
    }
}
