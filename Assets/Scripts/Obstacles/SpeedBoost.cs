using UnityEngine;

public class SpeedBoostBottle : MonoBehaviour
{
    [SerializeField] private float speedMultiplier = 2.0f;
    [SerializeField] private float boostDuration = 5.0f;
    private bool collected;

    public void Configure(float multiplier, float duration)
    {
        speedMultiplier = Mathf.Max(1f, multiplier);
        boostDuration = Mathf.Max(0f, duration);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        SupRaceBot bot = other.GetComponentInParent<SupRaceBot>();
        if (bot != null)
        {
            if (!bot.IsActiveRacer) return;
            collected = true;
            bot.ApplySpeedBoost(speedMultiplier, boostDuration);
            Destroy(gameObject);
            return;
        }

        if (!other.CompareTag("Player")) return;
        PersRBController controller = other.GetComponent<PersRBController>();
        if (controller == null) controller = other.GetComponentInParent<PersRBController>();
        if (controller == null) return;

        collected = true;
        controller.ApplySpeedBoost(speedMultiplier, boostDuration);

        EnvironmentAudioController audio = other.GetComponent<EnvironmentAudioController>();
        if (audio == null) audio = other.GetComponentInParent<EnvironmentAudioController>();
        if (audio != null) audio.BoosterBottle();

        string multiplierText = speedMultiplier.ToString("0.#").Replace('.', ',');
        string durationText = boostDuration.ToString("0.#").Replace('.', ',');
        SupPortraitGameUI.ShowPickupReward(
            "УСКОРЕНИЕ ×" + multiplierText + " НА " + durationText + " С");
        Destroy(gameObject);
    }
}
