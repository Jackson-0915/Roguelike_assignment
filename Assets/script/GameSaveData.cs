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
}

[System.Serializable]
public class GameSaveData
{
    public int version;
    public float playerHealth;
    public float playerMaxHealth;
    public Vector3 playerPosition;
    public float playerYaw;
    public float survivalTime;
    public float nextWaveDelay;
    public int coins;
    public int[] upgradeLevels;
    public List<MonsterData> monsters = new List<MonsterData>();
    public List<Vector3> droppedCoins = new List<Vector3>();
}
