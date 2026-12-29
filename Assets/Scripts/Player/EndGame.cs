using TMPro;
using UnityEngine;
using UnityEngine.Audio;

public class EndGame : MonoBehaviour
{
    [SerializeField] private GameObject failPanel;
    [SerializeField] private GameObject successPanel;
    [SerializeField] private AudioSource inGameAudio;
    [SerializeField] private AudioMixer inGameSoundsAM;
    [SerializeField] private TMP_Text endText;
    [SerializeField] private TMP_Text endScore;
    [SerializeField] private TMP_Text endTime;
    [SerializeField] private TMP_Text playerName;
    [SerializeField] private float delay = 3f;

    private static bool _success;

    public static bool HasEnded { get; private set; }

    public static bool Success
    {
        get { return _success; }
        set { _success = value; }
    }

    private void Start()
    {
        HasEnded = false;
        Success = false;
        if (inGameSoundsAM != null)
            inGameSoundsAM.SetFloat("InGameSoundsVolume", 0f);
    }

    public void GameFail()
    {
        if (HasEnded) return;
        HasEnded = true;
        Success = false;
        GameSettings.IsPlaying = false;
        StopAudio();
        if (failPanel != null) failPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void GameComplete()
    {
        if (HasEnded) return;
        HasEnded = true;
        Success = true;
        GameSettings.IsPlaying = false;

        if (endText != null && endScore != null && endTime != null)
            endText.text += "\n" + endScore.text + "\n" + endTime.text;

        StopAudio();
        if (successPanel != null) successPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void StopAudio()
    {
        if (inGameAudio != null) inGameAudio.Stop();
        if (inGameSoundsAM != null)
            inGameSoundsAM.SetFloat("InGameSoundsVolume", -80f);
    }

    public void ResetForNewRun()
    {
        CancelInvoke();
        HasEnded = false;
        Success = false;
        GameSettings.IsPlaying = true;
        Time.timeScale = 1f;
        if (failPanel != null) failPanel.SetActive(false);
        if (successPanel != null) successPanel.SetActive(false);
        if (inGameSoundsAM != null)
            inGameSoundsAM.SetFloat("InGameSoundsVolume", 0f);
    }

    public void PlayerDeath()
    {
        if (HasEnded) return;
        if (SupRunSession.Instance != null)
        {
            SupRunSession.Instance.RequestPlayerDeath();
            return;
        }

        string callFunc = Success ? "GameComplete" : "GameFail";
        Invoke(callFunc, Success ? 3f : delay);
    }
}
