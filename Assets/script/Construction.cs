using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

public sealed class Construction : MonoBehaviour
{
    public static Construction Current { get; private set; }
    public const int WoodPerTree = 6;
    const float ChopSeconds = 1.2f;
    public int Wood { get; private set; }
    public bool Building { get; private set; }
    public bool Busy => Building || chopTime > 0 || waitRelease;
    public Material Gold { get; private set; }
    public Material Orange { get; private set; }
    public IReadOnlyList<BuildPiece> Pieces => pieces;
    readonly List<BuildPiece> pieces = new List<BuildPiece>();
    readonly List<Light> fires = new List<Light>();
    float nextLightUpdate;
    readonly List<Material> materials = new List<Material>();
    readonly List<Mesh> meshes = new List<Mesh>();
    TreeCollision forest;
    Transform player;
    TextMeshProUGUI hud;
    GameObject ghost;
    MeshRenderer ghostRenderer;
    Material valid, invalid;
    readonly Mesh[] models = new Mesh[6];
    Mesh openDoor;
    public Mesh Model(PieceKind kind, bool open = false) => open ? openDoor : models[(int)kind];
    Camera view;
    MonsterSpawner spawner;
    BuildPiece held;
    float dismantleTime, noteUntil;
    string note;
    int tool;
    Material buildingPaint;
    Material activePaint;
    Texture2D palette;
    int turns, chopping;
    float chopTime, rewardUntil;
    bool waitRelease;
    static readonly string[] Names = { "Wall", "Fire", "Door", "Window", "Base", "Roof", "Repair", "Salvage" };
    string last;
    int lastHint = -1;

    public void Setup(UpgradeManager upgrades)
    {
        Current = this;
        player = upgrades.playerMovement.transform;
        forest = FindObjectOfType<TreeCollision>();
        hud = GameManager.Panel(upgrades.crosshairUI.transform.parent, "Construction",
            new Vector2(0, 0), new Vector2(355, 65), new Vector2(674, 108), 22);
        Gold = Paint(new Color(1, .85f, .23f), true);
        Orange = Paint(new Color(1, .32f, .065f), true);
        valid = Paint(new Color(.24f, .93f, .55f), true);
        invalid = Paint(new Color(1, .26f, .17f), true);
        palette = new Texture2D(4, 1, TextureFormat.RGB24, false) { filterMode = FilterMode.Point };
        palette.SetPixels(new[] {new Color(.66f, .39f, .19f), new Color(.55f, .28f, .12f),
            new Color(.29f, .135f, .063f), new Color(.39f, .39f, .4f)});
        palette.Apply(false, true);
        buildingPaint = Paint(Color.white);
        activePaint = buildingPaint;
        buildingPaint.mainTexture = palette;
        buildingPaint.enableInstancing = true;
        for (int i = 0; i < models.Length; i++) models[i] = MakeMesh((PieceKind)i);
        openDoor = MakeMesh(PieceKind.Door, true);
        view = Camera.main;
        spawner = FindObjectOfType<MonsterSpawner>();
        ghost = new GameObject("Build preview", typeof(MeshFilter), typeof(MeshRenderer));
        ghostRenderer = ghost.GetComponent<MeshRenderer>();
        ghostRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ghost.SetActive(false);
    }

    Material Paint(Color color, bool unlit = false)
    {
        var paint = new Material(Shader.Find(unlit ? "Sprites/Default" : "Standard"));
        paint.color = color;
        if (!unlit) paint.SetFloat("_Glossiness", .04f);
        materials.Add(paint);
        return paint;
    }

