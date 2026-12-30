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

    public void ResetForNewRun()
    {
        contactedObstacles.Clear();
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
        if (other.GetComponentInParent<SupGoldenCrateReward>() != null) return;

        Obstacle obstacle = other.GetComponentInParent<Obstacle>();
        if (obstacle == null || !contactedObstacles.Add(obstacle)) return;

        // One physical item produces one contact effect, even with trigger and solid colliders.
        if (health == null) health = GetComponent<Health>();
        if (stamina == null) stamina = GetComponent<Stamina>();
        if (movement == null) movement = GetComponent<PersRBController>();

        float previousHealth = health != null ? health.HP : 0f;
        float previousStamina = stamina != null ? stamina.SP : 0f;
        bool damageEventUsed = false;

        if (obstacle.Damage > 0f)
        {
            if (health != null)
                health.GetDamage(obstacle.Damage);
            else if (DamageGot != null)
            {
                DamageGot.Invoke(obstacle.Damage);
                damageEventUsed = true;
            }
        }

        if (obstacle.StaminaDamage > 0f && stamina != null)
            stamina.LoseStamina(obstacle.StaminaDamage);

        if (movement != null)
        {
            movement.ApplyObstacleImpact(
                obstacle.MovementMultiplier,
                obstacle.SlowdownDuration,
                obstacle.PushSpeed,
                obstacle.transform.position);
        }

        List<string> effects = new List<string>();
        float healthLoss = health != null
            ? Mathf.Max(0f, previousHealth - health.HP)
            : (damageEventUsed ? obstacle.Damage : 0f);
        float staminaLoss = stamina != null
            ? Mathf.Max(0f, previousStamina - stamina.SP)
            : 0f;

        if (healthLoss > 0.01f)
            effects.Add("−" + healthLoss.ToString("0.#").Replace('.', ',') + " HP");
        if (staminaLoss > 0.01f)
            effects.Add("−" + staminaLoss.ToString("0.#").Replace('.', ',') + " SP");
        if (movement != null && obstacle.SlowdownDuration > 0f && obstacle.MovementMultiplier < 1f)
            effects.Add("ЗАМЕДЛЕНИЕ " +
                obstacle.SlowdownDuration.ToString("0.#").Replace('.', ',') + " С");
        if (effects.Count == 0 && movement != null && obstacle.PushSpeed > 0f)
            effects.Add("ТОЛЧОК");

        if (effects.Count > 0)
            SupPortraitGameUI.ShowPickupReward(string.Join(" • ", effects.ToArray()));
    }
}
