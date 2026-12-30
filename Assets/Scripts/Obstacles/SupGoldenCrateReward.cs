using UnityEngine;

public class SupGoldenCrateReward : MonoBehaviour
{
    private const int MoneyReward = 100;
    private bool collected;

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        // The rare golden crate is a player reward, not a bot pickup.
        if (other.GetComponentInParent<SupRaceBot>() != null) return;
        if (!other.CompareTag("Player")) return;

        Stamina stamina = other.GetComponentInParent<Stamina>();
        if (stamina == null) return;

        collected = true;
        stamina.AddStamina(stamina.MaxSP);
        SupRunState.EarnMoney(MoneyReward);

        EnvironmentAudioController audio = other.GetComponentInParent<EnvironmentAudioController>();
        if (audio != null) audio.MoneySack();

        SupPortraitGameUI.ShowPickupReward(
            "МЕГА-СЮРПРИЗ • СИЛЫ ПОЛНЫ • +" + MoneyReward + " МОНЕТ");
        Destroy(gameObject);
    }
}
