using UnityEngine;

public class CoinPickUp : MonoBehaviour
{
    public const int BaseValue = 5;
    const float MergeDistance = 1.5f;
    const float MagnetRadius = 3.25f;
    static PlayerHealth target;
    float speed;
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

    void FixedUpdate()
    {
        if (Collected || GameManager.IsGameplayBlocked) return;
        if (target == null) target = FindObjectOfType<PlayerHealth>();
        if (target == null) return;
        Vector3 from = transform.position, to = target.transform.position;
        float distance = (to - from).sqrMagnitude;
        if (distance > MagnetRadius * MagnetRadius || CombatPath.Blocked(from, to))
        {
            speed = 0;
            return;
        }
        if (distance <= .6f * .6f)
        {
            Collect(target);
            return;
        }
        speed = Mathf.MoveTowards(speed, 21f, 95f * Time.fixedDeltaTime);
        transform.position = Vector3.MoveTowards(from, to, (6f + speed) * Time.fixedDeltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (Collected || GameManager.IsGameplayBlocked) return;
        var player = other.GetComponentInParent<PlayerHealth>();
        if (player != null && !CombatPath.Blocked(transform.position, player.transform.position))
            Collect(player);
    }

    void Collect(PlayerHealth player)
    {
        if (UICoinsAmount.Instance == null || player.currentHealth <= 0) return;
        Collected = true;
        UICoinsAmount.Instance.AddCoin(Value);
        GameManager.RecordPickup(Value);
        float before = player.currentHealth;
        player.Heal(4f * Value / BaseValue);
        CombatFeedback.Current?.Collect(Value, player.currentHealth - before);
        Destroy(gameObject);
    }
}
