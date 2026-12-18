using UnityEngine;
using UnityEngine.AI;

public sealed class BuildPiece : MonoBehaviour
{
    public const int MaxHealth = 80;
    public const int WallCost = 4, FireCost = 2;
    public static readonly Vector3 WallSize = new Vector3(3f, 2.1f, .42f);
    public StructureData Data { get; private set; }
    public Light Glow { get; private set; }
    Transform flames, meter;
    float phase;
    Construction owner;
    public PieceKind Kind => Data.Kind;
    public bool Barrier => Kind == PieceKind.Wall || Kind == PieceKind.Door || Kind == PieceKind.Window;
    BoxCollider door;
    NavMeshObstacle obstacle;
    GameObject posts;
    MeshRenderer surface;
    public bool Visible => surface.enabled;

    public static int Cost(PieceKind kind)
    {
        switch (kind)
        {
            case PieceKind.Door: return 5;
            case PieceKind.Window: return 4;
            case PieceKind.Foundation: return 3;
            case PieceKind.Roof: return 3;
            case PieceKind.Campfire: return FireCost;
            default: return WallCost;
        }
    }

    BoxCollider Box(float x, float y, float width, float height)
    {
        var box = gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(width, height, WallSize.z);
        box.center = new Vector3(x, y, 0);
        return box;
    }

    public void Install(Construction builder, StructureData data)
    {
        owner = builder;
        Data = data;
        surface = GetComponent<MeshRenderer>();
        if (Kind == PieceKind.Campfire)
        {
            Glow = new GameObject("Firelight").AddComponent<Light>();
            Glow.transform.SetParent(transform, false);
            Glow.transform.localPosition = Vector3.up * 1.4f;
            Glow.type = LightType.Point;
            Glow.color = new Color(1, .46f, .13f);
            Glow.range = 10;
            Glow.intensity = 4;
            phase = data.position.x * 7 + data.position.z;
            flames = new GameObject("Flames").transform;
            flames.SetParent(transform, false);
            for (int i = -1; i <= 1; i++)
            {
                var flame = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var shape = flame.GetComponent<Collider>();
                shape.enabled = false;
                Destroy(shape);
                flame.transform.SetParent(flames, false);
                flame.transform.localPosition = new Vector3(i * .2f, i == 0 ? .69f : .53f, 0);
                flame.transform.localRotation = Quaternion.Euler(15, 45, i * 23);
                flame.transform.localScale = new Vector3(.26f, i == 0 ? .84f : .55f, .26f);
                flame.GetComponent<Renderer>().sharedMaterial = i == 0 ? builder.Gold : builder.Orange;
            }
            return;
        }
        enabled = false;
        if (!Barrier) return;
        if (Kind == PieceKind.Wall) Box(0, 1.05f, 3, 2.1f);
        else
        {
            Box(-1.32f, 1.05f, .36f, 2.1f);
            Box(1.32f, 1.05f, .36f, 2.1f);
            if (Kind == PieceKind.Window)
            {
                Box(0, .32f, 2.28f, .64f);
                Box(0, 1.94f, 2.28f, .32f);
            }
            else
            {
                door = Box(0, 1.05f, 2.28f, 2.1f);
                posts = new GameObject("Door navigation");
                posts.transform.SetParent(transform, false);
                foreach (float x in new[] { -1.32f, 1.32f })
                {
                    var post = new GameObject("Post").AddComponent<NavMeshObstacle>();
                    post.transform.SetParent(posts.transform, false);
                    post.center = new Vector3(x, 1.05f, 0);
                    post.size = new Vector3(.36f, 2.1f, .42f);
                    post.carving = true;
                    post.carveOnlyStationary = false;
                }
            }
        }
        obstacle = gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = Vector3.up * 1.05f;
        obstacle.size = WallSize;
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;
        UpdateMeter();
        if (door != null) ApplyDoor();
    }

    void ApplyDoor()
    {
        door.enabled = obstacle.enabled = !Data.open;
        posts.SetActive(Data.open);
        GetComponent<MeshFilter>().sharedMesh = owner.Model(Kind, Data.open);
    }

    public bool ToggleDoor()
    {
        if (door == null || GameManager.IsGameplayBlocked || !gameObject.activeSelf) return false;
        if (Data.open && Physics.CheckBox(transform.position + Vector3.up * 1.05f,
            new Vector3(1.13f, 1, .27f), transform.rotation, ~(1 << 3), QueryTriggerInteraction.Ignore))
            return false;
        Data.open = !Data.open;
        ApplyDoor();
        return true;
    }

    public void Cutaway(Vector3 player, Vector3 camera)
    {
        if (Kind != PieceKind.Roof && !Barrier) return;
        Vector3 p = transform.InverseTransformPoint(player);
        Vector3 view = transform.InverseTransformDirection(camera - player);
        bool hide = false;
        if (Kind == PieceKind.Roof)
        {
            var atRoof = p + view * ((2.45f - p.y) / Mathf.Max(.1f, view.y));
            hide = Mathf.Abs(p.x) < 1.58f && Mathf.Abs(p.z) < 1.58f ||
                Mathf.Abs(atRoof.x) < 1.65f && Mathf.Abs(atRoof.z) < 1.65f;
        }
        else if (Mathf.Abs(view.z) > .001f)
        {
            float t = -p.z / view.z;
            hide = t > 0 && t < 1 && p.y + view.y * t < 2.2f && Mathf.Abs(p.x + t * view.x) < 1.65f;
        }
        if (surface.enabled == hide) surface.enabled = !hide;
    }

    internal void Repair(int points)
    {
        Data.health = Mathf.Min(MaxHealth, Data.health + points);
        UpdateMeter();
    }

    void Update()
    {
        float flicker = Mathf.PerlinNoise(phase, Time.time * 6);
        float darkness = Mathf.InverseLerp(1.2f, .5f, RenderSettings.sun.intensity);
        Glow.intensity = (1.35f + flicker * .55f) * (1 + darkness * .85f);
        flames.localScale = new Vector3(1, .68f + flicker * .68f, 1);
        flames.localRotation = Quaternion.Euler(0, 30 * Mathf.Sin(Time.time * 4 + phase), 0);
    }

    public void Damage(int amount)
    {
        if (GameManager.IsGameplayBlocked || !Barrier || amount <= 0 || Data.health <= 0) return;
        Data.health = Mathf.Max(0, Data.health - amount);
        if (Data.health == 0) owner.Remove(this);
        else UpdateMeter();
    }

    void UpdateMeter()
    {
        if (Data.health >= MaxHealth)
        {
            if (meter != null) meter.gameObject.SetActive(false);
            return;
        }
        if (meter == null)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var shape = bar.GetComponent<Collider>();
            shape.enabled = false;
            Destroy(shape);
            meter = bar.transform;
            meter.SetParent(transform, false);
            bar.GetComponent<Renderer>().sharedMaterial = owner.Orange;
        }
        meter.gameObject.SetActive(true);
        float width = 2.8f * Data.health / MaxHealth;
        meter.localScale = new Vector3(width, .06f, .14f);
        meter.localPosition = new Vector3((width - 2.8f) / 2, 2.24f, 0);
    }
}
