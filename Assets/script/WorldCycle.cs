using TMPro;
using UnityEngine;

// All phases are derived from saved survival time. No coroutines or extra clocks.
public class WorldCycle : MonoBehaviour
{
    public enum Weather { Clear, Rain, Fog, Storm }
    public static WorldCycle Current { get; private set; }
    public int Seed { get; private set; }
    public int LampMode { get; private set; } // 0 automatic, 1 on, 2 off
    public float SightRange { get; private set; } = 100;
    public Weather Conditions { get; private set; }
    public Light Lamp { get; private set; }
    public ParticleSystem Rain { get; private set; }

    timer clock;
    Transform player;
    Light sun;
    LightShadows clearShadows;
    Color sunlight, sky, horizon, ground, fog;
    float intensity, fogStart, fogEnd;
    Quaternion noon;
    Material drops;
    TextMeshProUGUI label;
    int lastSecond = -1;
    static readonly string[] Phases = { "DAY", "DUSK", "NIGHT", "DAWN" };
    static readonly string[] Names = { "Clear", "Rain", "Fog", "Storm" };

    public void Setup(GameManager game)
    {
        Current = this;
        clock = game.timerScript;
        player = game.upgradeManager.playerMovement.transform;
        sun = RenderSettings.sun;
        sunlight = sun.color;
        clearShadows = sun.shadows;
        intensity = sun.intensity;
        noon = sun.transform.rotation;
        sky = RenderSettings.ambientSkyColor;
        horizon = RenderSettings.ambientEquatorColor;
        ground = RenderSettings.ambientGroundColor;
        fog = RenderSettings.fogColor;
        fogStart = RenderSettings.fogStartDistance;
        fogEnd = RenderSettings.fogEndDistance;
        Lamp = new GameObject("Flashlight").AddComponent<Light>();
        Lamp.transform.SetParent(player, false);
        Lamp.transform.localPosition = new Vector3(.16f, .52f, .38f);
        Lamp.transform.localRotation = Quaternion.Euler(12, 0, 0);
        Lamp.type = LightType.Spot;
        Lamp.renderMode = LightRenderMode.ForcePixel;
        Lamp.color = new Color(1, .92f, .75f);
        Lamp.range = 19;
        Lamp.spotAngle = 46;
        Lamp.innerSpotAngle = 24;
        Lamp.intensity = 4.2f;
        Lamp.shadows = LightShadows.Hard;
        Lamp.shadowResolution = UnityEngine.Rendering.LightShadowResolution.Low;
        CreateRain();
        label = GameManager.Panel(game.upgradeManager.crosshairUI.transform.parent, "Forecast",
            Vector2.one, new Vector2(-234, -63), new Vector2(420, 90), 26);
        Restore(System.Environment.TickCount, 0);
    }

    void CreateRain()
    {
        Rain = new GameObject("Rain").AddComponent<ParticleSystem>();
        Rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = Rain.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = .72f;
        main.startSpeed = 0;
        main.startSize = .035f;
        main.startColor = new Color(.63f, .76f, .9f, .32f);
        main.maxParticles = 1500;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var shape = Rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(56, .5f, 40);
        var velocity = Rain.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = -4;
        velocity.y = -24;
        var renderer = Rain.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = .022f;
        renderer.lengthScale = 1;
        drops = new Material(Shader.Find("Sprites/Default"));
        renderer.sharedMaterial = drops;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        if (drops != null) Destroy(drops);
    }

    public void Restore(int seed, int mode)
    {
        Seed = seed;
        LampMode = mode;
        lastSecond = -1;
        Rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        Refresh();
    }

    void LateUpdate()
    {
        label.transform.parent.gameObject.SetActive(!GameManager.IsGameplayBlocked);
        if (GameManager.IsGameplayBlocked) return;
        if (Input.GetKeyDown(KeyCode.F)) SetLamp(Lamp.enabled ? 2 : 1);
        if (Input.GetKeyDown(KeyCode.G)) SetLamp(0);
        Refresh();
    }

    public void SetLamp(int mode)
    {
        if (GameManager.IsGameplayBlocked) return;
        LampMode = mode;
        lastSecond = -1;
        Refresh();
    }

