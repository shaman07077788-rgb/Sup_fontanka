using UnityEngine;

public class MoneySack : MonoBehaviour
{
    public int scoreBoost = 100;

    private bool collected;

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        Score playerScore = other.GetComponentInParent<Score>();
        if (playerScore == null || !playerScore.gameObject.CompareTag("Player")) return;

        collected = true;
        playerScore.AddScore(scoreBoost);
        SupRunState.EarnMoney(scoreBoost);

        EnvironmentAudioController audio = other.GetComponentInParent<EnvironmentAudioController>();
        if (audio != null) audio.MoneySack();
        Destroy(gameObject);
    }
}
