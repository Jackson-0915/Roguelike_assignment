#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Linq;
using System.IO;

public class RunChecks : MonoBehaviour
{
    public static void Launch()
    {
        if (!Application.isBatchMode) throw new System.InvalidOperationException("Run in batch mode only.");
        EditorSceneManager.OpenScene("Assets/MainMenu.unity");
        SessionState.SetBool("RunChecks", true);
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod]
    static void Init()
    {
        if (!SessionState.GetBool("RunChecks", false)) return;
        SessionState.EraseBool("RunChecks");
        SaveManager.TestPath = Path.GetFullPath("Library/CheckSave.json");
        DontDestroyOnLoad(new GameObject().AddComponent<RunChecks>().gameObject);
    }

    IEnumerator Start()
    {
        var test = Run();
        while (true)
        {
            try { if (!test.MoveNext()) break; }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); yield break; }
            yield return test.Current;
        }
        Debug.Log("CHECKS PASSED");
        EditorApplication.Exit(0);
    }

    void Check(bool ok, string name)
    {
        if (!ok) throw new System.Exception("FAILED " + name);
        Debug.Log("PASS " + name);
    }

    static void CaptureGrip(Transform player, Transform grip, int index)
    {
        var camera = new GameObject("Grip check").AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = 0.68f;
        Vector3 center = grip.position + player.forward * 0.28f;
        camera.transform.position = center - player.right * 2 + Vector3.up * 0.45f + player.forward * 0.35f;
        camera.transform.LookAt(center);
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(480, 360, 24);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var texture = new Texture2D(480, 360, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, 480, 360), 0, 0);
        File.WriteAllBytes($"Library/Grip{index}.png", texture.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        Destroy(texture);
        Destroy(camera.gameObject);
    }

    IEnumerator CheckTrees(SaveManager save)
    {
        // Wait for the first NavMesh carving update.
        yield return null;
        yield return null;
        var forest = FindObjectOfType<TreeCollision>();
        var trees = forest.GetComponentsInChildren<CapsuleCollider>();
        var placed = forest.placedTrees.GetComponentsInChildren<CapsuleCollider>();
        Check(trees.Length == 199 && placed.Length == 40, "all level trees");
        Check(trees.Concat(placed).All(c => c.enabled && !c.isTrigger &&
            c.GetComponent<NavMeshObstacle>().carving), "solid trunks with navigation");
        var controller = save.upgrades.playerMovement.GetComponent<CharacterController>();
        Vector3 original = controller.transform.position;
        var movement = save.upgrades.playerMovement;
        var projectile = Instantiate(save.upgrades.weaponSystem.bulletPrefab).GetComponent<BoxCollider>();
        int tested = 0, inside = 0;
        foreach (var tree in trees)
        {
            var center = tree.bounds.center;
            center.y = original.y;
            if (NavMesh.SamplePosition(center, out var nearest, 3f, NavMesh.AllAreas) &&
                Vector2.Distance(new Vector2(center.x, center.z), new Vector2(nearest.position.x, nearest.position.z)) < tree.radius)
                inside++;
            if (tested >= 10 || Vector3.Distance(center, original) > 65f) continue;
            Vector3 from = center - Vector3.forward * 2;
            Vector3 to = center + Vector3.forward * 2;
            if (!NavMesh.SamplePosition(from, out var start, 2f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(to, out var end, 2f, NavMesh.AllAreas)) continue;
            from.y = start.position.y + 1f;
            if (Physics.CheckSphere(from, 0.6f, Physics.AllLayers, QueryTriggerInteraction.Ignore)) continue;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete) continue;
            if (tested == 0)
            {
                movement.RestorePosition(center, 0);
                save.SaveGame();
                save.LoadGame();
                Vector3 recovered = controller.transform.position;
                Check(!tree.bounds.Contains(recovered) && Vector3.Distance(recovered, center) < 3.1f,
                    "recover old save inside trunk");
            }
            movement.RestorePosition(from, 0);
            for (int i = 0; i < 40; i++) controller.Move(Vector3.forward * 0.1f);
            Check(controller.transform.position.z < center.z, "player blocked by tree");
            projectile.transform.SetPositionAndRotation(from, Quaternion.identity);
            Check(CombatPath.Sweep<MonsterHealth>(projectile, 4) == tree, "projectile blocked by tree");
            Check(CombatPath.Blocked(from, to) && NavMesh.Raycast(start.position, end.position, out _, NavMesh.AllAreas),
                "tree blocks sight and forces detour");
            tested++;
        }
        Debug.Log($"TRUNKS tested={tested} walkable centers={inside}");
        Check(tested == 10 && inside == 0, "tree coverage");
        int approaches = 0, reached = 0, direct = 0, longFrames = 0;
        foreach (var tree in trees.Concat(placed))
        {
            Vector3 center = tree.bounds.center;
            center.y = tree.transform.position.y + 1;
            bool accessible = false;
            foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
            {
                Vector3 forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Vector3 from = center - forward * 2;
                CheckTrunkRay(tree, from, forward);
                // Also exercise trees beyond the walkable navigation surface.
                movement.RestorePosition(from, yaw);
                for (int step = 0; step < 6; step++)
                {
                    controller.Move(forward * 0.45f);
                    Vector3 offset = controller.transform.position - center;
                    offset.y = 0;
                    if (offset.magnitude < tree.bounds.extents.x)
                        throw new System.Exception($"Direct trunk penetration at {center} yaw {yaw}");
                }
                direct++;
                // Keep the player itself out of the spawn clearance query.
                movement.RestorePosition(original + Vector3.up * 100, 0);
                if (!NavMesh.SamplePosition(from, out var floor, 1.6f, NavMesh.AllAreas)) continue;
                from.y = floor.position.y + 1.05f;
                if (Physics.CheckSphere(from, 0.55f, Physics.AllLayers, QueryTriggerInteraction.Ignore)) continue;
                movement.RestorePosition(from, yaw);
                accessible = true;
                approaches++;
                if (yaw == 90 || yaw == 270)
                {
                    longFrames++;
                    for (int frame = 0; frame < 2; frame++)
                    {
                        movement.MoveCharacter(Vector2.up, 12f, 0.2f);
                        Vector3 offset = movement.transform.position - center;
                        offset.y = 0;
                        if (offset.magnitude < tree.bounds.extents.x + controller.radius - 0.12f ||
                            (Vector3.Dot(offset, forward) > 0f && Mathf.Abs(offset.z) < 0.2f))
                            throw new System.Exception($"Long frame crossed trunk at {center} from {from}");
                    }
                    movement.RestorePosition(from, yaw);
                }
                for (int frame = 0; frame < 12; frame++)
                {
                    movement.MoveCharacter(Vector2.up, movement.runSpeed, 0.05f);
                    Vector3 delta = movement.transform.position - center;
                    delta.y = 0;
                    if (delta.magnitude < tree.bounds.extents.x + controller.radius - 0.12f)
                        throw new System.Exception($"Trunk penetration at {center} from {from} yaw {yaw} player {movement.transform.position}");
                }
            }
            if (accessible) reached++;
        }
        Check(direct == 956, $"four-way controller approaches {direct}");
        Check(longFrames > 200, $"long-frame sprint approaches {longFrames}");
        Check(reached >= 190, $"trunk rushes {approaches} across {reached} reachable trees");
        Destroy(projectile.gameObject);
        movement.RestorePosition(original, 0);
        yield return null;
    }

    void CheckEconomy(UpgradeManager upgrades)
    {
        var wallet = UICoinsAmount.Instance;
        var gun = upgrades.weaponSystem;
        int[] startingLevels = upgrades.GetUpgradeLevels();
        int startingCoins = wallet.GetCurrentCoins();
        int total = 0;
        for (int tier = 0; tier < gun.weaponLibrary.Length - 1; tier++)
        {
            var current = gun.weaponLibrary[tier];
            int price = current.statCost * 10 + current.evolutionCost;
            total += price;
            wallet.SetCoins(price - 1);
            upgrades.UpgradeWeapon();
            Check(upgrades.GetUpgradeLevels()[4] == tier && wallet.GetCurrentCoins() == price - 1,
                "locked evolution " + tier);
            for (int i = 0; i < 5; i++)
            {
                upgrades.UpgradeAttack();
                upgrades.UpgradeFireRate();
            }
            float damage = gun.damage, interval = gun.fireRate;
            upgrades.RestoreUpgradeLevels(upgrades.GetUpgradeLevels());
            Check(gun.damage == damage && Mathf.Approximately(gun.fireRate, interval) &&
                Mathf.Approximately(interval, current.baseFireRate * 0.8f), "restored stats " + tier);
            upgrades.UpgradeWeapon();
            Check(upgrades.GetUpgradeLevels()[4] == tier &&
                wallet.GetCurrentCoins() == current.evolutionCost - 1, "short by one " + tier);
            wallet.AddCoin(1);
            upgrades.UpgradeWeapon();
            Check(upgrades.GetUpgradeLevels().SequenceEqual(new[] {0, 0, 0, 0, tier + 1}) &&
                wallet.GetCurrentCoins() == 0 && gun.weaponLibrary[tier + 1].model.activeSelf,
                "exact purchase " + tier);
        }
        Check(total == 4280 && gun.weaponLibrary.Last().weaponName == "AK47", "AK47 full cost");
        Check(upgrades.weaponTxt.text.Contains("MAX TIER"), "last tier label");
        upgrades.RestoreUpgradeLevels(startingLevels);
        wallet.SetCoins(startingCoins);
    }

    static void CheckTrunkRay(Collider tree, Vector3 from, Vector3 direction)
    {
        if (!tree.Raycast(new Ray(from, direction), out _, 2f))
            throw new System.Exception($"Missing trunk at {tree.transform.position}");
    }

    IEnumerator CheckCoinPiles(SaveManager save)
    {
        Check(save.droppedCoinPrefab.GetComponentsInChildren<Collider>().All(c => c.isTrigger) &&
            save.droppedCoinPrefab.GetComponentsInChildren<Rigidbody>().Length == 1, "pickup has no solid mesh");
        var movement = save.upgrades.playerMovement;
        var original = movement.transform.position;
        var at = Vector3.up * 500;
        int balance = UICoinsAmount.Instance.GetCurrentCoins();
        var divider = GameObject.CreatePrimitive(PrimitiveType.Cube);
        divider.transform.position = at + Vector3.forward * 0.5f;
        divider.transform.localScale = new Vector3(4, 4, 0.05f);
        Physics.SyncTransforms();
        for (int i = 0; i < 100; i++)
            CoinPickUp.Drop(save.droppedCoinPrefab, at + Vector3.right * (i % 4 * 0.1f));
        CoinPickUp.Drop(save.droppedCoinPrefab, at + Vector3.forward);
        var piles = FindObjectsOfType<CoinPickUp>();
        Check(piles.Length == 2 && piles.Sum(x => x.Value) == 505, "pile total and wall separation");
        save.SaveGame();
        save.LoadGame();
        piles = FindObjectsOfType<CoinPickUp>();
        Check(piles.Length == 2 && piles.Sum(x => x.Value) == 505, "pile values after reload");
        string oldJson = JsonUtility.ToJson(new LegacyDropFixture
        {
            playerPosition = original,
            playerMaxHealth = save.upgrades.playerHealth.maxHealth,
            playerHealth = save.upgrades.playerHealth.currentHealth,
            coins = balance,
            droppedCoins = new[]{at,at}
        });
        divider.SetActive(false);
        Destroy(divider);
        movement.RestorePosition(at, 0);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Check(UICoinsAmount.Instance.GetCurrentCoins() == balance + 505, "collect full value once");
        File.WriteAllText(SaveManager.TestPath, oldJson);
        save.LoadGame();
        Check(FindObjectsOfType<CoinPickUp>().Sum(x => x.Value) == 10, "legacy save pickup values");
        var hp = save.upgrades.playerHealth;
        hp.TakeDamage(10);
        hp.TakeDamage(10);
        Check(hp.currentHealth == hp.maxHealth - 10, "overlapping damage protection");
        movement.RestorePosition(at, 0);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        movement.RestorePosition(original, 0);
        Check(UICoinsAmount.Instance.GetCurrentCoins() == balance + 10, "legacy coin pickup");
        Check(hp.currentHealth == hp.maxHealth - 2, "merged coin healing");
        hp.Heal(10);
        Check(hp.currentHealth == hp.maxHealth, "healing cap");
        UICoinsAmount.Instance.SetCoins(balance);
        yield return null;
    }

    [System.Serializable]
    class LegacyDropFixture
    {
        public int version = 1;
        public Vector3 playerPosition;
        public float playerMaxHealth, playerHealth;
        public int coins;
        public float nextWaveDelay = 5;
        public int[] upgradeLevels = new int[5];
        public MonsterData[] monsters = new MonsterData[0];
        public Vector3[] droppedCoins;
    }

    IEnumerator CheckWaves(SaveManager save)
    {
        var spawner = save.spawner;
        spawner.enabled = false;
        int oldAmount = spawner.amountPerWave;
        spawner.amountPerWave = 6;
        Random.InitState(887);
        var wave = typeof(MonsterSpawner).GetMethod("SpawnWave",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        for (int i = 0; i < 15; i++)
        {
            wave.Invoke(spawner, null);
            Physics.SyncTransforms();
        }
        var crowd = FindObjectsOfType<MonsterHealth>();
        Check(crowd.Length == spawner.maxActiveEnemies, "wave cap");
        Check(crowd.All(m => m.GetComponent<NavMeshAgent>().isOnNavMesh), "spawn navigation");
        Transform player = spawner.player;
        Vector3 original = player.position;
        spawner.amountPerWave = 0;
        player.position = original + Vector3.right * 150;
        wave.Invoke(spawner, null);
        player.position = original;
        yield return null;
        Check(FindObjectsOfType<MonsterHealth>().Length == 0, "retire distant enemies");
        spawner.amountPerWave = oldAmount;
        spawner.enabled = true;
    }

    IEnumerator CheckChase(SaveManager save)
    {
        int previousRate = Time.captureFramerate;
        Time.captureFramerate = 60;
        save.spawner.enabled = false;
        Vector3 player = save.upgrades.playerMovement.transform.position;
        Check(NavMesh.SamplePosition(player + Vector3.forward * 12, out var spawn, 8f, NavMesh.AllAreas), "chase spawn");
        foreach (var prefab in save.spawner.monsterPrefabs)
        {
            var enemy = save.spawner.Spawn(prefab, spawn.position, Quaternion.identity);
            var ai = enemy.GetComponent<MonsterMovement>();
            ai.attackRange = 0.1f;
            ai.chaseRange = 50;
            var animator = enemy.GetComponent<Animator>();
            var foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            float min = 100, max = -100;
            Vector3 origin = enemy.transform.position;
            var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            float rightMin = 100, rightMax = -100;
            var stanceSpeeds = new System.Collections.Generic.List<float>();
            Vector3 previous = origin;
            Vector3 leftLocal = enemy.transform.InverseTransformPoint(foot.position);
            Vector3 rightLocal = enemy.transform.InverseTransformPoint(rightFoot.position);
            int frozen = 0, longestFreeze = 0;
            float last = 0;
            for (int frame = 0; frame < 120; frame++)
            {
                yield return null;
                Vector3 leftNow = enemy.transform.InverseTransformPoint(foot.position);
                Vector3 rightNow = enemy.transform.InverseTransformPoint(rightFoot.position);
                bool travelled = (enemy.transform.position - previous).sqrMagnitude > 0.0001f;
                bool stationaryFeet = (leftLocal - leftNow).sqrMagnitude + (rightLocal - rightNow).sqrMagnitude < 0.000001f;
                frozen = travelled && stationaryFeet ? frozen + 1 : 0;
                longestFreeze = Mathf.Max(longestFreeze, frozen);
                previous = enemy.transform.position;
                leftLocal = leftNow;
                rightLocal = rightNow;
                float z = Vector3.Dot(foot.position - enemy.transform.position, enemy.transform.forward);
                if (frame > 30)
                {
                    float rightZ = Vector3.Dot(rightFoot.position - enemy.transform.position, enemy.transform.forward);
                    rightMin = Mathf.Min(rightMin, rightZ);
                    rightMax = Mathf.Max(rightMax, rightZ);
                    if (z < last && foot.position.y < rightFoot.position.y)
                        stanceSpeeds.Add((last - z) / Time.deltaTime);
                    min = Mathf.Min(min, z);
                    max = Mathf.Max(max, z);
                }
                last = z;
            }
            float travel = Vector3.Distance(origin, enemy.transform.position);
            stanceSpeeds.Sort();
            float stance = stanceSpeeds.Count > 0 ? stanceSpeeds[stanceSpeeds.Count / 2] : 0;
            Debug.Log($"STRIDE {prefab.name} travel={travel:F2} left={max-min:F3} right={rightMax-rightMin:F3} stance={stance:F2}");
            Check(longestFreeze <= 2, prefab.name + " moving with frozen feet, longest frames " + longestFreeze);
            Check(Mathf.Abs(stance - ai.moveSpeed) < 0.6f, prefab.name + " stride speed");
            Check(travel > 3 && max - min > 0.35f && rightMax - rightMin > 0.35f, prefab.name + " chase steps");

            // Interrupt a full-body attack as soon as pursuit resumes.
            animator.SetBool("IsRunning", false);
            animator.SetTrigger(ai.enemyType == EnemyType.Melee ? "Attack" : "Shoot");
            for (int i = 0; i < 18; i++) animator.Update(1f / 60);
            Check(!animator.GetCurrentAnimatorStateInfo(0).IsName("Chase"), prefab.name + " attack");
            animator.SetBool("IsRunning", true);
            for (int i = 0; i < 8; i++) animator.Update(1f / 60);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Chase"), prefab.name + " resume chase");
            // Let the AI itself stop and restart, without writing animator parameters.
            ai.chaseRange = 0;
            int brakingFrames = 0, missedSteps = 0;
            for (int i = 0; i < 45; i++)
            {
                Vector3 oldPos = enemy.transform.position;
                yield return null;
                Vector3 delta = enemy.transform.position - oldPos;
                delta.y = 0;
                if (delta.magnitude / Time.deltaTime < 0.1f) continue;
                brakingFrames++;
                if (!animator.GetBool("IsRunning")) missedSteps++;
            }
            Check(brakingFrames > 0 && missedSteps == 0, prefab.name + " steps through braking frames " + brakingFrames);
            Check(!animator.GetBool("IsRunning"), prefab.name + " stops on idle");
            ai.chaseRange = 50;
            for (int i = 0; i < 20; i++) yield return null;
            Check(animator.GetBool("IsRunning") && animator.GetCurrentAnimatorStateInfo(0).IsName("Chase"),
                prefab.name + " AI resumes steps");
            Destroy(enemy.gameObject);
            yield return null;
        }
        save.spawner.enabled = true;
        Time.captureFramerate = previousRate;
    }

    IEnumerator Run()
    {
        yield return null;
        FindObjectOfType<MainMenuController>().StartNewGame();
        yield return null;
        yield return null;
        var save = FindObjectOfType<SaveManager>();
        var trees = CheckTrees(save);
        while (trees.MoveNext()) yield return trees.Current;
        var piles = CheckCoinPiles(save);
        while (piles.MoveNext()) yield return piles.Current;
        CheckEconomy(save.upgrades);
        var waves = CheckWaves(save);
        while (waves.MoveNext()) yield return waves.Current;
        var chase = CheckChase(save);
        while (chase.MoveNext()) yield return chase.Current;
        var u = save.upgrades;
        var w = u.weaponSystem;
        var a = u.playerMovement.soldierAnimator;
        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var left = a.GetComponentsInChildren<Transform>().First(t => t.name == "Bip001 L Hand");
        Check(a.isHuman && w.weaponLibrary.Length == 10, "Soldier and weapon library");
        for (int i = 0; i < 10; i++)
        {
            w.SwitchWeaponModel(i);
            a.Update(0.1f);
            yield return null;
            var grip = w.firePoint.parent.parent;
            Check(w.weaponLibrary.Count(x => x.model.activeSelf) == 1 && w.firePoint.IsChildOf(w.weaponLibrary[i].model.transform)
                && grip.name == "Right Hand Weapon Grip", "mount " + i);
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-captureGrips") >= 0)
                CaptureGrip(w.transform, grip, i);
            Vector3 wrist = w.weaponLibrary[i].leftWristOffset;
            if (wrist != Vector3.zero)
            {
                Check(Vector3.Distance(left.position, grip.TransformPoint(wrist)) < 0.03f,
                    "support hand " + w.weaponLibrary[i].weaponName);
            }
        }
        w.SwitchWeaponModel(0);
        UICoinsAmount.Instance.SetCoins(10000);
        for (int i=0;i<5;i++) { u.UpgradeAttack(); u.UpgradeFireRate(); }
        u.UpgradeWeapon();
        u.UpgradeSpeed();
        u.UpgradeHealth();
        u.UpgradeAttack();
        u.playerHealth.TakeDamage(13);
        int coins = UICoinsAmount.Instance.GetCurrentCoins();
        float hp = u.playerHealth.currentHealth, damage = w.damage;
        var pos = w.transform.position + Vector3.right * 0.6f;
        u.playerMovement.RestorePosition(pos, 45f);
        save.spawner.RestoreWave(30, 8);
        save.survivalTimer.RestoreTime(30);
        var enemy = save.spawner.Spawn(save.spawner.monsterPrefabs[0],pos + Vector3.forward*4,Quaternion.identity);
        enemy.RestoreHealth(55,41);
        var cooldown = typeof(MonsterMovement).GetField("nextAttackTime",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        cooldown.SetValue(enemy.GetComponent<MonsterMovement>(), Time.time + 1.1f);
        Instantiate(save.droppedCoinPrefab,pos+Vector3.right*4,Quaternion.identity);
        save.SaveGame();
        save.SaveGame();
        Check(SaveManager.HasSave, "save");
        UICoinsAmount.Instance.SetCoins(2);
        u.playerMovement.RestorePosition(pos + Vector3.left * 2, 0);
        save.LoadGame();
        Check(UICoinsAmount.Instance.GetCurrentCoins() == coins &&
            Vector3.Distance(pos, w.transform.position) < 0.01f &&
            Mathf.Abs(Mathf.DeltaAngle(45f, w.transform.eulerAngles.y)) < 0.01f, "quick load");
        var restoredEnemy = FindObjectsOfType<MonsterHealth>().First(m => m.currentHealth == 41);
        float delay = (float)cooldown.GetValue(restoredEnemy.GetComponent<MonsterMovement>()) - Time.time;
        Check(Mathf.Abs(delay - 1.1f) < 0.01f, "enemy cooldown survives load");
        FindObjectOfType<GameManager>().BackToMainMenu();
        yield return null;
        yield return null;
        FindObjectOfType<MainMenuController>().LoadSavedGame();
        yield return null;
        yield return null;
        save = FindObjectOfType<SaveManager>();
        u = save.upgrades;
        Check(u.GetUpgradeLevels().SequenceEqual(new[]{1,1,1,0,1}) && u.weaponSystem.damage == damage && u.weaponSystem.weaponLibrary[1].model.activeSelf, "evolution");
        Check(UICoinsAmount.Instance.GetCurrentCoins()==coins && u.playerHealth.currentHealth==hp && Vector3.Distance(pos,u.playerMovement.transform.position)<0.2f,"player");
        Check(FindObjectsOfType<MonsterHealth>().Any(m=>m.currentHealth==41) && FindObjectsOfType<CoinPickUp>().Length>0 && Mathf.Abs(save.survivalTimer.currentSurvivalTime-30)<1 && Mathf.Abs(save.spawner.SecondsUntilNextWave-8)<1,"world");
        File.WriteAllText(SaveManager.TestPath,"{bad");
        save.LoadGame();
        Check(UICoinsAmount.Instance.GetCurrentCoins()==coins,"invalid save");
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Vector3 start = Vector3.up*500;
        wall.transform.position = start+Vector3.forward;
        wall.transform.localScale = new Vector3(5,5,0.01f);
        var box = Instantiate(u.weaponSystem.bulletPrefab,start,Quaternion.identity).GetComponent<BoxCollider>();
        Physics.SyncTransforms();
        Check(CombatPath.Blocked(start,start+Vector3.forward*4),"blocked");
        Check(CombatPath.Sweep<MonsterHealth>(box,4)==wall.GetComponent<Collider>() && box.transform.position.z<1,"player sweep");
        box.transform.position=start;
        Check(CombatPath.Sweep<PlayerHealth>(box,2)==wall.GetComponent<Collider>(),"enemy sweep");
        wall.SetActive(false);
        Check(!CombatPath.Blocked(start,start+Vector3.forward*4),"clear");

        var ai = FindObjectOfType<MonsterMovement>();
        var canAttack = typeof(MonsterMovement).GetMethod("CanAttack",System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var move = u.playerMovement;
        ai.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
        ai.transform.position = start - Vector3.up;
        ai.player = move.transform;
        ai.gunTip = box.transform;
        box.transform.position = start + Vector3.forward*0.25f;
        move.RestorePosition(start+Vector3.forward*1.8f,0);
        foreach (EnemyType type in new[]{EnemyType.Melee, EnemyType.Ranged})
        {
            ai.enemyType = type;
            wall.SetActive(true);
            Physics.SyncTransforms();
            Check(!(bool)canAttack.Invoke(ai,null),"no attack "+type);
            wall.SetActive(false);
            Check((bool)canAttack.Invoke(ai,null),"can attack "+type);
        }
        box.transform.position = start + Vector3.right * 0.85f;
        Check(CombatPath.Sweep<PlayerHealth>(box, 4) == null, "enemy projectile misses pickup radius");
        box.transform.position = start;
        box.transform.position = start + Vector3.right * 0.48f;
        Check(CombatPath.Sweep<PlayerHealth>(box, 3) == null, "near miss inside movement capsule");
        box.transform.position = start;
        var bodyHit = CombatPath.Sweep<PlayerHealth>(box, 3);
        Check(bodyHit != null && bodyHit.isTrigger && u.playerHealth.CanBeHitByProjectile(bodyHit), "player body contact");
        Check(u.playerHealth.WithinMeleeStrike(start, Vector3.forward, 2f) &&
            !u.playerHealth.WithinMeleeStrike(start, Vector3.right, 2f), "melee requires facing player");
        var head = move.soldierAnimator.GetBoneTransform(HumanBodyBones.Head).GetComponent<SphereCollider>();
        box.transform.position = head.bounds.center - Vector3.forward * 2;
        Check(CombatPath.Sweep<PlayerHealth>(box, 3) == head, "animated head contact");
        var shot = new GameObject("Damage check").AddComponent<MonsterBullet>();
        var health = u.playerHealth;
        float beforeHit = health.currentHealth;
        health.RestoreHealth(health.maxHealth, beforeHit);
        shot.SendMessage("OnTriggerEnter", move.GetComponent<CharacterController>());
        shot.SendMessage("OnTriggerEnter", move.GetComponent<CapsuleCollider>());
        Check(health.currentHealth == beforeHit, "movement and pickup contacts cause no damage");
        shot.SendMessage("OnTriggerEnter", bodyHit);
        Check(health.currentHealth == beforeHit - shot.damage, "body contact damages player");
        health.RestoreHealth(health.maxHealth, beforeHit);
        move.RestorePosition(start + Vector3.forward * 5, 0);
        box.transform.position = start - Vector3.forward * 2;
        Physics.SyncTransforms();
        Check(CombatPath.Sweep<MonsterHealth>(box, 4).GetComponentInParent<MonsterHealth>() != null,
            "monster contact");
        ai.gameObject.SetActive(false);
        box.gameObject.SetActive(false);
        move.enabled = false;
        void Walk(Vector2 input, int frames)
        {
            for (int n = 0; n < frames; n++)
                move.MoveCharacter(input,6.6f,1f/60);
        }
        var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.transform.position = start - Vector3.up*1.5f;
        ramp.transform.localScale = new Vector3(30,1,30);
        Physics.SyncTransforms();
        foreach (var input in new[] {Vector2.up, Vector2.down, Vector2.left, Vector2.right})
        {
            move.RestorePosition(start, 90);
            Walk(input, 30);
            Vector3 expected = move.transform.TransformDirection(new Vector3(input.x, 0, input.y));
            Check(Vector3.Dot(move.transform.position - start, expected) > 1, "relative movement " + input);
        }
        move.RestorePosition(start, 0);
        Walk(Vector2.up, 20);
        move.transform.rotation = Quaternion.Euler(0, 90, 0);
        Vector3 beforeTurn = move.transform.position;
        Walk(Vector2.up, 1);
        Vector3 turnStep = move.transform.position - beforeTurn;
        Check(turnStep.x > 0.08f && Mathf.Abs(turnStep.z) < 0.001f, "held W follows turn");
        ramp.transform.rotation = Quaternion.Euler(-15,0,0);
        wall.SetActive(true);
        wall.transform.position = start+Vector3.forward*6+Vector3.up;
        wall.transform.localScale = new Vector3(30,8,0.3f);
        Physics.SyncTransforms();
        move.RestorePosition(start+Vector3.up*0.1f,0);
        Walk(Vector2.up,120);
        Check(Mathf.Abs(move.transform.position.x) < 0.1f, "no lateral drift");
        Check(move.transform.position.y>501 && move.transform.position.z<6 && move.transform.position.z>5,"slope and wall");
        Check(Mathf.Abs(move.soldierAnimator.GetFloat("InputZ")) < 0.1f,"wall idle");
        Walk(Vector2.right,60);
        Walk(Vector2.zero,20);
        Check(move.transform.position.x>4 && move.soldierAnimator.GetFloat("InputX")==0,"turn and stop");
    }
}
#endif
