using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One non-interactive overlay for the whole run, including multi-pellet shots.
[DefaultExecutionOrder(200)]
public class CombatFeedback : Graphic
{
    public static CombatFeedback Current { get; private set; }
    public bool ShowingKill => kill && hitUntil > Time.time;
    public bool ShowingHit => hitUntil > Time.time;
    public Vector2 AttackDirection { get; private set; }
    public int PickupTotal { get; private set; }

    RectTransform dot;
    TextMeshProUGUI receipt;
    AudioSource speaker;
    AudioClip fire, impact, finish, hurt, pickup;
    float shotUntil, hitUntil, hurtUntil, pickupUntil, nextImpact, nextPickup;
    float healed;
    bool kill, wasDrawing;
    MonsterSpawner spawner;
    Camera view;
    readonly Vector2[] directions = new Vector2[8];
    readonly float[] nearest = new float[8];
    public int WarningCount { get; private set; }

    protected override void Start()
    {
        base.Start();
        spawner = FindObjectOfType<MonsterSpawner>();
        view = Camera.main;
    }

    public void ScanEdges()
    {
        WarningCount = 0;
        System.Array.Clear(nearest, 0, nearest.Length);
        if (spawner == null || view == null || GameManager.IsGameplayBlocked) return;
        var enemies = spawner.Enemies;
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsDead) continue;
            Vector3 chest = enemy.transform.position + Vector3.up;
            float distance = (chest - spawner.player.position).sqrMagnitude;
            if (distance > 28 * 28) continue;
            Vector3 p = view.WorldToViewportPoint(chest);
            if (p.z > 0 && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1) continue;
            Vector2 dir = new Vector2((p.x - .5f) * view.aspect, p.y - .5f);
            if (p.z <= 0) dir = -dir;
            if (dir.sqrMagnitude < .0001f) continue;
            int index = (Mathf.RoundToInt(Mathf.Atan2(dir.y, dir.x) * 4 / Mathf.PI) + 8) % 8;
            if (nearest[index] == 0) WarningCount++;
            else if (nearest[index] <= distance) continue;
            nearest[index] = distance;
            directions[index] = dir.normalized;
        }
    }

    public static void Create(Canvas parent, RectTransform aim)
    {
        var root = new GameObject("Combat feedback", typeof(RectTransform), typeof(CanvasRenderer));
        root.transform.SetParent(parent.rootCanvas.transform, false);
        var ui = root.AddComponent<CombatFeedback>();
        Current = ui;
        ui.dot = aim;
        ui.raycastTarget = false;
        ui.rectTransform.anchorMin = Vector2.zero;
        ui.rectTransform.anchorMax = Vector2.one;
        ui.rectTransform.sizeDelta = Vector2.zero;
        ui.receipt = new GameObject("Pickup total", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        ui.receipt.transform.SetParent(root.transform, false);
        ui.receipt.rectTransform.sizeDelta = new Vector2(420, 44);
        ui.receipt.raycastTarget = false;
        ui.receipt.alignment = TextAlignmentOptions.Center;
        ui.receipt.fontSize = 26;
        ui.receipt.fontStyle = FontStyles.Bold;
        ui.receipt.enabled = false;
        ui.speaker = root.AddComponent<AudioSource>();
        ui.speaker.playOnAwake = false;
        ui.fire = Tone("Shot", 150, 55, .115f, .65f);
        ui.impact = Tone("Hit", 640, 250, .07f, .38f);
        ui.finish = Tone("Kill", 1050, 480, .16f, .18f);
        ui.hurt = Tone("Damage", 125, 42, .24f, .24f);
        ui.pickup = Tone("Coin", 920, 1460, .15f, 0);
    }

    // A short decaying frequency sweep. Keep gameplay's random sequence untouched.
    static AudioClip Tone(string label, float start, float end, float seconds, float noise)
    {
        const int rate = 24000;
        var samples = new float[(int)(seconds * rate)];
        var random = new System.Random(17);
        float phase = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / samples.Length;
            phase += 2 * Mathf.PI * Mathf.Lerp(start, end, t) / rate;
            float wave = Mathf.Lerp(Mathf.Sin(phase), (float)random.NextDouble() * 2 - 1, noise);
            samples[i] = wave * Mathf.Min(1, i / 24f) * (1 - t) * (1 - t);
        }
        var clip = AudioClip.Create(label, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    protected override void OnDestroy()
    {
        if (Current == this) Current = null;
        Destroy(fire);
        Destroy(impact);
        Destroy(finish);
        Destroy(hurt);
        Destroy(pickup);
        base.OnDestroy();
    }

    public void ClearFeedback()
    {
        shotUntil = hitUntil = hurtUntil = pickupUntil = nextImpact = nextPickup = 0;
        PickupTotal = 0;
        AttackDirection = Vector2.zero;
        speaker.Stop();
        receipt.enabled = false;
        SetVerticesDirty();
    }

    public void Shot()
    {
        shotUntil = Time.time + .105f;
        speaker.PlayOneShot(fire, .34f);
    }

    public void Hit(bool lethal)
    {
        if (ShowingKill && !lethal) return;
        bool newKill = lethal && !ShowingKill;
        kill = lethal;
        hitUntil = Time.time + (kill ? .24f : .14f);
        SetVerticesDirty();
        if (Time.time < nextImpact && !newKill) return;
        speaker.PlayOneShot(kill ? finish : impact, .21f);
        nextImpact = Time.time + .055f;
    }

    public void Damage(Vector3 towardSource)
    {
        hurtUntil = Time.time + .48f;
        var cam = Camera.main;
        towardSource.y = 0;
        AttackDirection = cam == null ? Vector2.zero :
            ((Vector2)cam.transform.InverseTransformDirection(towardSource)).normalized;
        speaker.PlayOneShot(hurt, .4f);
    }

    public void Collect(int coins, float recovery)
    {
        if (Time.time >= pickupUntil)
        {
            PickupTotal = 0;
            healed = 0;
        }
        PickupTotal += coins;
        healed += recovery;
        pickupUntil = Time.time + .85f;
        receipt.text = $"<color=#FFDC61>+{PickupTotal} Coins</color>" +
            (healed > 0 ? $"   <color=#7DFFAC>+{healed:0.#} HP</color>" : "");
        if (Time.time < nextPickup) return;
        speaker.PlayOneShot(pickup, .16f);
        nextPickup = Time.time + .085f;
    }

    void LateUpdate()
    {
        bool playing = !GameManager.IsGameplayBlocked;
        ScanEdges();
        bool drawing = playing && (WarningCount > 0 || Time.time < shotUntil || ShowingHit || Time.time < hurtUntil);
        if (drawing || wasDrawing) SetVerticesDirty();
        wasDrawing = drawing;
        float left = pickupUntil - Time.time;
        receipt.enabled = playing && left > 0;
        if (!receipt.enabled) return;
        receipt.alpha = Mathf.Clamp01(left / .25f);
        receipt.rectTransform.anchoredPosition = Vector2.down * (84 + left * 30);
    }

    static void Strip(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 width, Color start, Color end)
    {
        int n = mesh.currentVertCount;
        mesh.AddVert(a - width, start, Vector2.zero);
        mesh.AddVert(a + width, start, Vector2.zero);
        mesh.AddVert(b + width, end, Vector2.zero);
        mesh.AddVert(b - width, end, Vector2.zero);
        mesh.AddTriangle(n, n + 1, n + 2);
        mesh.AddTriangle(n, n + 2, n + 3);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (GameManager.IsGameplayBlocked || dot == null) return;
        Vector2 aim = rectTransform.InverseTransformPoint(dot.position);
        Vector2 half = rectTransform.rect.size * .5f;
        float pain = Mathf.Clamp01((hurtUntil - Time.time) / .48f);
        for (int i = 0; i < 4; i++)
        {
            Vector2 axis = i == 0 ? Vector2.up : i == 1 ? Vector2.right :
                i == 2 ? Vector2.down : Vector2.left;
            Vector2 side = Vector2.Perpendicular(axis);
            if (pain > 0)
            {
                Vector2 edge = Vector2.Scale(axis, half);
                Strip(mesh, edge, edge * .82f, Vector2.Scale(side, half),
                    new Color(.95f, .04f, .08f, .58f * pain), new Color(.95f, .04f, .08f, 0));
            }
            if (Time.time < shotUntil)
            {
                float kick = (shotUntil - Time.time) / .105f;
                Vector2 from = aim + axis * (15 + kick * 9);
                Color flash = new Color(1, .86f, .52f, kick);
                Strip(mesh, from, from + axis * 7, side * 1.5f, flash, flash);
            }
            if (!ShowingHit) continue;
            Vector2 diagonal = (axis + side).normalized;
            Color mark = kill ? new Color(1, .34f, .15f) : Color.white;
            mark.a = Mathf.Clamp01((hitUntil - Time.time) / .09f);
            Vector2 inner = aim + diagonal * 13, outer = aim + diagonal * (kill ? 30 : 23);
            Vector2 normal = Vector2.Perpendicular(diagonal);
            Color shadow = new Color(0, 0, 0, .7f * mark.a);
            Strip(mesh, inner, outer, normal * 3, shadow, shadow);
            Strip(mesh, inner, outer, normal * (kill ? 2 : 1.5f), mark, mark);
        }
        for (int i = 0; i < nearest.Length; i++)
        {
            if (nearest[i] <= 0) continue;
            Vector2 dir = directions[i];
            float edge = Mathf.Max(Mathf.Abs(dir.x) / (half.x - 22), Mathf.Abs(dir.y) / (half.y - 22));
            Vector2 point = dir / edge;
            Color warning = nearest[i] < 16 * 16 ? new Color(1, .26f, .09f) : new Color(1, .77f, .17f);
            Vector2 side = Vector2.Perpendicular(dir) * 11;
            int n = mesh.currentVertCount;
            mesh.AddVert(point, warning, Vector2.zero);
            mesh.AddVert(point - dir * 20 + side, warning, Vector2.zero);
            mesh.AddVert(point - dir * 20 - side, warning, Vector2.zero);
            mesh.AddTriangle(n, n + 1, n + 2);
        }
        if (pain <= 0 || AttackDirection == Vector2.zero) return;
        Vector2 tip = AttackDirection * 124;
        Vector2 wing = Vector2.Perpendicular(AttackDirection) * 20;
        Color arrow = new Color(1, .15f, .08f, Mathf.Min(1, pain * 2));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 tail = AttackDirection * 108 + wing * sign;
            Strip(mesh, tip, tail, Vector2.Perpendicular(tail - tip).normalized * 3, arrow, arrow);
        }
    }
}
