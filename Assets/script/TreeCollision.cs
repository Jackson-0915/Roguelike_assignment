using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// The level uses a separate floor mesh, so Terrain does not have a TerrainCollider.
// Reuse trunk shapes without instantiating the rendered trees or grass a second time.
[RequireComponent(typeof(Terrain))]
public sealed class TreeCollision : MonoBehaviour
{
    public Transform placedTrees;
    private readonly HashSet<Collider> trunkShapes = new HashSet<Collider>();
    readonly Dictionary<int, GameObject> roots = new Dictionary<int, GameObject>();
    readonly Dictionary<Collider, int> ids = new Dictionary<Collider, int>();
    readonly HashSet<int> cut = new HashSet<int>();
    readonly Collider[] nearby = new Collider[48];
    TreeInstance[] originalTrees;
    TerrainData runtimeData;
    public IEnumerable<int> Harvested => cut;
    public bool HasTree(int id) => roots.ContainsKey(id);

    public bool FindTree(Vector3 from, out int id)
    {
        id = 0;
        float best = 2.65f;
        int count = Physics.OverlapSphereNonAlloc(from, best, nearby, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var collider = nearby[i];
            if (!ids.TryGetValue(collider, out int candidate) || cut.Contains(candidate)) continue;
            Vector3 delta = collider.transform.position - from;
            if (Mathf.Abs(delta.y) > 4) continue;
            delta.y = 0;
            float distance = delta.magnitude;
            if (distance > best) continue;
            if (!Physics.Raycast(from, delta, out var hit, distance + .25f,
                Physics.AllLayers, QueryTriggerInteraction.Ignore) || hit.collider != collider) continue;
            best = distance;
            id = candidate;
        }
        return id != 0;
    }

    public bool Harvest(int id)
    {
        if (!roots.TryGetValue(id, out var root) || !cut.Add(id)) return false;
        root.SetActive(false);
        if (id > 0) UpdateTerrain();
        return true;
    }

    public void RestoreTrees(List<int> removed)
    {
        if (removed == null && cut.Count == 0 || removed != null && cut.SetEquals(removed)) return;
        cut.Clear();
        if (removed != null) cut.UnionWith(removed);
        foreach (var pair in roots) pair.Value.SetActive(!cut.Contains(pair.Key));
        UpdateTerrain();
    }

    void UpdateTerrain()
    {
        var terrain = GetComponent<Terrain>();
        if (runtimeData == null)
        {
            runtimeData = Instantiate(terrain.terrainData);
            terrain.terrainData = runtimeData;
        }
        var remaining = new List<TreeInstance>(originalTrees.Length);
        for (int i = 0; i < originalTrees.Length; i++)
            if (!cut.Contains(i + 1)) remaining.Add(originalTrees[i]);
        runtimeData.SetTreeInstances(remaining.ToArray(), false);
        terrain.Flush();
    }

    void OnDestroy()
    {
        if (runtimeData != null) Destroy(runtimeData);
    }

