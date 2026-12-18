using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class MonsterBullet : MonoBehaviour
{
    public float speed = 10f;
    public int damage = 10;
    public float lifeTime = 3f;
    private bool hasHit;
    private BoxCollider hitBox;

    void Awake() => hitBox = GetComponent<BoxCollider>();

    void Start() => Destroy(gameObject, lifeTime);

    void Update()
    {
        if (hasHit || Time.deltaTime <= 0f) return;
        Collider hit = CombatPath.Sweep<PlayerHealth>(hitBox, speed * Time.deltaTime);
        if (hit != null) OnTriggerEnter(hit);
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasHit || other.GetComponentInParent<MonsterMovement>() != null || other.CompareTag("Enemy"))
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player != null && !player.CanBeHitByProjectile(other)) return;
        if (player == null && !CombatPath.IsCover(other)) return;
        hasHit = true;
        if (player != null) player.TakeDamage(damage, -transform.forward);
        Destroy(gameObject);
    }
}
