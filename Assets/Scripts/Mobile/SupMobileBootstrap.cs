using UnityEngine;
using UnityEngine.SceneManagement;

public class SupMobileBootstrap : MonoBehaviour
{
    private static SupMobileBootstrap instance;

    private AudioSource musicAudio;
    private AudioSource riverAudio;
    private AudioClip menuMusic;
    private AudioClip gameplayMusic;
    private AudioClip riverAmbience;
    private bool audioInitialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (instance != null) return;
        GameObject bootstrap = new GameObject("SUP Mobile Bootstrap");
        bootstrap.AddComponent<SupMobileBootstrap>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeAudio();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        InstallForScene(SceneManager.GetActiveScene());
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        InstallForScene(scene);
    }

    private void InstallForScene(Scene scene)
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Screen.autorotateToPortrait = true;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;
        Time.timeScale = 1f;
        SupControlState.Reset();
        ConfigureSceneAudio(scene);

        if (scene.name == "Menu" && FindObjectOfType<SupPortraitMenu>() == null)
        {
            GameObject menu = new GameObject("SUP Portrait Menu");
            menu.AddComponent<SupPortraitMenu>();
        }
        else if (scene.name == "1stLevel" && FindObjectOfType<SupPortraitGameUI>() == null)
        {
            GameObject portraitSetup = new GameObject("SUP Portrait Setup");
            portraitSetup.AddComponent<SupRunSession>();
            portraitSetup.AddComponent<SupPortraitCamera>();
            portraitSetup.AddComponent<SupBankBridgePlacement>();
            portraitSetup.AddComponent<SupAdditionalSceneryPlacement>();
            portraitSetup.AddComponent<SupBridgeSpectatorPlacement>();
            portraitSetup.AddComponent<SupPortraitGameUI>();
        }
    }

    private void InitializeAudio()
    {
        if (audioInitialized) return;
        audioInitialized = true;

        menuMusic = Resources.Load<AudioClip>("Audio/Music/Calm River (instr)");
        gameplayMusic = Resources.Load<AudioClip>("Audio/Music/Glide with the River");
        riverAmbience = Resources.Load<AudioClip>(
            "Audio/Sounds/Background/River/ab-f-031616-38733742_river-flowing-ambience-02");

        musicAudio = gameObject.AddComponent<AudioSource>();
        riverAudio = gameObject.AddComponent<AudioSource>();
        ConfigureLoopSource(musicAudio);
        ConfigureLoopSource(riverAudio);
    }

    private static void ConfigureLoopSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.mute = false;
    }

    private void ConfigureSceneAudio(Scene scene)
    {
        InitializeAudio();

        if (scene.name == "Menu")
        {
            StopDuplicateMenuMusic();
            PlayLoop(musicAudio, menuMusic, 0.35f);
            riverAudio.Stop();
            return;
        }

        if (scene.name == "1stLevel")
        {
            PlayLoop(musicAudio, gameplayMusic, 0.25f);
            PlayLoop(riverAudio, riverAmbience, 0.3f);
            return;
        }

        musicAudio.Stop();
        riverAudio.Stop();
    }

    private void StopDuplicateMenuMusic()
    {
        if (menuMusic == null) return;
        AudioSource[] sceneSources = FindObjectsOfType<AudioSource>();
        foreach (AudioSource source in sceneSources)
        {
            if (source == null || source == musicAudio || source == riverAudio ||
                source.clip != menuMusic) continue;

            // Keep the original mixer routing, but leave only one menu melody playing.
            if (source.outputAudioMixerGroup != null)
                musicAudio.outputAudioMixerGroup = source.outputAudioMixerGroup;
            source.playOnAwake = false;
            source.Stop();
        }
    }

    private static void PlayLoop(AudioSource source, AudioClip clip, float volume)
    {
        source.volume = volume;
        if (clip == null)
        {
            source.Stop();
            return;
        }

        if (source.clip != clip)
        {
            source.Stop();
            source.clip = clip;
        }
        if (!source.isPlaying) source.Play();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }
}
