using UnityEngine;
using UnityEngine.Events;

public class Damageable : MonoBehaviour
{
    [SerializeField] private UnityEvent<float> DamageGot;

    private Health health;
    private Obstacle lastObstacle;
    private float nextDamageTime;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnTriggerEnter(Collider other)
    {
        TryGetDamage(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryGetDamage(collision.collider);
    }

    private void TryGetDamage(Collider other)
    {
        if (other == null) return;

        Obstacle obstacle = other.GetComponentInParent<Obstacle>();
        if (obstacle == null || obstacle.Damage <= 0f) return;

        // Some prefabs contain both trigger and solid colliders. Count one contact once.
        if (obstacle == lastObstacle && Time.time < nextDamageTime) return;
        lastObstacle = obstacle;
        nextDamageTime = Time.time + 0.35f;

        if (health == null) health = GetComponent<Health>();
        if (health != null)
            health.GetDamage(obstacle.Damage);
        else
            DamageGot?.Invoke(obstacle.Damage);
    }
}
