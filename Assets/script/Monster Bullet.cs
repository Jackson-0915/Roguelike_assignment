using UnityEngine;

public class MonsterBullet : MonoBehaviour
{
    public float speed = 10f;
    public int damage = 10;
    public float lifeTime = 3f;
    private bool hasHit;

    void Start() => Destroy(gameObject, lifeTime);

    void Update() => transform.Translate(Vector3.forward * speed * Time.deltaTime);

    void OnTriggerEnter(Collider other)
    {
        if (hasHit || other.GetComponentInParent<MonsterMovement>() != null || other.CompareTag("Enemy"))
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null && other.isTrigger) return;
        hasHit = true;
        if (player != null) player.TakeDamage(damage);
        Destroy(gameObject);
    }
}
