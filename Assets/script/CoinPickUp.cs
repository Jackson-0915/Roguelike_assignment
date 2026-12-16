using UnityEngine;

public class CoinPickUp : MonoBehaviour
{
    public const int BaseValue = 5;
    const float MergeDistance = 1.5f;
    static readonly Collider[] Nearby = new Collider[32];

    public int Value { get; private set; } = BaseValue;
    public bool Collected { get; private set; }

    public static void Drop(GameObject prefab, Vector3 position, int value = BaseValue)
    {
        // Consolidate piles only when they are on the same side of cover.
        int count = Physics.OverlapSphereNonAlloc(position, MergeDistance, Nearby,
            Physics.AllLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            if (!Nearby[i].TryGetComponent<CoinPickUp>(out var pile) || pile.Collected) continue;
            Vector3 other = pile.transform.position;
            if ((other - position).sqrMagnitude > MergeDistance * MergeDistance ||
                CombatPath.Blocked(position, other)) continue;
            pile.Value += value;
            return;
        }

        var drop = Instantiate(prefab, position, Quaternion.identity);
        drop.GetComponent<CoinPickUp>().Value = value;
    }

    void OnTriggerEnter(Collider other)
    {
        if (Collected || UICoinsAmount.Instance == null) return;
        var player = other.GetComponentInParent<PlayerHealth>();
        if (player == null) return;

        Collected = true;
        UICoinsAmount.Instance.AddCoin(Value);
        player.Heal(4f * Value / BaseValue);
        Destroy(gameObject);
    }
}
