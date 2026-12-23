using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Damageable : MonoBehaviour
{
    [SerializeField] private UnityEvent<float> DamageGot;

    private readonly HashSet<Obstacle> contactedObstacles = new HashSet<Obstacle>();
    private Health health;
    private Stamina stamina;
    private PersRBController movement;

    private void Awake()
    {
        health = GetComponent<Health>();
        stamina = GetComponent<Stamina>();
        movement = GetComponent<PersRBController>();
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
        if (obstacle == null || !contactedObstacles.Add(obstacle)) return;

        // One physical item produces one contact effect, even with trigger and solid colliders.
        if (health == null) health = GetComponent<Health>();
        if (obstacle.Damage > 0f)
        {
            if (health != null)
                health.GetDamage(obstacle.Damage);
            else
                DamageGot?.Invoke(obstacle.Damage);
        }

        if (obstacle.StaminaDamage > 0f)
        {
            if (stamina == null) stamina = GetComponent<Stamina>();
            if (stamina != null) stamina.LoseStamina(obstacle.StaminaDamage);
        }

        if (movement == null) movement = GetComponent<PersRBController>();
        if (movement != null)
        {
            movement.ApplyObstacleImpact(
                obstacle.MovementMultiplier,
                obstacle.SlowdownDuration,
                obstacle.PushSpeed,
                obstacle.transform.position);
        }
    }
}
