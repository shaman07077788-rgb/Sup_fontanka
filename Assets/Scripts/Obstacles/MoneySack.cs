using UnityEngine;

public class MoneySack : MonoBehaviour
{
    public int scoreBoost = 100;

    private bool collected;

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        SupRaceBot bot = other.GetComponentInParent<SupRaceBot>();
        if (bot != null)
        {
            if (!bot.IsActiveRacer) return;
            collected = true;
            bot.CollectMoney(scoreBoost);
            Destroy(gameObject);
            return;
        }

        Score playerScore = other.GetComponentInParent<Score>();
        if (playerScore == null || !playerScore.gameObject.CompareTag("Player")) return;

        collected = true;
        playerScore.AddScore(scoreBoost);
        SupRunState.EarnMoney(scoreBoost);

        EnvironmentAudioController audio = other.GetComponentInParent<EnvironmentAudioController>();
        if (audio != null) audio.MoneySack();
        SupPortraitGameUI.ShowPickupReward(
            "+" + scoreBoost + " МОНЕТ • +" + scoreBoost + " ОЧКОВ");
        Destroy(gameObject);
    }
}
