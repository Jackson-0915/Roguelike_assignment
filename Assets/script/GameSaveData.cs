using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MonsterData
{
    public string type;
    public Vector3 position;
    public float yaw;
    public float health;
    public float maxHealth;
    public float remainingAttackDelay;
}

[System.Serializable]
public class GameSaveData
{
    public int version;
    public float playerHealth;
    public float playerMaxHealth;
    public float remainingProtection;
    public float remainingFireDelay;
    public Vector3 playerPosition;
    public float playerYaw;
    public float survivalTime;
    public float nextWaveDelay;
    public int coins;
    public int kills, earned, weatherSeed, lampMode;
    public int[] upgradeLevels;
    public List<MonsterData> monsters = new List<MonsterData>();
    // Legacy saves store positions only, each worth one pickup.
    public List<int> droppedCoinValues = new List<int>();
    public List<Vector3> droppedCoins = new List<Vector3>();
}