    void Awake()
    {
        var terrain = GetComponent<Terrain>();
        // Grass beyond the top-down camera's farthest visible ground adds no detail.
        terrain.detailObjectDistance = Mathf.Min(terrain.detailObjectDistance, 48f);
        TerrainData data = terrain.terrainData;
        TreePrototype[] prototypes = data.treePrototypes;
        var trunks = new CapsuleCollider[prototypes.Length];
        var isTree = new bool[prototypes.Length];
        for (int i = 0; i < prototypes.Length; i++)
        {
            GameObject model = prototypes[i].prefab;
            if (model != null && model.name.StartsWith("NHP_Tree_"))
            {
                isTree[i] = true;
                trunks[i] = model.GetComponentInChildren<CapsuleCollider>(true);
            }
        }

        // Positive ids refer to original terrain slots. Negative ids are scene siblings.
        originalTrees = data.treeInstances;
        for (int i = 0; i < originalTrees.Length; i++)
        {
            var tree = originalTrees[i];
            CapsuleCollider source = trunks[tree.prototypeIndex];
            if (!isTree[tree.prototypeIndex]) continue;
            var trunk = new GameObject("Terrain trunk");
            trunk.transform.SetParent(transform, false);
            trunk.transform.localPosition = Vector3.Scale(tree.position, data.size);
            trunk.transform.localRotation = Quaternion.Euler(0f, tree.rotation * Mathf.Rad2Deg, 0f);
            var shape = trunk.AddComponent<CapsuleCollider>();
            Vector3 center = source != null ? source.center : Vector3.up;
            shape.center = Vector3.Scale(center, new Vector3(tree.widthScale, tree.heightScale, tree.widthScale));
            shape.height = (source != null ? source.height : 2f) * tree.heightScale;
            shape.radius = (source != null ? source.radius : 0.2f) * tree.widthScale;
            AddObstacle(shape);
            roots.Add(i + 1, trunk);
            ids.Add(shape, i + 1);
        }

        if (placedTrees == null) return;
        foreach (Transform tree in placedTrees)
        {
            CapsuleCollider shape = tree.GetComponentInChildren<CapsuleCollider>();
            if (shape == null)
            {
                shape = tree.gameObject.AddComponent<CapsuleCollider>();
                shape.center = Vector3.up * 0.85f;
                shape.height = 1.8f;
                shape.radius = 0.16f;
            }
            AddObstacle(shape);
            int id = -tree.GetSiblingIndex() - 1;
            roots.Add(id, tree.gameObject);
            ids.Add(shape, id);
        }
    }

    // Older saves can put an actor inside a tree that was previously passable.
    // Use the same floor as the actor and leave normal contact within skin width alone.
    public Vector3 ClearSavedPosition(Vector3 position, float centerHeight, float radius)
    {
        Vector3 center = position + Vector3.up * centerHeight;
        bool blocked = false;
        foreach (var other in Physics.OverlapSphere(center, radius - 0.08f, Physics.AllLayers,
            QueryTriggerInteraction.Ignore))
        {
            if (trunkShapes.Contains(other)) { blocked = true; break; }
        }
        if (!blocked) return position;

        for (int ring = 1; ring <= 6; ring++)
        {
            for (int i = 0; i < 12; i++)
            {
                Vector3 sample = center + Quaternion.Euler(0, 30 * i, 0) * Vector3.forward * (ring * 0.5f);
                if (!NavMesh.SamplePosition(sample, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                Vector3 test = hit.position + Vector3.up;
                if (!Physics.CheckSphere(test, radius, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                    return hit.position + Vector3.up * (1f - centerHeight);
            }
        }
        return position;
    }

    void AddObstacle(CapsuleCollider trunk)
    {
        // The walkable floor is a separate mesh and can sit above or below
        // the tree pivot. Keep the cylindrical section across the player's feet.
        Vector3 scale = trunk.transform.lossyScale;
        float bottom = Mathf.Min(trunk.center.y - trunk.height * 0.5f, -1f / scale.y);
        float top = Mathf.Max(trunk.center.y + trunk.height * 0.5f, 2.5f / scale.y);
        trunk.center = new Vector3(trunk.center.x, (top + bottom) * 0.5f, trunk.center.z);
        trunk.height = top - bottom;
        // Leave room for the visible root flare and the controller's skin.
        float widthScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        if (widthScale > 0f)
            trunk.radius = Mathf.Max(trunk.radius * 1.25f, 0.4f / widthScale);
        trunk.enabled = true;
        trunk.isTrigger = false;
        trunkShapes.Add(trunk);
        var obstacle = trunk.GetComponent<NavMeshObstacle>();
        if (obstacle == null) obstacle = trunk.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Capsule;
        obstacle.center = trunk.center;
        obstacle.radius = trunk.radius;
        obstacle.height = trunk.height;
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;
    }
}
