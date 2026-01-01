using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MonsterData
{
    public string type;        // 記錄 Prefab 的名字
    public Vector3 position;   // 座標
    public float health;       // 殘餘血量
}

[System.Serializable]
public class GameSaveData
{
    // 玩家與金幣
    public float playerHealth;
    public float playerMaxHealth;
    public int coins;
    public Vector3 playerPosition;

    // 升級系統等級 (速度, 血量, 攻擊, 射速, 武器階級)
    public int[] upgradeLevels;

    // 怪物列表
    public List<MonsterData> monsters = new List<MonsterData>();
}