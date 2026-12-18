using UnityEngine;

public static class CombatPath
{
    // Unity runs these queries synchronously on the main thread.
    static readonly RaycastHit[] buffer = new RaycastHit[64];

    public static bool IsCover(Collider collider)
    {
        if (collider.CompareTag("Wall") || collider.CompareTag("Ground")) return true;
        return !collider.isTrigger && !collider.CompareTag("Enemy") && !collider.CompareTag("Player") &&
            collider.GetComponentInParent<MonsterHealth>() == null &&
            collider.GetComponentInParent<PlayerHealth>() == null;
    }

    public static bool Blocked(Vector3 from, Vector3 to)
        => FirstCover(from, to) != null;

    // The line through a window is open to bullets but its sill blocks a melee swing.
    public static bool MeleeBlocked(Vector3 from, Vector3 to) =>
        Blocked(from, to) || Blocked(from - Vector3.up * .55f, to - Vector3.up * .55f);

    public static Collider FirstCover(Vector3 from, Vector3 to)
    {
        // Sight and melee use solid cover. Body hit triggers are only needed by projectile sweeps.
        Vector3 path = to - from;
        int count = Physics.RaycastNonAlloc(from, path.normalized, buffer, path.magnitude,
            Physics.AllLayers, QueryTriggerInteraction.Ignore);
        RaycastHit[] hits = buffer;
        if (count == buffer.Length)
        {
            hits = Physics.RaycastAll(from, path.normalized, path.magnitude,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }
        float nearest = float.PositiveInfinity;
        Collider result = null;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance >= nearest || !IsCover(hits[i].collider)) continue;
            nearest = hits[i].distance;
            result = hits[i].collider;
        }
        return result;
    }

    public static Collider Sweep<T>(BoxCollider box, float distance) where T : Component
    {
        Transform t = box.transform;
        Vector3 center = t.TransformPoint(box.center);
        Vector3 half = Vector3.Scale(box.size, t.lossyScale) * 0.5f;
        int count = Physics.BoxCastNonAlloc(center, half, t.forward, buffer, t.rotation,
            distance, Physics.AllLayers, QueryTriggerInteraction.Collide);
        RaycastHit[] hits = buffer;
        if (count == buffer.Length)
        {
            hits = Physics.BoxCastAll(center, half, t.forward, t.rotation, distance,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            count = hits.Length;
        }

        Collider nearest = null;
        float travel = distance;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider == box || hit.distance > travel) continue;
            bool cover = IsCover(hit.collider);
            if (!cover)
            {
                T target = hit.collider.GetComponentInParent<T>();
                if (target == null || (nearest != null && hit.distance == travel)) continue;
                if (target is PlayerHealth player && !player.CanBeHitByProjectile(hit.collider)) continue;
            }
            nearest = hit.collider;
            travel = hit.distance;
        }
        t.position += t.forward * travel;
        return nearest;
    }
}
