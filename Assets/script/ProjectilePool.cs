using System.Collections.Generic;
using UnityEngine;

// Each scene and prefab owns its own reserve. Inactive rounds leave physics immediately.
public class ProjectilePool : MonoBehaviour
{
    static ProjectilePool current;
    readonly ParticleSystem[] sparks = new ParticleSystem[16];
    int cursor;
    float nextSpark;

    public static void Impact(GameObject prefab, Vector3 point, Quaternion rotation)
    {
        if (current == null) current = new GameObject("Projectile pool").AddComponent<ProjectilePool>();
        // Shotgun pellet damage is independent of the visual burst budget.
        if (Time.time < current.nextSpark) return;
        current.nextSpark = Time.time + .0375f;
        int index = current.cursor++ % current.sparks.Length;
        var burst = current.sparks[index];
        if (burst == null)
        {
            var instance = Instantiate(prefab, point, rotation, current.transform);
            if (!instance.TryGetComponent(out burst)) { Destroy(instance, 2); return; }
            var main = burst.main;
            main.stopAction = ParticleSystemStopAction.None;
            current.sparks[index] = burst;
        }
        burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        burst.transform.SetPositionAndRotation(point, rotation);
        burst.Play(true);
    }
    readonly Dictionary<GameObject, Stack<GameObject>> reserves = new Dictionary<GameObject, Stack<GameObject>>();
    readonly Dictionary<GameObject, Stack<GameObject>> active = new Dictionary<GameObject, Stack<GameObject>>();

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (current == null) current = new GameObject("Projectile pool").AddComponent<ProjectilePool>();
        if (!current.reserves.TryGetValue(prefab, out var reserve))
        {
            reserve = new Stack<GameObject>();
            current.reserves.Add(prefab, reserve);
        }
        GameObject round = null;
        while (round == null && reserve.Count > 0) round = reserve.Pop();
        if (round == null)
        {
            round = Instantiate(prefab, position, rotation, current.transform);
            if (round.TryGetComponent<Renderer>(out var renderer))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
        else
        {
            round.transform.SetPositionAndRotation(position, rotation);
            round.SetActive(true);
        }
        current.active.Add(round, reserve);
        return round;
    }

    public static void Release(GameObject round)
    {
        if (!round.activeSelf) return;
        round.SetActive(false);
        if (current != null && current.active.TryGetValue(round, out var reserve))
        {
            current.active.Remove(round);
            if (reserve.Count < 96)
            {
                reserve.Push(round);
                return;
            }
        }
        Destroy(round);
    }
}
