using UnityEngine;

public class WaterBottle : MonoBehaviour
{
    public float staminaBoost = 20f;
    private bool collected;

    public void Configure(float amount)
    {
        staminaBoost = Mathf.Max(0f, amount);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        SupRaceBot bot = other.GetComponentInParent<SupRaceBot>();
        if (bot != null)
        {
            if (!bot.IsActiveRacer) return;
            collected = true;
            bot.AddStamina(staminaBoost);
            Destroy(gameObject);
            return;
        }

        if (!other.CompareTag("Player")) return;
        Stamina stamina = other.GetComponent<Stamina>();
        if (stamina == null) stamina = other.GetComponentInParent<Stamina>();
        if (stamina == null) return;

        collected = true;
        stamina.AddStamina(staminaBoost);
        SupPortraitGameUI.ShowPickupReward("+" + Mathf.RoundToInt(staminaBoost) + " SP");
        Destroy(gameObject);
    }
}