    // Every plank samples one palette texel. Each piece shares a single material and submesh.
    Mesh MakeMesh(PieceKind kind, bool open = false)
    {
        var source = GameObject.CreatePrimitive(PrimitiveType.Cube);
        source.SetActive(false);
        var cube = source.GetComponent<MeshFilter>().sharedMesh;
        var parts = new List<CombineInstance>();
        var uv = new List<Vector2>();
        void Add(int paint, Vector3 position, Vector3 size, float yaw = 0, float roll = 0)
        {
            if (kind == PieceKind.Campfire) paint = paint == 0 ? 3 : paint == 1 ? 2 : 0;
            var texel = new Vector2((paint + .5f) * .25f, .5f);
            for (int i = 0; i < cube.vertexCount; i++) uv.Add(texel);
            parts.Add(new CombineInstance { mesh = cube,
                transform = Matrix4x4.TRS(position, Quaternion.Euler(0, yaw, roll), size) });
        }
        if (kind == PieceKind.Foundation)
        {
            for (int i = 0; i < 12; i++)
                Add(i % 2, new Vector3(i * .25f - 1.375f, .09f, 0), new Vector3(.244f, .18f, 2.96f));
            foreach (float z in new[] { -1.43f, 1.43f })
                Add(2, new Vector3(0, .18f, z), new Vector3(3, .04f, .13f));
        }
        else if (kind == PieceKind.Roof)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = 0; i < 6; i++)
                    Add(i % 2, new Vector3(sign * .75f, 2.51f, i * .5f - 1.25f),
                        new Vector3(1.66f, .14f, .495f), 0, -sign * 23);
                foreach (float z in new[] { -1.4f, 1.4f })
                    Add(2, new Vector3(sign * 1.4f, 1.1f, z), new Vector3(.13f, 2.2f, .13f));
            }
            Add(2, new Vector3(0, 2.86f, 0), new Vector3(.17f, .16f, 3.02f));
        }
        else if (kind == PieceKind.Window || kind == PieceKind.Door)
        {
            foreach (float x in new[] { -1.32f, 1.32f })
            {
                Add(1, new Vector3(x, 1.05f, 0), new Vector3(.36f, 2.1f, .37f));
                Add(0, new Vector3(x, .25f, 0), new Vector3(.38f, .25f, .42f));
            }
            Add(2, new Vector3(0, 2.14f, 0), new Vector3(3, .14f, .42f));
            if (kind == PieceKind.Window)
            {
                for (int i = 0; i < 3; i++)
                    Add(i % 2, new Vector3(0, i * .19f + .1f, 0), new Vector3(2.28f, .18f, .25f));
                Add(2, new Vector3(0, .6f, 0), new Vector3(2.4f, .08f, .48f));
                Add(0, new Vector3(0, 1.94f, 0), new Vector3(2.28f, .32f, .32f));
            }
            else if (!open)
            {
                for (int i = 0; i < 8; i++)
                    Add(i % 2, new Vector3((i - 3.5f) * .285f, 1.04f, 0), new Vector3(.28f, 2.08f, .2f));
                foreach (float y in new[] { .42f, 1.65f })
                    Add(2, new Vector3(0, y, 0), new Vector3(2.28f, .12f, .29f));
                Add(2, new Vector3(.83f, 1, 0), new Vector3(.14f, .24f, .4f));
            }
        }
        else if (kind == PieceKind.Campfire)
        {
            for (int i = 0; i < 10; i++)
                Add(0, Quaternion.Euler(0, i * 36, 0) * Vector3.forward * .64f + Vector3.up * .14f,
                    new Vector3(.34f, .26f + i % 3 * .035f, .26f), i * 36, i % 2 * 12);
            for (int i = 0; i < 4; i++)
                Add(1 + i % 2, Vector3.up * (.14f + .084f * i), new Vector3(1.05f, .16f, .16f), i * 53);
        }
        else
        {
            for (int i = 0; i < 10; i++)
            {
                float h = 2.03f + .07f * Mathf.Sin(i * 4);
                Add(i % 2, new Vector3(-1.35f + i * .3f, h / 2, 0), new Vector3(.292f, h, .24f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float y in new[] { .39f, 1.68f })
                    Add(2, new Vector3(0, y, side * .16f), new Vector3(3, .17f, .09f));
                Add(2, new Vector3(0, 1, side * .16f), new Vector3(2.81f, .13f, .08f), 0, 26);
            }
        }
        var result = new Mesh { name = kind.ToString() };
        result.CombineMeshes(parts.ToArray());
        result.SetUVs(0, uv);
        result.UploadMeshData(true);
        Destroy(source);
        meshes.Add(result);
        return result;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        if (palette != null) Destroy(palette);
        foreach (var mesh in meshes) Destroy(mesh);
        foreach (var paint in materials) Destroy(paint);
    }

    public void Cancel()
    {
        waitRelease |= (Building || chopTime > 0) && Input.GetMouseButton(0);
        Building = false;
        held = null;
        noteUntil = dismantleTime = 0;
        chopTime = 0;
        if (ghost != null) ghost.SetActive(false);
    }

    public void Begin(bool campfire) => SelectTool(campfire ? 1 : 0);

    public void SelectTool(int index)
    {
        if (GameManager.IsGameplayBlocked || index < 0 || index >= Names.Length) return;
        Building = true;
        chopTime = dismantleTime = noteUntil = 0;
        held = null;
        tool = index;
        ghost.SetActive(false);
        if (tool < models.Length) ghost.GetComponent<MeshFilter>().sharedMesh = models[tool];
    }

    void Hint(string message)
    {
        if (message == last && lastHint == Wood) return;
        last = message;
        lastHint = Wood;
        hud.text = $"<color=#FFD37A>Wood  {Wood}</color>     {message}";
    }

    void Update()
    {
        bool blocked = GameManager.IsGameplayBlocked;
        hud.transform.parent.gameObject.SetActive(!blocked);
        if (blocked) return;
        if (pieces.Count > 0 && Time.time >= nextLightUpdate) UpdateLights();
        if (!Input.GetMouseButton(0)) waitRelease = false;
        if (Input.GetKeyDown(KeyCode.B))
        {
            if (Building) Cancel();
            else Begin(false);
        }
        if (Building && Input.GetMouseButtonDown(1)) Cancel();
        if (Building)
        {
            for (int i = 0; i < Names.Length; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) SelectTool(i);
            if (Input.GetKeyDown(KeyCode.R)) turns = (turns + 1) % 4;
            if (tool >= models.Length) Service();
            else Preview();
            return;
        }
        var door = NearestDoor();
        if (door != null && Input.GetKeyDown(KeyCode.Q))
            Notify(door.ToggleDoor() ? (door.Data.open ? "Opened" : "Closed") : "Doorway occupied");
        if (Time.time < noteUntil) { Hint(note); return; }
        if (door != null && !Input.GetKey(KeyCode.E))
        {
            Hint(door.Data.open ? "Q   Close door\nB   Build" : "Q   Open door\nB   Build");
            chopTime = 0;
            return;
        }
        if (forest != null && forest.FindTree(player.position, out int id))
        {
            if (Input.GetKey(KeyCode.E))
            {
                Chop(id, Time.deltaTime);
                if (chopTime > 0) Hint($"Chopping  {chopTime / ChopSeconds:P0}\nHold E to collect 6 wood");
                return;
            }
            Hint("Hold E   Chop tree (+6)\nB   Build");
        }
        else Hint(Time.time < rewardUntil ? "+6 wood\nB   Build" : "B   Build\nHold E near a tree to chop");
        chopTime = 0;
    }

    // Forward rendering draws nearby meshes once more for each pixel light.
    // Reserve two detailed lights around the player. Hysteresis prevents flicker at ties.
    void UpdateLights()
    {
        nextLightUpdate = Time.time + .25f;
        Light closest = null, second = null;
        float a = 144, b = 144;
        Vector3 origin = player.position;
        foreach (var light in fires)
        {
            float d = (light.transform.position - origin).sqrMagnitude;
            if (light.renderMode == LightRenderMode.ForcePixel) d *= .8f;
            if (d < a)
            {
                second = closest;
                b = a;
                closest = light;
                a = d;
            }
            else if (d < b)
            {
                second = light;
                b = d;
            }
        }
        bool crowd = spawner != null && spawner.CrowdSize() >= 40;
        var paint = crowd ? spawner.CrowdMaterial(buildingPaint) : buildingPaint;
        if (activePaint != paint)
        {
            activePaint = paint;
            foreach (var piece in pieces) piece.GetComponent<MeshRenderer>().sharedMaterial = paint;
        }
        foreach (var light in fires)
        {
            bool detailed = light == closest || (!crowd && light == second);
            light.renderMode = detailed ? LightRenderMode.ForcePixel : LightRenderMode.ForceVertex;
            light.enabled = (light.transform.position - origin).sqrMagnitude < 38 * 38;
        }
    }

    internal void Chop(int id, float seconds)
    {
        if (Building || GameManager.IsGameplayBlocked || !forest.FindTree(player.position, out int near) || near != id)
        {
            chopTime = 0;
            return;
        }
        if (chopping != id) chopTime = 0;
        chopping = id;
        chopTime += seconds;
        if (chopTime < ChopSeconds) return;
        chopTime = 0;
        if (!forest.Harvest(id)) return;
        Wood += WoodPerTree;
        rewardUntil = Time.time + 1.25f;
        Hint("+6 wood\nB   Build");
    }

    void LateUpdate()
    {
        if (view == null || pieces.Count == 0) return;
        var centre = player.position;
        var eye = view.transform.position;
        foreach (var piece in pieces)
            if (!piece.Visible || (piece.Data.position - centre).sqrMagnitude < 25)
                piece.Cutaway(centre, eye);
    }

    BuildPiece NearestDoor()
    {
        BuildPiece result = null;
        float best = 2.8f;
        foreach (var piece in pieces)
        {
            if (piece.Kind != PieceKind.Door) continue;
            Vector3 target = piece.Data.position + Vector3.up;
            float distance = Vector3.Distance(player.position, target);
            if (distance > best) continue;
            var cover = CombatPath.FirstCover(player.position, target);
            if (cover != null && cover.gameObject != piece.gameObject) continue;
            best = distance;
            result = piece;
        }
        return result;
    }

    const string Tools = "\n1 Wall   2 Fire   3 Door   4 Window   5 Base   6 Roof\n7 Repair   8 Salvage   R Rotate   RMB Exit";

    void Notify(string message)
    {
        note = message;
        noteUntil = Time.time + .95f;
    }

    bool InReach(BuildPiece piece)
    {
        if (piece == null || !piece.gameObject.activeSelf || !pieces.Contains(piece)) return false;
        Vector3 target = piece.Data.position + Vector3.up;
        if ((player.position - target).sqrMagnitude > 36) return false;
        var cover = CombatPath.FirstCover(player.position, target);
        return cover == null || cover.gameObject == piece.gameObject;
    }

    BuildPiece Pick(Ray ray)
    {
        BuildPiece hit = null;
        float best = float.PositiveInfinity;
        foreach (var piece in pieces)
        {
            if (piece.Kind == PieceKind.Roof && (!piece.Visible || tool == 6)) continue;
            var local = new Ray(piece.transform.InverseTransformPoint(ray.origin),
                piece.transform.InverseTransformDirection(ray.direction));
            Bounds bounds = new Bounds(Vector3.up * 1.05f, BuildPiece.WallSize);
            if (piece.Kind == PieceKind.Foundation) bounds = new Bounds(Vector3.zero, new Vector3(3, .12f, 3));
            if (piece.Kind == PieceKind.Roof) bounds = new Bounds(Vector3.up * 2.5f, new Vector3(3, .65f, 3));
            if (piece.Kind == PieceKind.Campfire) bounds = new Bounds(Vector3.up * .5f, new Vector3(1.5f, 1, 1.5f));
            if (!bounds.IntersectRay(local, out float d) || d >= best) continue;
            hit = piece;
            best = d;
        }
        return hit;
    }

    void Service()
    {
        var piece = Pick(view.ScreenPointToRay(UICrosshair.AimScreenPosition));
        if (piece != held || !Input.GetMouseButton(0) || !InReach(piece)) dismantleTime = 0;
        held = piece;
        string status = "Aim at a structure";
        if (piece != null)
        {
            status = Names[(int)piece.Kind] + (piece.Barrier ? $" {piece.Data.health}/80" : "");
            if (!InReach(piece)) status += "   Move closer";
            else if (tool == 6)
            {
                status += piece.Data.health >= BuildPiece.MaxHealth ? "   Intact" : "   Click +40 HP (1 wood)";
                if (Input.GetMouseButtonDown(0)) Repair(piece);
            }
            else
            {
                status += $"   Hold click {Mathf.Clamp01(dismantleTime / .75f):P0}   +{BuildPiece.Cost(piece.Kind)/2} wood";
                if (!waitRelease && Input.GetMouseButton(0) && (dismantleTime += Time.deltaTime) >= .75f)
                {
                    Dismantle(piece);
                    dismantleTime = 0;
                    waitRelease = true;
                }
            }
        }
        Hint((Time.time < noteUntil ? note : status) + Tools);
    }

    internal bool Repair(BuildPiece piece)
    {
        if (!Building || GameManager.IsGameplayBlocked || !InReach(piece) ||
            !piece.Barrier || piece.Data.health >= BuildPiece.MaxHealth) return false;
        if (Wood == 0) { Notify("Need 1 wood"); return false; }
        piece.Repair(40);
        Wood--;
        Notify($"Repaired   {piece.Data.health}/80");
        return true;
    }

    internal bool Dismantle(BuildPiece piece)
    {
        if (!Building || GameManager.IsGameplayBlocked || !InReach(piece)) return false;
        if (piece.Kind == PieceKind.Foundation && HasTile(piece.Data.position, PieceKind.Roof))
        {
            Notify("Remove the roof first");
            return false;
        }
        int refund = BuildPiece.Cost(piece.Kind) / 2;
        Remove(piece);
        Wood += refund;
        Notify($"Salvaged   +{refund} wood");
        return true;
    }

    bool HasTile(Vector3 point, PieceKind kind)
    {
        foreach (var piece in pieces)
            if (piece.Kind == kind && (piece.Data.position - point).sqrMagnitude < .01f) return true;
        return false;
    }

    Vector3 Snap(Vector3 aim, PieceKind kind, int angle)
    {
        aim.x = Mathf.Round(aim.x * 2) / 2;
        aim.z = Mathf.Round(aim.z * 2) / 2;
        if (kind == PieceKind.Campfire) return aim;
        Vector3 result = aim;
        float best = kind == PieceKind.Roof ? 5f : 1.2f;
        foreach (var piece in pieces)
        {
            if (piece.Kind != PieceKind.Foundation) continue;
            Vector3 centre = piece.Data.position;
            Vector3 diff = aim - centre;
            if (kind == PieceKind.Foundation)
                centre += Mathf.Abs(diff.x) > Mathf.Abs(diff.z) ?
                    Vector3.right * Mathf.Sign(diff.x) * 3 : Vector3.forward * Mathf.Sign(diff.z) * 3;
            else if (kind != PieceKind.Roof)
                centre += angle % 2 == 0 ? Vector3.forward * Mathf.Sign(diff.z) * 1.5f :
                    Vector3.right * Mathf.Sign(diff.x) * 1.5f;
            float d = (aim - centre).sqrMagnitude;
            if (d >= best) continue;
            best = d;
            result = centre;
        }
        return result;
    }

    void Preview()
    {
        if (!PlayerMovement.TryGetAimPoint(player.position.y - 1, out Vector3 aim))
        {
            ghost.SetActive(false);
            Hint("Aim at ground" + Tools);
            return;
        }
        var kind = (PieceKind)tool;
        aim = Snap(aim, kind, turns);
        string reason = Validate(aim, kind, turns, out var position);
        ghost.SetActive(true);
        ghost.transform.SetPositionAndRotation(position, Rotation(turns));
        var tint = reason == null ? valid : invalid;
        if (ghostRenderer.sharedMaterial != tint) ghostRenderer.sharedMaterial = tint;
        Hint($"{Names[tool]} ({BuildPiece.Cost(kind)})   /   {reason ?? "Click to place"}" + Tools);
        if (reason == null && Input.GetMouseButtonDown(0)) TryPlace(position, kind, turns);
    }

    static Quaternion Rotation(int angle) => Quaternion.Euler(0, angle * 90, 0);

    internal string Validate(Vector3 aim, PieceKind kind, int angle, out Vector3 position)
    {
        position = aim;
        if (Wood < BuildPiece.Cost(kind)) return "Need wood";
        if ((player.position - aim).sqrMagnitude > 65) return "Too far";
        if (!Physics.Raycast(aim + Vector3.up * 2, Vector3.down, out var floor, 4, 1 << 3,
            QueryTriggerInteraction.Ignore) || !floor.collider.CompareTag("Ground") || floor.normal.y < .93f)
            return "Uneven ground";
        position = floor.point;
        if (kind == PieceKind.Roof)
        {
            if (!HasTile(position, PieceKind.Foundation)) return "Need a base";
            if (HasTile(position, PieceKind.Roof)) return "Already covered";
            return CombatPath.Blocked(player.position, position + Vector3.up * 2.45f) ? "No line of sight" : null;
        }
        bool tile = kind == PieceKind.Foundation;
        // Foundations are walkable deck surfaces and can sit over a seam in the baked navmesh.
        if (!tile && !NavMesh.SamplePosition(position, out _, .6f, NavMesh.AllAreas)) return "No walkable ground";
        bool fire = kind == PieceKind.Campfire;
        Vector3 half = tile ? new Vector3(1.5f, .55f, 1.5f) :
            fire ? new Vector3(.75f, .55f, .75f) : BuildPiece.WallSize * .5f;
        Quaternion rotation = Rotation(angle);
        foreach (var piece in pieces)
        {
            var delta = Quaternion.Inverse(rotation) * (piece.Data.position - position);
            if (tile && piece.Kind == PieceKind.Foundation && Mathf.Abs(delta.x) < 2.99f && Mathf.Abs(delta.z) < 2.99f)
                return "Overlapping base";
            if (!tile && piece.Kind == PieceKind.Campfire && Mathf.Abs(delta.x) < half.x + .75f &&
                Mathf.Abs(delta.z) < half.z + .75f) return "Blocked";
            if (piece.Kind == PieceKind.Door && piece.Data.open &&
                !(Mathf.Abs(Mathf.Abs(delta.x) - 1.5f) < .02f && Mathf.Abs(Mathf.Abs(delta.z) - 1.5f) < .02f) &&
                Mathf.Abs(delta.x) < half.x +
                (angle % 2 == piece.Data.turns % 2 ? 1.49f : .2f) &&
                Mathf.Abs(delta.z) < half.z + (angle % 2 == piece.Data.turns % 2 ? .2f : 1.49f))
                return "Doorway";
        }
        int count = Physics.OverlapBoxNonAlloc(position + Vector3.up * (half.y + .08f),
            half - Vector3.one * .015f, neighbors, rotation, ~(1 << 3), QueryTriggerInteraction.Ignore);
        if (count == neighbors.Length) return "Blocked";
        for (int i = 0; i < count; i++)
        {
            var hit = neighbors[i];
            if (tile && hit.GetComponentInParent<PlayerHealth>() != null) continue;
            if (hit.TryGetComponent<BuildPiece>(out var other) && other.Barrier)
            {
                var delta = Quaternion.Inverse(rotation) * (other.Data.position - position);
                // A perpendicular wall may meet this segment at its endpoint.
                bool corner = Mathf.Abs(Mathf.Abs(delta.x) - 1.5f) < .02f && Mathf.Abs(Mathf.Abs(delta.z) - 1.5f) < .02f;
                if (!fire && (tile ? Mathf.Abs(delta.x) >= 1.49f || Mathf.Abs(delta.z) >= 1.49f :
                    corner && angle % 2 != other.Data.turns % 2)) continue;
            }
            return "Blocked";
        }
        if (CombatPath.Blocked(player.position, position + Vector3.up)) return "No line of sight";
        return null;
    }

    readonly Collider[] neighbors = new Collider[32];

    internal bool TryPlace(Vector3 aim, bool campfire, int angle) =>
        TryPlace(aim, campfire ? PieceKind.Campfire : PieceKind.Wall, angle);

    internal bool TryPlace(Vector3 aim, PieceKind kind, int angle)
    {
        if (GameManager.IsGameplayBlocked || !Building || (uint)kind >= models.Length || angle < 0 || angle > 3 ||
            Validate(aim, kind, angle, out var position) != null) return false;
        Install(new StructureData { position = position, turns = angle, kind = kind, campfire = kind == PieceKind.Campfire,
            health = BuildPiece.MaxHealth });
        Wood -= BuildPiece.Cost(kind);
        return true;
    }

    void Install(StructureData data)
    {
        var root = new GameObject(Names[(int)data.Kind]);
        root.transform.SetPositionAndRotation(data.position, Rotation(data.turns));
        root.AddComponent<MeshFilter>().sharedMesh = Model(data.Kind);
        var renderer = root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = activePaint;
        renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        if (data.Kind == PieceKind.Foundation || data.Kind == PieceKind.Campfire)
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var piece = root.AddComponent<BuildPiece>();
        piece.Install(this, data);
        pieces.Add(piece);
        if (data.Kind == PieceKind.Campfire)
        {
            fires.Add(piece.Glow);
            nextLightUpdate = 0;
        }
    }

    public void Remove(BuildPiece piece)
    {
        pieces.Remove(piece);
        if (piece.Kind == PieceKind.Campfire) fires.Remove(piece.Glow);
        piece.gameObject.SetActive(false);
        Destroy(piece.gameObject);
    }

    public void Save(GameSaveData data)
    {
        data.wood = Wood;
        data.harvested = new List<int>(forest.Harvested);
        data.structures = pieces.ConvertAll(piece => piece.Data);
    }

    public bool IsValid(GameSaveData data)
    {
        if (data.wood < 0 || data.wood > 100000) return false;
        if (data.harvested != null && !data.harvested.TrueForAll(forest.HasTree)) return false;
        if (data.structures == null) return true;
        if (data.structures.Count > 1024) return false;
        var bases = new HashSet<Vector2Int>();
        var roofs = new HashSet<Vector2Int>();
        foreach (var p in data.structures)
        {
            if (p == null || (uint)p.kind >= models.Length || (p.open && p.Kind != PieceKind.Door) ||
                p.turns < 0 || p.turns > 3 || p.health <= 0 || p.health > BuildPiece.MaxHealth ||
                !(p.position.sqrMagnitude < 100000000f)) return false;
            var cell = new Vector2Int(Mathf.RoundToInt(p.position.x * 100), Mathf.RoundToInt(p.position.z * 100));
            if (p.Kind == PieceKind.Foundation && !bases.Add(cell)) return false;
            if (p.Kind == PieceKind.Roof && !roofs.Add(cell)) return false;
        }
        return roofs.IsSubsetOf(bases);
    }

    public void Restore(GameSaveData data)
    {
        Cancel();
        rewardUntil = 0;
        Wood = data.wood;
        forest.RestoreTrees(data.harvested);
        for (int i = pieces.Count - 1; i >= 0; i--) Remove(pieces[i]);
        if (data.structures != null)
            foreach (var structure in data.structures) Install(structure);
        Physics.SyncTransforms();
    }
}