    // A new permutation each day. Clear skies always give the player time to prepare.
    Weather Forecast(int slot)
    {
        if (slot <= 0 || slot % 4 == 0) return Weather.Clear;
        uint mix = unchecked((uint)(Seed + slot / 4 * 7919));
        int index = (int)(mix % 3) + (slot % 4 - 1) * ((mix & 4) == 0 ? 1 : 2);
        return (Weather)(1 + index % 3);
    }

    public void Refresh()
    {
        float time = clock.currentSurvivalTime;
        float t = time % 300;
        int phase = t < 180 ? 0 : t < 210 ? 1 : t < 270 ? 2 : 3;
        float night = Mathf.SmoothStep(0, 1, (t - 180) / 30) - Mathf.SmoothStep(0, 1, (t - 270) / 30);
        float amber = 4 * night * (1 - night);
        int slot = Mathf.FloorToInt(time / 75);
        Conditions = Forecast(slot);
        Weather previous = Forecast(slot - 1);
        float blend = Mathf.SmoothStep(0, 1, time % 75 / 6);
        float Weight(Weather w) => (previous == w ? 1 - blend : 0) + (Conditions == w ? blend : 0);
        float mist = Weight(Weather.Fog), storm = Weight(Weather.Storm);
        float rain = Weight(Weather.Rain) + storm;
        float cloud = .23f * rain + .18f * storm + .15f * mist;
        // One soft lightning pulse at a time, no rapid full-screen flashes.
        float flash = storm * Mathf.Max(0, 1 - Mathf.Abs(time % 17 - 8) / .38f);
        // Diffuse overcast light does not need a directional shadow map.
        var shadows = storm > .85f ? LightShadows.None : clearShadows;
        if (sun.shadows != shadows) sun.shadows = shadows;
        sun.intensity = intensity * (Mathf.Lerp(1 - cloud, .43f - .12f * cloud, night) + flash * .5f);
        sun.color = Color.Lerp(Color.Lerp(sunlight, new Color(.59f, .73f, 1), night),
            new Color(1, .57f, .28f), amber);
        sun.transform.rotation = Quaternion.AngleAxis(48 * Mathf.Sin(t * Mathf.PI / 150), Vector3.up) * noon;
        RenderSettings.ambientSkyColor = Color.Lerp(sky * (1 - cloud), new Color(.31f, .39f, .6f), night);
        RenderSettings.ambientEquatorColor = Color.Lerp(horizon, new Color(.25f, .31f, .47f), night);
        RenderSettings.ambientGroundColor = Color.Lerp(ground, new Color(.17f, .21f, .35f), night);
        RenderSettings.fogColor = Color.Lerp(Color.Lerp(fog, new Color(.52f, .6f, .67f), rain + mist),
            new Color(.14f, .21f, .36f), night);
        RenderSettings.fogStartDistance = Mathf.Lerp(Mathf.Lerp(fogStart, 10, night), 14, mist);
        RenderSettings.fogEndDistance = 1 / ((1 - mist - rain) / Mathf.Lerp(fogEnd, 80, night)
            + mist / 35 + rain / Mathf.Lerp(78, 62, night));
        SightRange = mist > 0 ? Mathf.Lerp(10.5f, 6.5f, mist) : 100f;
        Lamp.enabled = LampMode == 1 || (LampMode == 0 && (night >= .32f || mist > .45f || storm > .5f));
        Rain.transform.position = player.position + new Vector3(1, 13, 2);
        var emission = Rain.emission;
        emission.rateOverTime = 1050 * rain + 850 * storm;
        if (rain > 0 && !Rain.isPlaying) Rain.Play();
        if (rain == 0 && Rain.isPlaying) Rain.Stop();
        int second = Mathf.FloorToInt(time);
        if (second == lastSecond) return;
        lastSecond = second;
        string lamp = Lamp.enabled ? "ON" : "OFF";
        string mode = LampMode == 0 ? "AUTO" : "G Auto";
        string countdown = phase == 1 ? $"  {210 - (int)t}s" : "";
        label.text = $"<color=#FFD37A>{Phases[phase]} {second / 300 + 1}{countdown}</color>    {Names[(int)Conditions]}\n<size=80%>F  Light {lamp}    /    {mode}</size>";
    }
}
