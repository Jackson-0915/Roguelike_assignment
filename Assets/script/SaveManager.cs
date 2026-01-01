using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq; // 為了使用 Find

public class SaveManager : MonoBehaviour
{
    [Header("怪物資料庫 (方案 B)")]
    [Tooltip("請把 Assets/Character 底下的所有怪物 Prefab 拖進來")]
    public GameObject[] monsterPrefabs;

    private string filePath;

    void Awake()
    {
        // 設定存檔路徑
        filePath = Application.persistentDataPath + "/FullGameSave.json";
    }

    // --- 執行存檔 ---
    public void SaveGame()
    {
        GameSaveData data = new GameSaveData();

        // 1. 儲存玩家資訊
        PlayerHealth ph = FindObjectOfType<PlayerHealth>();
        if (ph != null)
        {
            data.playerHealth = ph.currentHealth;
            data.playerMaxHealth = ph.maxHealth;
            data.playerPosition = ph.transform.position;
        }

        // 2. 儲存金幣 (使用我們更新過的 UICoinsAmount)
        //if (UICoinsAmount.Instance != null)
       // {
        //    data.coins = UICoinsAmount.Instance.GetCurrentCoins();
        //}

        // 3. 儲存升級與武器階級
        //UpgradeManager um = FindObjectOfType<UpgradeManager>();
        //if (um != null)
        //{
       //     data.upgradeLevels = um.GetUpgradeLevels();
       // }

        // 4. 儲存所有怪物資訊
       // MonsterHealth[] allMonsters = FindObjectsOfType<MonsterHealth>();
       // foreach (MonsterHealth m in allMonsters)
        //{
           // MonsterData mData = new MonsterData();
            // 移除名字後面的 (Clone) 字樣，以便讀檔時比對 Prefab 名字
            //mData.type = m.gameObject.name.Replace("(Clone)", "").Trim();
           // mData.position = m.transform.position;
           // mData.health = m.currentHealth;
           // data.monsters.Add(mData);
       // }

        // 寫入檔案
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(filePath, json);
        Debug.Log("<color=green>存檔成功！</color> 位置：" + filePath);
    }

    // --- 執行讀檔 ---
    public void LoadGame()
    {
        if (!File.Exists(filePath))
        {
            Debug.LogWarning("找不到存檔檔案！");
            return;
        }

        string json = File.ReadAllText(filePath);
        GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);

        // 1. 還原玩家與金幣
        PlayerHealth ph = FindObjectOfType<PlayerHealth>();
        if (ph != null)
        {
            ph.maxHealth = data.playerMaxHealth;
            ph.currentHealth = data.playerHealth;
            ph.transform.position = data.playerPosition;
            ph.SendMessage("UpdateUI", SendMessageOptions.DontRequireReceiver);
        }

        //if (UICoinsAmount.Instance != null)
       // {
       //     UICoinsAmount.Instance.SetCoins(data.coins);
        //}

        // 2. 還原升級等級與武器模型
        //UpgradeManager um = FindObjectOfType<UpgradeManager>();
       // if (um != null && data.upgradeLevels != null)
        //{
        //    um.LoadUpgradeLevels(data.upgradeLevels);
        //}
    
        // 3. 還原怪物 (先清空再生成)
        MonsterHealth[] existingMonsters = FindObjectsOfType<MonsterHealth>();
        foreach (var m in existingMonsters) Destroy(m.gameObject);

        foreach (MonsterData mData in data.monsters)
        {
            // 從我們手動拖入的陣列中尋找名字相同的 Prefab
            GameObject prefab = System.Array.Find(monsterPrefabs, p => p.name == mData.type);

            if (prefab != null)
            {
                GameObject newMonster = Instantiate(prefab, mData.position, Quaternion.identity);
                MonsterHealth mh = newMonster.GetComponent<MonsterHealth>();
                if (mh != null)
                {
                    mh.currentHealth = mData.health;
                    // 更新怪物的頭頂血條
                    mh.SendMessage("UpdateHealthUI", SendMessageOptions.DontRequireReceiver);
                }
            }
            else
            {
                Debug.LogError("讀檔錯誤：在 Monster Prefabs 清單中找不到名為 " + mData.type + " 的物件！");
            }
        }
        Debug.Log("<color=cyan>讀檔完成！</color>");
    }

    // 測試用快捷鍵
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F5)) SaveGame(); // 按 F5 存檔
        if (Input.GetKeyDown(KeyCode.F9)) LoadGame(); // 按 F9 讀檔
    }
}