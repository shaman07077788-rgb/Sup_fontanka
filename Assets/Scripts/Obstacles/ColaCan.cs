using UnityEngine;

public class ColaCan : MonoBehaviour
{
    [SerializeField] private float staminaBoost = 20f;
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
        float previousStamina = stamina.SP;
        stamina.AddStamina(staminaBoost);
        float restored = Mathf.Max(0f, stamina.SP - previousStamina);
        EnvironmentAudioController audio = other.GetComponent<EnvironmentAudioController>();
        if (audio == null) audio = other.GetComponentInParent<EnvironmentAudioController>();
        if (audio != null) audio.ColaCan();

        string message = "СИЛЫ НЕ ИЗМЕНИЛИСЬ";
        if (previousStamina >= stamina.MaxSP - 0.01f)
            message = "СИЛЫ УЖЕ ПОЛНЫ";
        else if (restored > 0.01f)
            message = "+" + restored.ToString("0.#").Replace('.', ',') + " SP";
        SupPortraitGameUI.ShowPickupReward(message);
        Destroy(gameObject);
    }
}
