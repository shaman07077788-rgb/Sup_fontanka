using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SupPortraitMenu : MonoBehaviour
{
    private MainMenuControls controls;
    private ModelSelector modelSelector;
    private GameObject mainScreen;
    private GameObject characterScreen;

    private void Start()
    {
        controls = FindObjectOfType<MainMenuControls>();
        modelSelector = FindObjectOfType<ModelSelector>();

        Canvas[] oldCanvases = FindObjectsOfType<Canvas>();
        Sprite backgroundSprite = FindBackgroundSprite(oldCanvases);
        Texture backgroundTexture = FindBackgroundTexture(oldCanvases);

        foreach (Canvas oldCanvas in oldCanvases)
        {
            oldCanvas.enabled = false;
            GraphicRaycaster raycaster = oldCanvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null) raycaster.enabled = false;
        }

        Canvas canvas = SupUiFactory.CreateCanvas("SUP Portrait Menu Canvas", 200);
        BuildMainScreen(canvas.transform);
        Image background = BuildBackground(mainScreen.transform, backgroundSprite, backgroundTexture);
        background.transform.SetAsFirstSibling();
        BuildCharacterScreen(canvas.transform);
        ShowMain();
    }

    private Image BuildBackground(Transform parent, Sprite sprite, Texture texture)
    {
        Image frame = SupUiFactory.CreatePanel(parent, "Portrait Background", Color.black,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        if (sprite == null && texture == null) return frame;

        GameObject background = sprite != null
            ? new GameObject("Background Art", typeof(RectTransform), typeof(Image))
            : new GameObject("Background Art", typeof(RectTransform), typeof(RawImage));
        background.transform.SetParent(frame.transform, false);

        RectTransform rect = background.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.zero;

        float aspect = 1f;
        if (sprite != null)
        {
            Image image = background.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            aspect = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
        }
        else
        {
            RawImage image = background.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            aspect = texture.width / (float)Mathf.Max(1, texture.height);
        }

        AspectRatioFitter fitter = background.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = aspect;
        return frame;
    }

    private void BuildMainScreen(Transform parent)
    {
        mainScreen = CreateScreen(parent, "Main Screen");

        SupUiFactory.CreateLabel(mainScreen.transform, "Title", "САП НА ФОНТАНКЕ", 72,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(40f, -270f), new Vector2(-40f, -90f));

        SupUiFactory.CreateButton(mainScreen.transform, "Play", "ИГРАТЬ",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-360f, 300f), new Vector2(360f, 440f),
            new Color(0.03f, 0.65f, 0.78f, 0.94f), ShowCharacters);

        SupUiFactory.CreateButton(mainScreen.transform, "Exit", "ВЫЙТИ",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-360f, 140f), new Vector2(360f, 260f),
            new Color(0.08f, 0.16f, 0.23f, 0.94f), Application.Quit);
    }

    private void BuildCharacterScreen(Transform parent)
    {
        characterScreen = CreateScreen(parent, "Character Screen");

        SupUiFactory.CreateLabel(characterScreen.transform, "Title", "ВЫБОР САПЕРА", 64,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(40f, -220f), new Vector2(-40f, -80f));

        SupUiFactory.CreatePanel(characterScreen.transform, "Controls Background",
            new Color(0.025f, 0.07f, 0.11f, 0.82f), new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(24f, 50f), new Vector2(-24f, 600f));

        if (modelSelector != null && modelSelector.models != null)
        {
            int count = modelSelector.models.Length;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                float x = (i - (count - 1) * 0.5f) * 320f;
                string modelName = modelSelector.models[i] != null
                    ? modelSelector.models[i].name
                    : "Герой " + (i + 1);

                SupUiFactory.CreateButton(characterScreen.transform, "Character " + i, modelName,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(x - 145f, 400f), new Vector2(x + 145f, 520f),
                    new Color(0.03f, 0.55f, 0.7f, 0.95f),
                    delegate { modelSelector.SelectCharacter(index); });
            }
        }

        SupUiFactory.CreateButton(characterScreen.transform, "Start", "НАЧАТЬ ЗАПЛЫВ",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-390f, 230f), new Vector2(390f, 370f),
            new Color(0.03f, 0.72f, 0.48f, 0.96f), StartGame);

        SupUiFactory.CreateButton(characterScreen.transform, "Back", "НАЗАД",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-390f, 80f), new Vector2(390f, 200f),
            new Color(0.08f, 0.16f, 0.23f, 0.96f), ShowMain);
    }

    private static GameObject CreateScreen(Transform parent, string name)
    {
        GameObject screen = new GameObject(name, typeof(RectTransform));
        screen.transform.SetParent(parent, false);
        SupUiFactory.SetRect(screen.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero);
        return screen;
    }

    private void ShowCharacters()
    {
        if (controls != null) controls.PlayPressed();
        mainScreen.SetActive(false);
        characterScreen.SetActive(true);
    }

    private void ShowMain()
    {
        if (controls != null) controls.BackPressed();
        mainScreen.SetActive(true);
        characterScreen.SetActive(false);
    }

    private void StartGame()
    {
        Time.timeScale = 1f;
        if (controls != null) controls.StartPressed();
        else SceneManager.LoadScene("1stLevel");
    }

    private static Sprite FindBackgroundSprite(Canvas[] canvases)
    {
        Sprite result = null;
        float largestArea = 0f;
        foreach (Canvas canvas in canvases)
        {
            Image[] images = canvas.GetComponentsInChildren<Image>(true);
            foreach (Image image in images)
            {
                if (!image.gameObject.activeInHierarchy || image.sprite == null) continue;
                float area = image.sprite.rect.width * image.sprite.rect.height;
                if (area > largestArea)
                {
                    largestArea = area;
                    result = image.sprite;
                }
            }
        }
        return result;
    }

    private static Texture FindBackgroundTexture(Canvas[] canvases)
    {
        Texture result = null;
        float largestArea = 0f;
        foreach (Canvas canvas in canvases)
        {
            RawImage[] images = canvas.GetComponentsInChildren<RawImage>(true);
            foreach (RawImage image in images)
            {
                if (!image.gameObject.activeInHierarchy || image.texture == null) continue;
                float area = image.texture.width * image.texture.height;
                if (area > largestArea)
                {
                    largestArea = area;
                    result = image.texture;
                }
            }
        }
        return result;
    }
}
