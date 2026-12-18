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
            Check(upgrades.weaponTxt.text.Contains("Need $1 more"), "evolution shortfall " + tier);
            upgrades.UpgradeWeapon();
            Check(upgrades.GetUpgradeLevels()[4] == tier &&
                wallet.GetCurrentCoins() == current.evolutionCost - 1, "short by one " + tier);
            wallet.AddCoin(1);
            upgrades.SetMenuVisible(true, false);
            Check(upgrades.weaponTxt.text.Contains("Ready"), "affordable evolution " + tier);
            upgrades.SetMenuVisible(false, true);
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
        var feedback = CombatFeedback.Current;
        Check(feedback != null && !feedback.raycastTarget, "feedback overlay available");
        movement.enabled = false;
        movement.RestorePosition(at, 0);
        var hidden = Instantiate(save.droppedCoinPrefab, at + Vector3.forward, Quaternion.identity);
        var nearby = Instantiate(save.droppedCoinPrefab, at + Vector3.right * 3, Quaternion.identity);
        Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        Check(nearby != null && nearby.transform.position.x < 3, "coin moves toward player");
        for (int i = 0; i < 14; i++) yield return new WaitForFixedUpdate();
        Check(hidden != null && hidden.transform.position == at + Vector3.forward &&
            UICoinsAmount.Instance.GetCurrentCoins() == balance + 5 && feedback.PickupTotal == 5,
            "magnet collects once and wall blocks pickup");
        var receipt = feedback.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        yield return null;
        Check(receipt.enabled && receipt.text.Contains("+5 Coins") && !receipt.text.Contains("HP"),
            "full health does not show false healing");
        save.upgrades.gameManager.PauseGame();
        yield return null;
        Check(!receipt.enabled, "pause hides pickup feedback");
        save.upgrades.gameManager.ResumeGame();
        movement.enabled = false;
        yield return new WaitForSeconds(.9f);
        yield return null;
        Check(!receipt.enabled, "pickup feedback expires");
        hidden.SetActive(false);
        Destroy(hidden);
        movement.RestorePosition(original, 0);
        movement.enabled = true;
        UICoinsAmount.Instance.SetCoins(balance);
        Physics.SyncTransforms();
        for (int i = 0; i < 100; i++)
            CoinPickUp.Drop(save.droppedCoinPrefab, at + Vector3.right * (i % 4 * 0.1f));
        CoinPickUp.Drop(save.droppedCoinPrefab, at + Vector3.forward);
        var piles = FindObjectsOfType<CoinPickUp>();
        Check(piles.Length == 2 && piles.Sum(x => x.Value) == 505, "pile total and wall separation");
        save.SaveGame();
        save.LoadGame();
        piles = FindObjectsOfType<CoinPickUp>();
        Check(feedback.PickupTotal == 0, "load clears feedback");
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
        Check(feedback.PickupTotal == 10, "merged receipt");
        Check(receipt.text.Contains("+8 HP"), "receipt shows actual recovery");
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

    static void CaptureWorld(string name)
    {
        if (!System.Environment.GetCommandLineArgs().Contains("-captureWorld")) return;
        var camera = Camera.main;
        var previous = RenderTexture.active;
        var original = camera.targetTexture;
        var target = RenderTexture.GetTemporary(960, 540, 24);
        var texture = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            File.WriteAllBytes($"Library/World-{name}.png", texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = original;
            RenderTexture.ReleaseTemporary(target);
            Destroy(texture);
        }
    }

    IEnumerator CheckWorld(SaveManager save)
    {
        var cycle = WorldCycle.Current;
        var game = save.upgrades.gameManager;
        var clock = save.survivalTimer;
        int seed = cycle.Seed;
        float start = clock.currentSurvivalTime;
        void At(float seconds)
        {
            clock.RestoreTime(seconds);
            cycle.Refresh();
        }
        cycle.Restore(0, 0);
        At(0);
        float noon = RenderSettings.sun.intensity;
        CaptureWorld("Day");
        Check(!cycle.Lamp.enabled && cycle.Conditions == WorldCycle.Weather.Clear, "day starts clear");
        At(90);
        Check(cycle.Rain.isPlaying && cycle.Rain.emission.rateOverTime.constant > 0, "rain emission");
        At(165);
        CaptureWorld("Fog");
        Check(cycle.Conditions == WorldCycle.Weather.Fog && cycle.SightRange < 7 &&
            RenderSettings.fogEndDistance < 40 && cycle.Lamp.enabled, "fog visibility and automatic lamp");
        At(220);
        Check(RenderSettings.sun.intensity < noon * .5f && RenderSettings.sun.intensity > noon * .33f &&
            cycle.Lamp.enabled, "night lighting preserves visibility");
        cycle.SetLamp(2);
        CaptureWorld("Night");
        cycle.SetLamp(1);
        CaptureWorld("Light");
        cycle.SetLamp(2);
        Check(!cycle.Lamp.enabled, "manual light off");
        At(250);
        if (System.Environment.GetCommandLineArgs().Contains("-captureWorld"))
        {
            cycle.Rain.Simulate(.65f);
            cycle.Rain.Play();
            CaptureWorld("Storm");
        }
        Check(cycle.Conditions == WorldCycle.Weather.Storm && cycle.Rain.isPlaying, "storm");
        game.PauseGame();
        cycle.SetLamp(1);
        yield return null;
        Check(clock.currentSurvivalTime == 250 && !cycle.Lamp.enabled, "pause freezes clock and light controls");
        game.ResumeGame();
        cycle.SetLamp(0);
        At(310);
        Check(!cycle.Lamp.enabled && Mathf.Approximately(RenderSettings.sun.intensity, noon), "next sunrise");
        At(start);
        cycle.Restore(seed, 0);
        var shot = save.upgrades.weaponSystem.bulletPrefab;
        var enemyShot = save.spawner.monsterPrefabs.Select(p => p.GetComponent<MonsterMovement>())
            .First(a => a.enemyType == EnemyType.Ranged).bulletPrefab;
        Vector3 origin = Vector3.up * 450;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = origin + Vector3.forward * 5;
        foreach (var prefab in new[] { shot, enemyShot })
        {
            var first = ProjectilePool.Spawn(prefab, origin, Quaternion.identity);
            first.SendMessage("OnTriggerEnter", wall.GetComponent<Collider>());
            Check(!first.activeSelf, "round returned on impact " + prefab.name);
            var reuse = ProjectilePool.Spawn(prefab, origin + Vector3.right, Quaternion.identity);
            Check(first == reuse && reuse.activeSelf && reuse.transform.position == origin + Vector3.right,
                "pool reuses round " + prefab.name);
            reuse.SendMessage("OnTriggerEnter", wall.GetComponent<Collider>());
            Check(!reuse.activeSelf, "reused projectile can hit again " + prefab.name);
        }
        Destroy(wall);
        Check(save.upgrades.Preview().Contains("MK22") && save.upgrades.Preview().Contains("85 DMG"),
            "next weapon shows base stats");
        var expired = ProjectilePool.Spawn(shot, origin, Quaternion.identity);
        var projectile = expired.GetComponent<Bullet>();
        float lifetime = projectile.lifeTime;
        projectile.lifeTime = .001f;
        ProjectilePool.Release(expired);
        expired = ProjectilePool.Spawn(shot, origin, Quaternion.identity);
        projectile.lifeTime = lifetime;
        yield return null;
        yield return null;
        Check(!expired.activeSelf, "missed projectile returns after timeout");
        var volley = new GameObject[64];
        for (int i = 0; i < volley.Length; i++)
            volley[i] = ProjectilePool.Spawn(shot, origin, Quaternion.identity);
        var available = volley.ToHashSet();
        foreach (var item in volley) ProjectilePool.Release(item);
        for (int i = 0; i < volley.Length; i++)
        {
            volley[i] = ProjectilePool.Spawn(shot, origin, Quaternion.identity);
            available.Remove(volley[i]);
        }
        Check(available.Count == 0 && volley.Distinct().Count() == 64, "64 simultaneous rounds reused without duplicates");
        foreach (var item in volley) ProjectilePool.Release(item);
    }

    IEnumerator CheckConstruction(SaveManager save)
    {
        var build = Construction.Current;
        var forest = FindObjectOfType<TreeCollision>();
        var movement = save.upgrades.playerMovement;
        var origin = movement.transform.position;
        var source = forest.GetComponent<Terrain>().terrainData;
        int count = source.treeInstanceCount;
        save.spawner.enabled = false;
        save.SaveGame();
        string initial = File.ReadAllText(SaveManager.TestPath);
        bool Approach(bool placed, out int id)
        {
            id = 0;
            var trunks = placed ? forest.placedTrees.GetComponentsInChildren<CapsuleCollider>() :
                forest.GetComponentsInChildren<CapsuleCollider>();
            foreach (var trunk in trunks)
            {
                var from = trunk.bounds.center - Vector3.forward * 2;
                from.y = origin.y;
                if (!NavMesh.SamplePosition(from, out var hit, 2, NavMesh.AllAreas)) continue;
                movement.RestorePosition(hit.position + Vector3.up, 0);
                Physics.SyncTransforms();
                if (forest.FindTree(movement.transform.position, out id) && (id < 0) == placed) return true;
            }
            return false;
        }
        Check(Approach(false, out int tree), "reachable terrain tree");
        build.Chop(tree, .6f);
        Check(build.Wood == 0 && build.Busy, "chop requires sustained hold");
        build.Chop(tree, .65f);
        build.Chop(tree, 2);
        Check(build.Wood == 6 && source.treeInstanceCount == count &&
            forest.GetComponent<Terrain>().terrainData.treeInstanceCount == count - 1,
            "chop awards once and preserves terrain asset");
        Check(Approach(true, out int placed), "reachable scene tree");
        build.Chop(placed, 1.3f);
        Check(build.Wood == 12 && forest.Harvested.Count() == 2, "scene tree yields wood");
        movement.RestorePosition(origin, 0);
        Physics.SyncTransforms();
        build.Begin(false);
        Check(!build.TryPlace(origin, false, 0) && !build.TryPlace(origin + Vector3.forward * 14, true, 0)
            && build.Wood == 12, "reject occupied and distant builds without charge");
        Vector3 forward = Vector3.forward;
        int rotation = 0;
        for (; rotation < 4; rotation++)
        {
            forward = Quaternion.Euler(0, rotation * 90, 0) * Vector3.forward;
            if (build.TryPlace(origin + forward * 3, false, rotation)) break;
        }
        Check(rotation < 4 && build.Wood == 8, "build wood wall");
        Physics.SyncTransforms();
        Check(!build.TryPlace(origin + forward * 3, false, rotation) && build.Wood == 8,
            "reject overlapping wall");
        build.Begin(true);
        Check(build.TryPlace(origin - forward * 3, true, 0) && build.Pieces[1].Glow.enabled &&
            build.Wood == 6, "place lit campfire");
        build.Cancel();
        var wall = build.Pieces[0];
        Check(CombatPath.Blocked(origin, origin + forward * 6), "wall blocks line of fire");
        var enemyShot = new GameObject("Wall damage check").AddComponent<MonsterBullet>();
        enemyShot.SendMessage("OnTriggerEnter", wall.GetComponent<BoxCollider>());
        Check(wall.Data.health == 70, "enemy round damages wall");
        save.SaveGame();
        wall.Damage(999);
        save.LoadGame();
        save.LoadGame();
        Check(build.Wood == 6 && build.Pieces.Count == 2 && build.Pieces[0].Data.health == 70 &&
            forest.Harvested.Count() == 2, "construction reload keeps durability without duplication");
        yield return null;
        yield return null;
        CaptureWorld("Camp");
        float day = save.survivalTimer.currentSurvivalTime;
        int originalSeed = WorldCycle.Current.Seed;
        save.survivalTimer.RestoreTime(220);
        WorldCycle.Current.Restore(2, 2);
        yield return null;
        CaptureWorld("CampNight");
        save.survivalTimer.RestoreTime(day);
        WorldCycle.Current.Restore(originalSeed, 0);
        var floor = build.Pieces[0].transform.position;
        Check(NavMesh.Raycast(floor - forward * 2, floor + forward * 2, out _, NavMesh.AllAreas),
            "wall carves navigation");
        var prefab = save.spawner.monsterPrefabs.First(p => p.GetComponent<MonsterMovement>().enemyType == EnemyType.Melee);
        var monster = save.spawner.Spawn(prefab, floor + forward * 1.65f, Quaternion.LookRotation(-forward));
        var ai = monster.GetComponent<MonsterMovement>();
        ai.RemainingAttackDelay = 1;
        yield return null;
        ai.RemainingAttackDelay = 0;
        ai.damage = 35;
        Check(ai.TryBreach() && build.Pieces[0].Data.health == 35, "melee strikes obstructing wall");
        ai.TryBreach();
        Check(build.Pieces[0].Data.health == 35, "breach respects cooldown");
        ai.RemainingAttackDelay = 0;
        ai.TryBreach();
        Check(build.Pieces.Count == 1 && !CombatPath.Blocked(origin, origin + forward * 6),
            "destroyed wall stops blocking shots");
        yield return null;
        yield return null;
        yield return null;
        Check(!ai.GetComponent<NavMeshAgent>().isStopped && !NavMesh.Raycast(floor - forward * 2,
            floor + forward * 2, out _, NavMesh.AllAreas), "enemies resume pursuit after breach");
        File.WriteAllText(SaveManager.TestPath, initial);
        save.LoadGame();
        Check(build.Wood == 0 && build.Pieces.Count == 0 && !forest.Harvested.Any() &&
            forest.GetComponent<Terrain>().terrainData.treeInstanceCount == count, "earlier save restores forest");
        save.spawner.enabled = true;
        yield return null;
    }

    IEnumerator CheckHouse(SaveManager save)
    {
        var build = Construction.Current;
        var move = save.upgrades.playerMovement;
        var start = move.transform.position;
        var floor = start - Vector3.up;
        save.spawner.enabled = false;
        save.SaveGame();
        string previous = File.ReadAllText(SaveManager.TestPath);
        build.Restore(new GameSaveData { wood = 40 });
        build.SelectTool(4);
        Check(build.Validate(floor, PieceKind.Foundation, 0, out _) == null, "flat base at starting site");
        // Choose a flat site with clearance on every edge and space in front of the door.
        for (int i = 0; i < 49; i++)
        {
            var candidate = start + new Vector3(i % 7 - 3, 0, i / 7 - 3);
            if (Physics.OverlapBox(candidate + Vector3.forward, new Vector3(2, .85f, 3), Quaternion.identity,
                ~(1 << 3), QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<PlayerHealth>() == null))
                continue;
            if (!NavMesh.SamplePosition(candidate - Vector3.up, out var site, .35f, NavMesh.AllAreas)) continue;
            floor = site.position;
            start = floor + Vector3.up;
            move.RestorePosition(start, 0);
            Physics.SyncTransforms();
            break;
        }
        Check(!build.TryPlace(floor, PieceKind.Roof, 0) && build.Wood == 40, "roof requires foundation");
        Check(build.TryPlace(floor, PieceKind.Foundation, 0) && build.Wood == 37, "build walkable base");
        floor = build.Pieces[0].Data.position;
        Check(!build.TryPlace(floor, PieceKind.Foundation, 0), "no stacked foundations");
        Check(build.TryPlace(floor + Vector3.forward * 1.5f, PieceKind.Door, 0), "install door");
        Check(build.TryPlace(floor + Vector3.right * 1.5f, PieceKind.Window, 1), "install window at corner");
        Check(build.TryPlace(floor - Vector3.right * 1.5f, PieceKind.Wall, 1) &&
            build.TryPlace(floor - Vector3.forward * 1.5f, PieceKind.Wall, 0), "enclose room");
        Check(build.TryPlace(floor, PieceKind.Roof, 1) && !build.TryPlace(floor, PieceKind.Roof, 1),
            "one roof per foundation");
        var door = build.Pieces[1];
        var window = build.Pieces[2];
        var roof = build.Pieces[5];
        Physics.SyncTransforms();
        Check(CombatPath.Blocked(start, start + Vector3.forward * 3), "closed door stops fire");
        Check(!CombatPath.Blocked(start, start + Vector3.right * 3) &&
            CombatPath.MeleeBlocked(start, start + Vector3.right * 3), "window allows shots but blocks melee");
        var round = ProjectilePool.Spawn(save.upgrades.weaponSystem.bulletPrefab, start, Quaternion.LookRotation(Vector3.right));
        var box = round.GetComponent<BoxCollider>();
        Check(CombatPath.Sweep<MonsterHealth>(box, 3) == null, "bullet traverses window");
        round.transform.position = start - Vector3.up * .55f;
        Check(CombatPath.Sweep<MonsterHealth>(box, 3).gameObject == window.gameObject, "bullet hits sill");
        ProjectilePool.Release(round);
        Check(door.ToggleDoor() && !CombatPath.Blocked(start, start + Vector3.forward * 3), "open door passage");
        move.RestorePosition(start + Vector3.forward * 1.5f, 0);
        Physics.SyncTransforms();
        Check(!door.ToggleDoor() && door.Data.open, "prevent closing door on player");
        move.RestorePosition(start, 0);
        Physics.SyncTransforms();
        Check(door.ToggleDoor() && !door.Data.open && door.ToggleDoor(), "clear doorway closes and reopens");
        window.Damage(52);
        int wood = build.Wood;
        build.SelectTool(6);
        Check(build.Repair(window) && window.Data.health == 68 && build.Wood == wood - 1,
            "repair spends one wood");
        Check(build.Repair(window) && !build.Repair(window) && build.Wood == wood - 2,
            "full repair does not waste wood");
        build.SelectTool(7);
        Check(!build.Dismantle(build.Pieces[0]), "roof prevents base removal");
        window.Damage(11);
        save.SaveGame();
        save.LoadGame();
        yield return null;
        yield return null;
        Check(build.Pieces.Count == 6 && build.Pieces[1].Data.open && build.Pieces[2].Data.health == 69 &&
            !build.Pieces[5].Visible && build.Wood == wood - 2, "load open door, damaged window and roof cutaway");
        CaptureWorld("Inside");
        Check(!NavMesh.Raycast(floor, floor + Vector3.forward * 3, out _, NavMesh.AllAreas),
            "doorway traversable on navigation mesh");
        for (int i = 0; i < 12; i++) move.GetComponent<CharacterController>().Move(Vector3.forward * .31f);
        Check(move.transform.position.z > start.z + 3, "player walks through open door");
        yield return null;
        yield return null;
        Check(build.Pieces[5].Visible, "roof returns outside");
        CaptureWorld("House");
        build.SelectTool(7);
        roof = build.Pieces[5];
        wood = build.Wood;
        Check(build.Dismantle(roof) && !build.Dismantle(roof) && build.Wood == wood + 1, "single salvage refund");
        Check(build.Dismantle(build.Pieces[0]), "remove uncovered floor");
        File.WriteAllText(SaveManager.TestPath, previous);
        save.LoadGame();
        save.spawner.enabled = true;
        yield return null;
        yield return null;
    }

    IEnumerator StressConstruction(SaveManager save)
    {
        // Measure actual batch-mode frame pacing, independently of the simulation clock.
        save.SaveGame();
        var spawner = save.spawner;
        spawner.enabled = false;
        int oldWave = spawner.amountPerWave;
        var oldRandom = Random.state;
        Random.InitState(8241);
        var build = Construction.Current;
        var origin = spawner.player.position;
        var prefab = save.upgrades.weaponSystem.bulletPrefab;
        var output = new System.Text.StringBuilder();
        var camera = Camera.main;
        var previousTarget = camera.targetTexture;
        var render = System.Environment.GetCommandLineArgs().Contains("-renderStress");
        var houses = System.Environment.GetCommandLineArgs().Contains("-stressHouses");
        var target = render ? RenderTexture.GetTemporary(1920, 1080, 24) : null;
        if (render) camera.targetTexture = target;
        output.AppendLine($"Unity {Application.unityVersion} | {SystemInfo.graphicsDeviceName} | " +
            $"camera {camera.pixelWidth}x{camera.pixelHeight} | batchmode={Application.isBatchMode} | offscreen={render}");
        for (int stage = 0; stage < 2; stage++)
        {
            bool heavy = stage == 1;
            if (heavy)
            {
                var layout = new GameSaveData { structures = new System.Collections.Generic.List<StructureData>() };
                for (int i = 0; i < 24; i++)
                {
                    float angle = i * 15 * Mathf.Deg2Rad;
                    Vector3 offset = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    bool fire = i % 4 == 0;
                    layout.structures.Add(new StructureData { campfire = fire, health = BuildPiece.MaxHealth,
                        position = origin - Vector3.up + offset * (fire ? 5 : 13),
                        turns = Mathf.Abs(offset.x) > .7f ? 1 : 0 });
                }
                if (houses)
                {
                    foreach (float x in new[] { -7f, 7f })
                    foreach (float z in new[] { -5f, 5f })
                    {
                        Vector3 centre = origin - Vector3.up + new Vector3(x, 0, z);
                        void Part(PieceKind kind, Vector3 offset, int turns = 0)
                        {
                            layout.structures.Add(new StructureData { position = centre + offset, kind = kind,
                                health = BuildPiece.MaxHealth, turns = turns, open = kind == PieceKind.Door && x < 0 });
                        }
                        Part(PieceKind.Foundation, Vector3.zero);
                        Part(PieceKind.Roof, Vector3.zero);
                        Part(PieceKind.Door, Vector3.back * 1.5f);
                        Part(PieceKind.Window, Vector3.forward * 1.5f);
                        Part(PieceKind.Wall, Vector3.left * 1.5f, 1);
                        Part(PieceKind.Wall, Vector3.right * 1.5f, 1);
                    }
                }
                build.Restore(layout);
                Check(build.Pieces.Count == (houses ? 48 : 24), "stress structures");
                Check(build.Pieces.All(p => p.GetComponent<MeshFilter>().sharedMesh.subMeshCount == 1 &&
                    p.GetComponent<MeshRenderer>().sharedMaterial == build.Pieces[0].GetComponent<MeshRenderer>().sharedMaterial),
                    "all structures use one shared palette");
                save.survivalTimer.RestoreTime(232);
                WorldCycle.Current.Restore(0, 0);
                spawner.amountPerWave = 6;
                var wave = typeof(MonsterSpawner).GetMethod("SpawnWave",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                for (int i = 0; i < 22; i++) wave.Invoke(spawner, null);
                var crowd = FindObjectsOfType<MonsterHealth>();
                Check(crowd.Length == 64, "stress population");
                foreach (var enemy in crowd)
                {
                    enemy.RestoreHealth(100000, 100000);
                    enemy.GetComponent<MonsterMovement>().damage = 1;
                }
            }
            for (int i = 0; i < 45; i++)
            {
                yield return null;
            }
            float duration = heavy ? 30 : 6;
            var frames = new System.Collections.Generic.List<double>(32000);
            int shots = 0, beforeGC = System.GC.CollectionCount(0);
            int renders = 0;
            void CountCamera(Camera c) { if (c == camera) renders++; }
            Camera.onPreCull += CountCamera;
            double previous = 0, next = 0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (previous < duration)
            {
                if (heavy && previous >= next)
                {
                    next = previous + .15;
                    for (int i = 0; i < 11; i++)
                    {
                        var rotation = Quaternion.Euler(0, (float)(previous * 105) + i * 3, 0);
                        var bullet = ProjectilePool.Spawn(prefab, origin + rotation * Vector3.forward, rotation);
                        bullet.GetComponent<Bullet>().damage = 10;
                        shots++;
                    }
                }
                yield return null;
                double now = watch.Elapsed.TotalSeconds;
                frames.Add((now - previous) * 1000);
                previous = now;
            }
            int collections = System.GC.CollectionCount(0) - beforeGC;
            Camera.onPreCull -= CountCamera;
            if (render) Check(renders == frames.Count, "single camera render per frame");
            frames.Sort();
            string line = $"STRESS heavy={heavy} seconds={previous:F2} frames={frames.Count} fps={frames.Count/previous:F1} " +
                $"p50={frames[frames.Count/2]:F2}ms p95={frames[(int)(frames.Count*.95)]:F2}ms " +
                $"p99={frames[(int)(frames.Count*.99)]:F2}ms max={frames.Last():F2}ms " +
                $"over16ms={frames.Count(ms => ms > 1000d/60)} renders={renders} " +
                $"over33ms={frames.Count(ms => ms > 33.33)} gc0={collections} shots={shots} " +
                $"enemies={FindObjectsOfType<MonsterHealth>().Length} piecesRemaining={build.Pieces.Count}";
            Debug.Log(line);
            output.AppendLine(line);
        }
        if (render)
        {
            camera.targetTexture = previousTarget;
            RenderTexture.ReleaseTemporary(target);
            CaptureWorld(houses ? "Settlement" : "Stress");
        }
        string scenario = houses ? "HousingStress" : "ConstructionStress";
        File.WriteAllText($"Library/{scenario}{(render ? "1080" : "")}.txt", output.ToString());
        Check(WorldCycle.Current.Conditions == WorldCycle.Weather.Storm && !GameManager.isGameOver &&
            FindObjectsOfType<MonsterHealth>().Length == 64, "sustained storm combat");
        spawner.amountPerWave = oldWave;
        save.LoadGame();
        Random.state = oldRandom;
        spawner.enabled = true;
        yield return null;
        yield return null;
        Check(build.Pieces.Count == 0 && FindObjectsOfType<Bullet>().Length == 0 &&
            FindObjectsOfType<MonsterHealth>().Length == 0, "stress cleanup");
    }

    IEnumerator Run()
    {
        yield return null;
        FindObjectOfType<MainMenuController>().StartNewGame();
        yield return null;
        yield return null;
        var save = FindObjectOfType<SaveManager>();
        foreach (var obj in FindObjectsOfType<GameObject>(true))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(obj) > 0)
                Debug.LogWarning("Missing scene component on " + AnimationUtility.CalculateTransformPath(obj.transform, null));
        var manager = FindObjectOfType<GameManager>();
        manager.ToggleUpgradeMenu();
        manager.PauseGame();
        Check(save.upgrades.upgradePanel.activeSelf && !GameManager.isPaused && Time.timeScale == 0,
            "focus loss preserves upgrades");
        manager.ToggleUpgradeMenu();
        manager.PauseGame();
        manager.ToggleUpgradeMenu();
        Check(GameManager.isPaused && !save.upgrades.upgradePanel.activeSelf && Time.timeScale == 0,
            "pause blocks upgrades");
        manager.ResumeGame();
        Check(!GameManager.IsGameplayBlocked && Time.timeScale == 1 && save.upgrades.crosshairUI.activeSelf,
            "resume restores gameplay");
        var world = CheckWorld(save);
        while (world.MoveNext()) yield return world.Current;
        var trees = CheckTrees(save);
        while (trees.MoveNext()) yield return trees.Current;
        var construction = CheckConstruction(save);
        while (construction.MoveNext()) yield return construction.Current;
        var house = CheckHouse(save);
        while (house.MoveNext()) yield return house.Current;
        if (System.Environment.GetCommandLineArgs().Contains("-stressConstruction"))
        {
            var stress = StressConstruction(save);
            while (stress.MoveNext()) yield return stress.Current;
        }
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
        w.RestoreCooldown(0.35f);
        WorldCycle.Current.Restore(73, 1);
        GameManager.RestoreStats(17, 245);
        u.playerHealth.RestoreHealth(u.playerHealth.maxHealth, hp, 0.25f);
        save.SaveGame();
        save.SaveGame();
        Check(SaveManager.HasSave, "save");
        UICoinsAmount.Instance.SetCoins(2);
        WorldCycle.Current.Restore(24, 2);
        GameManager.RestoreStats(0, 0);
        var pendingRound = ProjectilePool.Spawn(w.bulletPrefab, pos, Quaternion.identity);
        w.RestoreCooldown(0);
        u.playerHealth.RestoreHealth(u.playerHealth.maxHealth, hp);
        u.playerMovement.RestorePosition(pos + Vector3.left * 2, 0);
        save.LoadGame();
        u.playerHealth.TakeDamage(1);
        Check(!pendingRound.activeSelf && WorldCycle.Current.Seed == 73 && WorldCycle.Current.Lamp.enabled &&
            GameManager.Kills == 17 && GameManager.Earned == 245, "load restores weather, lamp and stats and clears rounds");
        Check(Mathf.Abs(w.RemainingFireDelay - 0.35f) < 0.001f &&
            Mathf.Abs(u.playerHealth.RemainingProtection - 0.25f) < 0.001f &&
            u.playerHealth.currentHealth == hp, "quick load preserves player cooldowns");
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
        var miss = Instantiate(u.weaponSystem.bulletPrefab, start, Quaternion.identity);
        miss.SendMessage("OnTriggerEnter", wall.GetComponent<Collider>());
        Check(!CombatFeedback.Current.ShowingHit, "cover impact has no hit marker");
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
        var cameraTransform = Camera.main.transform;
        Vector3 savedCamera = cameraTransform.position;
        cameraTransform.position = start - cameraTransform.forward * 22;
        var overlay = CombatFeedback.Current;
        overlay.ScanEdges();
        Check(overlay.WarningCount == 0, "visible enemy needs no edge warning");
        ai.transform.position = start - Vector3.up - Vector3.forward * 20;
        overlay.ScanEdges();
        Check(overlay.WarningCount == 1, "offscreen approach warning");
        ai.transform.position = start - Vector3.up;
        cameraTransform.position = savedCamera;
        ai.enemyType = EnemyType.Ranged;
        ai.transform.position = start - Vector3.up - Vector3.forward * 7;
        save.survivalTimer.RestoreTime(165);
        WorldCycle.Current.Restore(0, 0);
        Check(!(bool)canAttack.Invoke(ai, null), "fog prevents distant ranged attack");
        save.survivalTimer.RestoreTime(30);
        WorldCycle.Current.Restore(73, 1);
        Check((bool)canAttack.Invoke(ai, null), "ranged sight returns after fog");
        ai.transform.position = start - Vector3.up;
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
        var feedback = CombatFeedback.Current;
        Check(feedback.AttackDirection.y < -.9f, "incoming projectile direction");
        health.TakeDamage(1, Vector3.right);
        Check(feedback.AttackDirection.y < -.9f, "protected hit does not change feedback");
        health.RestoreHealth(health.maxHealth, beforeHit);
        move.RestorePosition(start + Vector3.forward * 5, 0);
        box.transform.position = start - Vector3.forward * 2;
        Physics.SyncTransforms();
        var contact = CombatPath.Sweep<MonsterHealth>(box, 4);
        var victim = contact.GetComponentInParent<MonsterHealth>();
        Check(victim != null, "monster contact");
        victim.RestoreHealth(50, 20);
        victim.coinPrefab = null;
        box.GetComponent<Bullet>().damage = 10;
        box.SendMessage("OnTriggerEnter", contact);
        Check(feedback.ShowingHit && !feedback.ShowingKill && victim.currentHealth == 10, "hit marker");
        var last = Instantiate(u.weaponSystem.bulletPrefab, box.transform.position, Quaternion.identity);
        last.GetComponent<Bullet>().damage = 10;
        last.SendMessage("OnTriggerEnter", contact);
        Check(feedback.ShowingKill && victim.IsDead, "kill marker");
        Check(GameManager.Kills == 18 && u.gameManager.Summary().Contains("MK22") &&
            u.gameManager.Summary().Contains("245"), "end screen totals survive scene change");
        feedback.Hit(false);
        Check(feedback.ShowingKill, "kill takes priority over other pellets");
        Canvas.ForceUpdateCanvases();
        Check(feedback.canvasRenderer.GetMesh().vertexCount > 0, "feedback draws geometry");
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
