using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SupPortraitMenu : MonoBehaviour
{
    private static readonly Vector2 PortraitSize = new Vector2(1080f, 1920f);
    private const string SoundKey = "SUP.Settings.SoundEnabled.v1";
    private const string QualityKey = "SUP.Settings.Quality.v1";

    private MainMenuControls controls;
    private RectTransform mainMenu;
    private RectTransform characterMenu;
    private RectTransform settingsMenu;
    private RectTransform aboutMenu;
    private Button forwardButton;
    private Button reverseButton;
    private Button soundButton;
    private Button qualityButton;
    private Text directionInfo;

    private void Start()
    {
        controls = FindObjectOfType<MainMenuControls>();
        if (controls == null)
        {
            Debug.LogWarning("Portrait menu: MainMenuControls was not found.");
            return;
        }

        Canvas canvas = controls.GetComponent<Canvas>();
        if (canvas == null) canvas = controls.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        canvas.enabled = true;
        GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
        if (raycaster != null) raycaster.enabled = true;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.enabled = true;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = PortraitSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        mainMenu = FindRect(controls.transform, "Panel (MainMenu)");
        characterMenu = FindRect(controls.transform, "Panel (ChooseHero) (1)");
        settingsMenu = FindRect(controls.transform, "Panel (Settings)");
        aboutMenu = FindRect(controls.transform, "Panel (About)");

        CaptureButtonTheme();
        ApplySavedSettings();

        if (mainMenu != null) AdaptMainMenu();
        if (characterMenu != null) AdaptCharacterMenu();
        if (settingsMenu != null) AdaptSettingsMenu();
        if (aboutMenu != null) AdaptAboutMenu();

        SupUiFactory.EnsureEventSystem();
        controls.BackPressed();
        if (settingsMenu != null) settingsMenu.gameObject.SetActive(false);
        if (aboutMenu != null) aboutMenu.gameObject.SetActive(false);
    }

    private void CaptureButtonTheme()
    {
        Button source = characterMenu != null ? FindButton(characterMenu, "StartPressed") : null;
        if (source == null && mainMenu != null) source = FindButton(mainMenu, "PlayPressed");
        if (source == null) return;

        Image image = source.GetComponent<Image>();
        if (image != null) SupUiFactory.SetButtonTheme(image.sprite);
    }

    private void ApplySavedSettings()
    {
        if (PlayerPrefs.HasKey(SoundKey))
            AudioListener.pause = PlayerPrefs.GetInt(SoundKey, 1) == 0;
        if (PlayerPrefs.HasKey(QualityKey) && QualitySettings.names.Length > 0)
        {
            int quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey), 0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(quality, true);
        }
    }

    private void AdaptMainMenu()
    {
        PreparePanel(mainMenu);
        PrepareBackground(mainMenu);
        PlaceTitle(mainMenu, "Text (TMP) (Head)");

        NormalizeButton(PlaceButton(mainMenu, "PlayPressed", new Vector2(0f, 590f),
            new Vector2(780f, 150f)));
        Button settings = PlaceButton(mainMenu, "PressSettingsButton", new Vector2(0f, 420f),
            new Vector2(780f, 140f));
        ReplaceAction(settings, OpenSettings);
        NormalizeButton(settings);
        Button about = PlaceButton(mainMenu, "PressAboutButton", new Vector2(0f, 260f),
            new Vector2(780f, 140f));
        ReplaceAction(about, OpenAbout);
        NormalizeButton(about);
        NormalizeButton(PlaceButton(mainMenu, "ExitPressed", new Vector2(0f, 100f),
            new Vector2(780f, 140f)));
    }

    private void AdaptCharacterMenu()
    {
        PreparePanel(characterMenu);
        PrepareBackground(characterMenu);
        PlaceTitle(characterMenu, "Text (TMP) (Team)");

        NormalizeButton(PlaceButton(characterMenu, "StartPressed", new Vector2(0f, 250f),
            new Vector2(800f, 150f)));
        NormalizeButton(PlaceButton(characterMenu, "BackPressed", new Vector2(0f, 80f),
            new Vector2(800f, 140f)));

        ModelSelector[] selectors = characterMenu.GetComponentsInChildren<ModelSelector>(true);
        foreach (ModelSelector selector in selectors)
        {
            if (selector.name == "Hero")
            {
                selector.SelectCharacter(SupRunState.SelectedHero);
                ConfigureHeroPreview(selector);
                PlaceChoiceButtons(selector, 710f);
            }
            else if (selector.name == "Boards")
            {
                selector.SelectCharacter(SupRunState.SelectedBoard);
                ConfigureBoardPreview(selector);
                PlaceChoiceButtons(selector, 455f);
            }
        }

        BuildDirectionControls(characterMenu);

        // Choice buttons have been moved to the portrait panel; hide their old landscape scroll views.
        ScrollRect[] scrollViews = characterMenu.GetComponentsInChildren<ScrollRect>(true);
        foreach (ScrollRect scrollView in scrollViews)
            scrollView.gameObject.SetActive(false);

        Button[] buttons = characterMenu.GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            if (button.name == "Button (hero)" || button.name == "Button (boards)")
                button.gameObject.SetActive(false);
        }
    }

    private void BuildDirectionControls(RectTransform panel)
    {
        forwardButton = SupUiFactory.CreateButton(panel, "Direction Forward", "ТУДА",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-450f, 1480f), new Vector2(-20f, 1610f),
            Color.white, SelectForward);
        reverseButton = SupUiFactory.CreateButton(panel, "Direction Reverse", "ОБРАТНО",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(20f, 1480f), new Vector2(450f, 1610f),
            Color.white, SelectReverse);
        directionInfo = SupUiFactory.CreateLabel(panel, "Direction Records", "", 38,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-500f, 1280f), new Vector2(500f, 1460f));
        RefreshDirectionControls();
    }

    private void SelectForward()
    {
        SupRunState.SelectDirection(SupRouteDirection.Forward);
        RefreshDirectionControls();
    }

    private void SelectReverse()
    {
        SupRunState.SelectDirection(SupRouteDirection.Reverse);
        RefreshDirectionControls();
    }

    private void RefreshDirectionControls()
    {
        if (forwardButton == null || reverseButton == null) return;

        bool forward = SupRunState.SelectedDirection == SupRouteDirection.Forward;
        SetDirectionButtonState(forwardButton, forward, "ТУДА");
        SetDirectionButtonState(reverseButton, !forward,
            SupRunState.ReverseUnlocked ? "ОБРАТНО" : "ОБРАТНО (ЗАКРЫТО)");
        reverseButton.interactable = SupRunState.ReverseUnlocked;

        string forwardRecord = FormatMenuRecord(SupRouteDirection.Forward);
        string reverseRecord = SupRunState.ReverseUnlocked
            ? FormatMenuRecord(SupRouteDirection.Reverse)
            : "Обратно: доплыви туда, чтобы открыть";
        directionInfo.text = forwardRecord + "\n" + reverseRecord;
    }

    private static void SetDirectionButtonState(Button button, bool selected, string text)
    {
        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = selected ? new Color(0.72f, 1f, 0.86f, 1f) : Color.white;
        SetButtonText(button, text);
    }

    private static string FormatMenuRecord(SupRouteDirection direction)
    {
        string code = SupRunState.DirectionCode(direction);
        return SupRunState.TryGetBest(direction, out float best)
            ? code + " • рекорд: " + best.ToString("0.00") + " с"
            : code + " • рекорда пока нет";
    }

    private void AdaptSettingsMenu()
    {
        PreparePanel(settingsMenu);
        EnsureBackground(settingsMenu);
        PlaceTitle(settingsMenu, "Text (TMP) (Settings)");
        HideOriginalControls(settingsMenu, "Text (TMP) (Settings)");

        soundButton = SupUiFactory.CreateButton(settingsMenu, "Mobile Sound", "",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-400f, 590f), new Vector2(400f, 750f), Color.white, ToggleSound);
        qualityButton = SupUiFactory.CreateButton(settingsMenu, "Mobile Quality", "",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-400f, 390f), new Vector2(400f, 550f), Color.white, CycleQuality);
        SupUiFactory.CreateButton(settingsMenu, "Mobile Settings Back", "НАЗАД",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-400f, 140f), new Vector2(400f, 290f), Color.white, ReturnToMain);
        RefreshSettings();
    }

    private void AdaptAboutMenu()
    {
        PreparePanel(aboutMenu);
        EnsureBackground(aboutMenu);
        PlaceTitle(aboutMenu, "Text (TMP) (Team)");
        HideOriginalControls(aboutMenu, "Text (TMP) (Team)");

        SupUiFactory.CreateLabel(aboutMenu, "Mobile About Text",
            "SUP НА ФОНТАНКЕ\nDreamBricsTeam • 2024\nСплавляйся, выбирай линию и улучшай своё время.",
            42, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-450f, -60f), new Vector2(450f, 260f));
        SupUiFactory.CreateButton(aboutMenu, "Mobile About Back", "НАЗАД",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-400f, 140f), new Vector2(400f, 290f), Color.white, ReturnToMain);
    }

    private void OpenSettings()
    {
        if (settingsMenu == null) return;
        mainMenu.gameObject.SetActive(false);
        characterMenu.gameObject.SetActive(false);
        aboutMenu.gameObject.SetActive(false);
        settingsMenu.gameObject.SetActive(true);
        RefreshSettings();
    }

    private void OpenAbout()
    {
        if (aboutMenu == null) return;
        mainMenu.gameObject.SetActive(false);
        characterMenu.gameObject.SetActive(false);
        settingsMenu.gameObject.SetActive(false);
        aboutMenu.gameObject.SetActive(true);
    }

    private void ReturnToMain()
    {
        if (settingsMenu != null) settingsMenu.gameObject.SetActive(false);
        if (aboutMenu != null) aboutMenu.gameObject.SetActive(false);
        if (characterMenu != null) characterMenu.gameObject.SetActive(false);
        if (mainMenu != null) mainMenu.gameObject.SetActive(true);
    }

    private void ToggleSound()
    {
        AudioListener.pause = !AudioListener.pause;
        PlayerPrefs.SetInt(SoundKey, AudioListener.pause ? 0 : 1);
        PlayerPrefs.Save();
        RefreshSettings();
    }

    private void CycleQuality()
    {
        int count = QualitySettings.names.Length;
        if (count == 0) return;
        int quality = (QualitySettings.GetQualityLevel() + 1) % count;
        QualitySettings.SetQualityLevel(quality, true);
        PlayerPrefs.SetInt(QualityKey, quality);
        PlayerPrefs.Save();
        RefreshSettings();
    }

    private void RefreshSettings()
    {
        if (soundButton != null) SetButtonText(soundButton, AudioListener.pause ? "ЗВУК: ВЫКЛ" : "ЗВУК: ВКЛ");
        if (qualityButton == null) return;
        string[] names = QualitySettings.names;
        string quality = names.Length > 0 ? names[QualitySettings.GetQualityLevel()] : "АВТО";
        SetButtonText(qualityButton, "КАЧЕСТВО: " + quality.ToUpperInvariant());
    }

    private static void ConfigureHeroPreview(ModelSelector selector)
    {
        RectTransform preview = selector.transform as RectTransform;
        PlacePreviewRoot(preview, new Vector3(0f, 180f, 0f), 1f);
        if (selector.models == null) return;
        foreach (GameObject model in selector.models)
        {
            if (model != null) model.transform.localScale *= 1.55f;
        }
    }

    private static void ConfigureBoardPreview(ModelSelector selector)
    {
        RectTransform preview = selector.transform as RectTransform;
        // Preserve the original 141x root scale. The selected board is now at the same depth as the hero.
        PlacePreviewRoot(preview, new Vector3(-140f, 30f, -15f), 141f);
    }

    private static void PlacePreviewRoot(RectTransform preview, Vector3 position, float scale)
    {
        if (preview == null) return;
        preview.anchorMin = new Vector2(0.5f, 0.5f);
        preview.anchorMax = new Vector2(0.5f, 0.5f);
        preview.pivot = new Vector2(0.5f, 0.5f);
        preview.localPosition = position;
        preview.sizeDelta = new Vector2(100f, 100f);
        preview.localScale = Vector3.one * scale;
    }

    private void Update()
    {
        RefreshDirectionControls();
    }

    private static void PreparePanel(RectTransform panel)
    {
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = PortraitSize;
        panel.localScale = Vector3.one;

        Animator animator = panel.GetComponent<Animator>();
        if (animator != null) animator.enabled = false;
        LayoutGroup layout = panel.GetComponent<LayoutGroup>();
        if (layout != null) layout.enabled = false;
    }

    private static void PrepareBackground(RectTransform panel)
    {
        Image[] images = panel.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (!image.name.StartsWith("Panel (Background)")) continue;

            image.transform.SetParent(panel, false);
            image.transform.SetAsFirstSibling();
            image.raycastTarget = false;
            image.preserveAspect = false;
            image.transform.localScale = Vector3.one;

            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = PortraitSize;

            if (image.sprite != null)
            {
                AspectRatioFitter fitter = image.GetComponent<AspectRatioFitter>();
                if (fitter == null) fitter = image.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = image.sprite.rect.width / Mathf.Max(1f, image.sprite.rect.height);
            }
        }
    }

    private void EnsureBackground(RectTransform panel)
    {
        if (FindBackground(panel) != null) return;
        Image source = FindBackground(mainMenu);
        if (source == null) return;
        Image copy = Instantiate(source, panel);
        copy.name = "Panel (Background) (Mobile)";
        PrepareBackground(panel);
    }

    private static Image FindBackground(RectTransform panel)
    {
        if (panel == null) return null;
        Image[] images = panel.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image.name.StartsWith("Panel (Background)")) return image;
        }
        return null;
    }

    private static void HideOriginalControls(RectTransform panel, string titleName)
    {
        for (int i = 0; i < panel.childCount; i++)
        {
            Transform child = panel.GetChild(i);
            if (child.name == titleName || child.name.StartsWith("Panel (Background)")) continue;
            child.gameObject.SetActive(false);
        }
    }

    private static void PlaceTitle(RectTransform panel, string titleName)
    {
        RectTransform[] children = panel.GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform child in children)
        {
            if (child.name != titleName) continue;
            child.SetParent(panel, false);
            child.anchorMin = new Vector2(0.5f, 1f);
            child.anchorMax = new Vector2(0.5f, 1f);
            child.pivot = new Vector2(0.5f, 0.5f);
            child.anchoredPosition = new Vector2(0f, -150f);
            child.sizeDelta = new Vector2(940f, 180f);
            child.localScale = Vector3.one;
            child.gameObject.SetActive(true);
            return;
        }
    }

    private static Button PlaceButton(RectTransform panel, string methodName,
        Vector2 position, Vector2 size)
    {
        Button button = FindButton(panel, methodName);
        if (button == null) return null;

        RectTransform rect = button.transform as RectTransform;
        rect.SetParent(panel, false);
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        button.gameObject.SetActive(true);
        return button;
    }

    private static void ReplaceAction(Button button, UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    private static void NormalizeButton(Button button)
    {
        if (button == null) return;
        TMP_Text[] tmpLabels = button.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in tmpLabels)
        {
            label.enableAutoSizing = false;
            label.fontSize = 54f;
            label.alignment = TextAlignmentOptions.Center;
            label.margin = Vector4.zero;
            label.raycastTarget = false;
            StretchLabel(label.rectTransform);
        }

        Text[] labels = button.GetComponentsInChildren<Text>(true);
        foreach (Text label in labels)
        {
            label.fontSize = 54;
            label.resizeTextForBestFit = false;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            StretchLabel(label.rectTransform);
        }
    }

    private static void StretchLabel(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(28f, 8f);
        rect.offsetMax = new Vector2(-28f, -8f);
        rect.localScale = Vector3.one;
    }

    private static void PlaceChoiceButtons(ModelSelector selector, float y)
    {
        if (selector.buttons == null) return;
        RectTransform panel = selector.transform.parent as RectTransform;
        if (panel == null) return;

        for (int i = 0; i < selector.buttons.Length; i++)
        {
            Button button = selector.buttons[i];
            if (button == null) continue;

            RectTransform rect = button.transform as RectTransform;
            rect.SetParent(panel, false);
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2((i - 1) * 310f, y);
            rect.sizeDelta = new Vector2(280f, 220f);
            rect.localScale = Vector3.one;
            button.interactable = true;
            button.gameObject.SetActive(true);
            NormalizeChoiceButton(button);
        }
    }

    private static void NormalizeChoiceButton(Button button)
    {
        NormalizeButton(button);
        TMP_Text[] tmpLabels = button.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in tmpLabels)
        {
            label.fontSize = 34f;
            PlaceChoiceLabel(label.rectTransform);
        }
        Text[] labels = button.GetComponentsInChildren<Text>(true);
        foreach (Text label in labels)
        {
            label.fontSize = 34;
            PlaceChoiceLabel(label.rectTransform);
        }
    }

    private static void PlaceChoiceLabel(RectTransform rect)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(8f, 8f);
        rect.offsetMax = new Vector2(-8f, 58f);
        rect.localScale = Vector3.one;
    }

    private static void SetButtonText(Button button, string value)
    {
        if (button == null) return;
        Text legacy = button.GetComponentInChildren<Text>(true);
        if (legacy != null) legacy.text = value;
        TMP_Text tmp = button.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) tmp.text = value;
    }

    private static Button FindButton(RectTransform panel, string methodName)
    {
        if (panel == null) return null;
        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentMethodName(i) == methodName)
                    return button;
            }
        }
        return null;
    }

    private static RectTransform FindRect(Transform root, string objectName)
    {
        RectTransform[] children = root.GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform child in children)
        {
            if (child.name == objectName) return child;
        }
        return null;
    }
}
