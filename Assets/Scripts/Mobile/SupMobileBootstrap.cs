using UnityEngine;
using UnityEngine.SceneManagement;

public class SupMobileBootstrap : MonoBehaviour
{
    private static SupMobileBootstrap instance;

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
            portraitSetup.AddComponent<SupPortraitGameUI>();
        }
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
