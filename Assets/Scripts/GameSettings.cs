using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using UnityEngine.UI;
using Unity.VisualScripting;
using TMPro;

public class GameSettings : MonoBehaviour
{
    private const string PortraitSoundKey = "SUP.Settings.SoundEnabled.v1";
    private const string AudioDefaultsKey = "SUP.Settings.AudioDefaults.v1";

    [SerializeField] private Toggle soundToggle;
    [SerializeField] private Toggle fullScreenToggle;
    [SerializeField] private TMP_Dropdown dropdown;    
    [SerializeField] private Slider sliderMain;
    [SerializeField] private Slider sliderMusic;
    [SerializeField] private Slider sliderSound;
    [SerializeField] private AudioMixer mainAM;
    [SerializeField] private AudioMixer musicAM;
    [SerializeField] private AudioMixer soundAM;
    [SerializeField] private AudioMixer inGameSoundsAM;
    [SerializeField] private int VolCoeff;

    private float mainAudioVolume;
    private float musicAudioVolume;
    private float soundAudioVolume;
    private int qualityValue;
    private bool fullScreenValue;
    private bool soundOnValue;

    static private bool _isPlaying;

    static public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            _isPlaying = value;
        }
    }

    void Start()
    {
        SetMixerVolume(mainAM, "masterVolume", mainAudioVolume);
        SetMixerVolume(musicAM, "musicVolume", musicAudioVolume);
        SetMixerVolume(soundAM, "soundVolume", soundAudioVolume);
        QualitySettings.SetQualityLevel(qualityValue);
        AudioListener.pause = !soundOnValue;
        Screen.fullScreen = fullScreenValue;

        // Привязка функции к изменению значения слайдера
        sliderMain?.onValueChanged.AddListener(MainAudioVolume);
        sliderMusic?.onValueChanged.AddListener(MusicAudioVolume);
        sliderSound?.onValueChanged.AddListener(SoundAudioVolume);

        dropdown?.onValueChanged.AddListener(Quality);

        soundToggle?.onValueChanged.AddListener(SoundOnToggle);
        fullScreenToggle?.onValueChanged.AddListener(FullScreenToggle);

        //qualityValue.onValueChanged.AddListener(Quality);
    }

    public void FullScreenToggle(bool toggle)
    {
        Screen.fullScreen = toggle;
        //Screen.fullScreen = !Screen.fullScreen;
        fullScreenValue = Screen.fullScreen;
        Debug.Log(Screen.fullScreen);
    }

    public void SoundOnToggle(bool toggle)
    {
        AudioListener.pause = !toggle;
        //AudioListener.pause = !AudioListener.pause;
        soundOnValue = !AudioListener.pause;
        Debug.Log("Звук " + !AudioListener.pause);
        Debug.Log("soundOnValue = " + soundOnValue);
    }

    public void SaveSlidersValue()
    {
        // Сохраняем значение слайдеров в PlayerPrefs
        PlayerPrefs.SetFloat("SliderMainValue", sliderMain.value);
        PlayerPrefs.SetFloat("SliderMusicValue", sliderMusic.value);
        PlayerPrefs.SetFloat("SliderSoundValue", sliderSound.value);
        Debug.Log("saved audio " + mainAudioVolume + ' ' + musicAudioVolume + ' ' + soundAudioVolume);
    }

    public void SaveDropdownValue()
    {
        PlayerPrefs.SetInt("DropdownValue", dropdown.value);
        Debug.Log("saved quality" + mainAudioVolume);
    }

    public void SaveTogglesValues()
    {
        soundOnValue = !AudioListener.pause;
        PlayerPrefs.SetInt("FullScreenValue", fullScreenValue ? 1 : 0);
        PlayerPrefs.SetInt("SoundOnValue", soundOnValue ? 1 : 0);
        PlayerPrefs.SetInt(PortraitSoundKey, soundOnValue ? 1 : 0);
        Debug.Log("saved toggles " + fullScreenValue + ' ' + soundOnValue);
    }

    //public void OnSceneChange(Scene scene, LoadSceneMode mode)
    //{
    //    // Сохраняем значение слайдера перед переходом к другой сцене
    //    SaveSliderMainValue();
    //}

    //Управление качеством
    public void Quality(int q)
    {
        QualitySettings.SetQualityLevel(q);
    }

    // Загрузка настроек
    void OnEnable()
    {
        bool restoreAudioDefaults = PlayerPrefs.GetInt(AudioDefaultsKey, 0) == 0;
        mainAudioVolume = PlayerPrefs.GetFloat("SliderMainValue", 1f);
        musicAudioVolume = PlayerPrefs.GetFloat("SliderMusicValue", 1f);
        soundAudioVolume = PlayerPrefs.GetFloat("SliderSoundValue", 1f);
        qualityValue = PlayerPrefs.GetInt("DropdownValue");
        soundOnValue = PlayerPrefs.HasKey(PortraitSoundKey)
            ? PlayerPrefs.GetInt(PortraitSoundKey, 1) == 1
            : PlayerPrefs.GetInt("SoundOnValue", 1) == 1;
        fullScreenValue = PlayerPrefs.GetInt("FullScreenValue") == 1;

        // Older versions saved zero volume and sound-off on a fresh install. Repair that once.
        if (restoreAudioDefaults)
        {
            mainAudioVolume = RestoreAudibleDefault(mainAudioVolume);
            musicAudioVolume = RestoreAudibleDefault(musicAudioVolume);
            soundAudioVolume = RestoreAudibleDefault(soundAudioVolume);
            PlayerPrefs.SetFloat("SliderMainValue", mainAudioVolume);
            PlayerPrefs.SetFloat("SliderMusicValue", musicAudioVolume);
            PlayerPrefs.SetFloat("SliderSoundValue", soundAudioVolume);
            PlayerPrefs.SetInt(AudioDefaultsKey, 1);
            PlayerPrefs.Save();
        }

        sliderMain.value = mainAudioVolume;
        sliderMusic.value = musicAudioVolume;
        sliderSound.value = soundAudioVolume;
        dropdown.value = qualityValue;
        soundToggle.isOn = soundOnValue;
        fullScreenToggle.isOn = fullScreenValue;

        Debug.Log("Loaded audio " + mainAudioVolume + ' ' + musicAudioVolume + ' ' + soundAudioVolume);
        Debug.Log("Loaded quality " + qualityValue);
        Debug.Log("Loaded toggles " + fullScreenValue + ' ' + soundOnValue);
    }

    // Сохранение настроек
    void OnDisable()
    {
        SaveSlidersValue();
        SaveDropdownValue();
        SaveTogglesValues();
    }

    // Управление громкостью слайдерами
    void MainAudioVolume (float sliderValue) {
        SetMixerVolume(mainAM, "masterVolume", sliderValue);
        mainAudioVolume = sliderValue;
    }

    void MusicAudioVolume(float sliderValue)
    {
        SetMixerVolume(musicAM, "musicVolume", sliderValue);
        musicAudioVolume = sliderValue;
    }

    void SoundAudioVolume(float sliderValue)
    {
        SetMixerVolume(soundAM, "soundVolume", sliderValue);
        soundAudioVolume = sliderValue;
    }

    private static float RestoreAudibleDefault(float value)
    {
        return value > 0.0001f ? Mathf.Clamp01(value) : 1f;
    }

    private void SetMixerVolume(AudioMixer mixer, string parameter, float value)
    {
        if (mixer == null) return;
        float normalized = Mathf.Clamp01(value);
        float decibels = normalized <= 0.0001f
            ? -80f
            : Mathf.Log10(normalized) * VolCoeff;
        mixer.SetFloat(parameter, decibels);
    }
}
