using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SupPortraitMenu : MonoBehaviour
{
    private static readonly Vector2 PortraitSize = new Vector2(1080f, 1920f);
    private const string SoundKey = "SUP.Settings.SoundEnabled.v1";
    private const string QualityKey = "SUP.Settings.Quality.v1";
    private const int BoardPageSize = 6;

    private sealed class PreviewTransform
    {
        public GameObject model;
        public Vector3 localPosition;
        public Quaternion localRotation;
        public Vector3 localScale;
    }

    private MainMenuControls controls;
    private Canvas menuCanvas;
    private RectTransform mainMenu;
    private RectTransform characterMenu;
    private RectTransform settingsMenu;
    private RectTransform aboutMenu;
    private RectTransform heroPreviewArea;
    private RectTransform boardPreviewArea;
    private ModelSelector heroSelector;
    private ModelSelector boardSelector;
    private SupRunSetupMenu runSetupMenu;
    private PreviewTransform[] heroBaseTransforms;
    private PreviewTransform[] boardBaseTransforms;
    private Button forwardButton;
    private Button reverseButton;
    private Button soundButton;
    private Button qualityButton;
    private Button boardPreviousButton;
    private Button boardNextButton;
    private Text boardPageInfo;
    private Text directionInfo;
    private Image mainBackground;
    private readonly List<Image> backgrounds = new List<Image>();
    private readonly Vector3[] worldCorners = new Vector3[4];
    private bool previewFitPending;
    private int boardPage;
    private string boardShopMessage;
    private int lastScreenWidth;
    private int lastScreenHeight;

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

        menuCanvas = canvas;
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
        PrepareMainBackground();

        if (mainMenu != null) AdaptMainMenu();
        if (settingsMenu != null) AdaptSettingsMenu();
        if (aboutMenu != null) AdaptAboutMenu();
        if (characterMenu != null) AdaptCharacterMenu();

        SupUiFactory.EnsureEventSystem();
        ReturnToMain();
        Canvas.ForceUpdateCanvases();
        RefreshBackgrounds();
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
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

        Button play = PlaceButton(mainMenu, "PlayPressed", new Vector2(0f, 590f),
            new Vector2(780f, 150f));
        ReplaceAction(play, OpenCharacter);
        NormalizeButton(play);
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
        float bottomInset = CalculateBottomInset(Screen.safeArea.yMin,
            menuCanvas != null ? menuCanvas.scaleFactor : 1f);

        RectTransform oldTitle = FindRect(characterMenu, "Text (TMP) (Team)");
        if (oldTitle != null) oldTitle.gameObject.SetActive(false);

        NormalizeButton(PlaceButton(characterMenu, "StartPressed",
            new Vector2(0f, bottomInset + 205f), new Vector2(800f, 130f)));
        Button back = PlaceButton(characterMenu, "BackPressed",
            new Vector2(0f, bottomInset + 55f), new Vector2(800f, 110f));
        ReplaceAction(back, ReturnToMain);
        NormalizeButton(back);

        RectTransform previewArea = CreateArea(characterMenu, "Appearance Preview Area",
            Vector2.zero, Vector2.one, new Vector2(40f, 900f), new Vector2(-40f, -370f));
        heroPreviewArea = CreateArea(previewArea, "Hero Preview Area",
            new Vector2(0.02f, 0.03f), new Vector2(0.67f, 0.98f), Vector2.zero, Vector2.zero);
        boardPreviewArea = CreateArea(previewArea, "Board Preview Area",
            new Vector2(0.64f, 0.08f), new Vector2(0.98f, 0.94f), Vector2.zero, Vector2.zero);

        ModelSelector[] selectors = characterMenu.GetComponentsInChildren<ModelSelector>(true);
        foreach (ModelSelector selector in selectors)
        {
            if (selector.name == "Hero") heroSelector = selector;
            else if (selector.name == "Boards") boardSelector = selector;
        }

        TMP_Text choiceLabelTemplate = null;
        if (heroSelector != null)
        {
            choiceLabelTemplate = FindChoiceLabelTemplate(heroSelector);
            heroSelector.SelectionChanged += AppearanceSelectionChanged;
            heroSelector.SelectCharacter(SupRunState.SelectedHero);
            ConfigureHeroPreview(heroSelector);
            heroBaseTransforms = CaptureBaseTransforms(heroSelector);
            PlaceChoiceButtons(heroSelector, bottomInset + 875f,
                new[] { "Робот", "Девушка", "Мужчина" }, true, choiceLabelTemplate);
        }

        if (boardSelector != null)
        {
            ExpandBoardChoices(boardSelector);
            boardSelector.SelectionFilter = BoardSelectionRequested;
            boardSelector.SelectionChanged += BoardSelectionChanged;
            boardSelector.SelectCharacter(SupRunState.SelectedBoard);
            ConfigureBoardPreview(boardSelector);
            boardBaseTransforms = CaptureBaseTransforms(boardSelector);
            PlaceChoiceButtons(boardSelector, bottomInset + 640f, null, false, choiceLabelTemplate, true);
            BuildBoardPaging(characterMenu, bottomInset);
            UpdateBoardChoicePage();
        }

        BuildDirectionControls(characterMenu);
        RectTransform runSetupPanel = CreateCleanPanel(null, "Panel (Run Setup) (Mobile)");
        runSetupMenu = gameObject.AddComponent<SupRunSetupMenu>();
        runSetupMenu.Build(menuCanvas, characterMenu, runSetupPanel, OpenRunSetup, CloseRunSetup,
            bottomInset);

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

        previewFitPending = true;
    }

    private void BuildDirectionControls(RectTransform panel)
    {
        forwardButton = SupUiFactory.CreateButton(panel, "Direction Forward", "ТУДА",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-510f, -220f), new Vector2(-15f, -70f),
            Color.white, SelectForward);
        reverseButton = SupUiFactory.CreateButton(panel, "Direction Reverse", "ОБРАТНО",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(15f, -220f), new Vector2(510f, -70f),
            Color.white, SelectReverse);
        SupUiFactory.CreatePanel(panel, "Direction Records Background",
            new Color(0.025f, 0.06f, 0.1f, 0.72f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-500f, -375f), new Vector2(500f, -235f));
        directionInfo = SupUiFactory.CreateLabel(panel, "Direction Records", "", 34,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-480f, -370f), new Vector2(480f, -240f));
        RefreshDirectionControls();
    }

    private void BuildBoardPaging(RectTransform panel, float bottomInset)
    {
        boardPreviousButton = SupUiFactory.CreateButton(panel, "Board Colors Previous", "‹",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-520f, bottomInset + 490f), new Vector2(-430f, bottomInset + 630f),
            Color.white, delegate { ChangeBoardPage(-1); });
        boardNextButton = SupUiFactory.CreateButton(panel, "Board Colors Next", "›",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(430f, bottomInset + 490f), new Vector2(520f, bottomInset + 630f),
            Color.white, delegate { ChangeBoardPage(1); });

        SupUiFactory.CreatePanel(panel, "Board Page Info Background",
            new Color(0.025f, 0.06f, 0.1f, 0.82f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-350f, bottomInset + 725f), new Vector2(350f, bottomInset + 770f));
        boardPageInfo = SupUiFactory.CreateLabel(panel, "Board Page Info", "", 28,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-340f, bottomInset + 727f), new Vector2(340f, bottomInset + 768f));
    }

    private static float CalculateBottomInset(float safeAreaBottomPixels, float canvasScale)
    {
        float scale = canvasScale > 0.0001f ? canvasScale : 1f;
        return 24f + Mathf.Max(0f, safeAreaBottomPixels) / scale;
    }

    private void ChangeBoardPage(int delta)
    {
        boardPage += delta;
        boardShopMessage = null;
        UpdateBoardChoicePage();
    }

    private bool BoardSelectionRequested(int index)
    {
        if (SupRunState.IsBoardOwned(index))
        {
            boardShopMessage = null;
            return true;
        }

        int price = SupRunState.BoardPurchasePrice;
        if (!SupRunState.TryPurchaseBoard(index))
        {
            boardShopMessage = "НУЖНО " + price + " • ЕСТЬ " + SupRunState.Money;
            UpdateBoardChoicePage();
            return false;
        }

        boardShopMessage = "КУПЛЕН: " + SupRunState.BoardName(index);
        RefreshDirectionControls();
        return true;
    }

    private void BoardSelectionChanged(int index)
    {
        boardPage = index / BoardPageSize;
        previewFitPending = true;
        UpdateBoardChoicePage();
    }

    private void UpdateBoardChoicePage()
    {
        if (boardSelector == null || boardSelector.buttons == null) return;

        int pageCount = (SupRunState.BoardCount + BoardPageSize - 1) / BoardPageSize;
        boardPage = Mathf.Clamp(boardPage, 0, pageCount - 1);
        int first = boardPage * BoardPageSize;
        int last = Mathf.Min(first + BoardPageSize, SupRunState.BoardCount);

        for (int i = 0; i < boardSelector.buttons.Length; i++)
        {
            Button button = boardSelector.buttons[i];
            if (button == null) continue;
            button.gameObject.SetActive(i >= first && i < last);

            bool owned = SupRunState.IsBoardOwned(i);
            string status = i == SupRunState.DefaultBoardIndex
                ? "БАЗОВЫЙ"
                : (owned ? "КУПЛЕН" : SupRunState.BoardPurchasePrice.ToString());
            SetButtonText(button, SupRunState.BoardName(i) + "\n" + status);
        }

        if (boardPreviousButton != null) boardPreviousButton.interactable = boardPage > 0;
        if (boardNextButton != null) boardNextButton.interactable = boardPage < pageCount - 1;
        if (boardPageInfo != null)
        {
            string range = (first + 1) + "–" + last + " / " + SupRunState.BoardCount;
            boardPageInfo.text = range + " • " + (!string.IsNullOrEmpty(boardShopMessage)
                ? boardShopMessage
                : "ВЫБРАН: " + SupRunState.BoardName(boardSelector.SelectedCharacterIndex));
        }
    }

    private void SelectForward()
    {
        SupRunState.SelectDirection(SupRouteDirection.Forward);
        SupRaceState.EnsureSelectionValid(SupRouteDirection.Forward);
        RefreshDirectionControls();
    }

    private void SelectReverse()
    {
        SupRunState.SelectDirection(SupRouteDirection.Reverse);
        SupRaceState.EnsureSelectionValid(SupRouteDirection.Reverse);
        RefreshDirectionControls();
    }

    private void RefreshDirectionControls()
    {
        if (forwardButton == null || reverseButton == null) return;

        bool campaign = !SupRaceState.IsCampaignComplete;
        if (campaign) SupRaceState.ApplyCurrentCampaignStage();
        forwardButton.gameObject.SetActive(!campaign);
        reverseButton.gameObject.SetActive(!campaign);

        if (campaign)
        {
            int stage = SupRaceState.CompletedStages;
            directionInfo.text = "ОБЯЗАТЕЛЬНЫЙ ЭТАП " + (stage + 1) + " ИЗ 12\n" +
                SupRaceState.CampaignStageName(stage) + "\nКошелёк: " + SupRunState.Money;
            if (runSetupMenu != null) runSetupMenu.Refresh();
            return;
        }

        bool forward = SupRunState.SelectedDirection == SupRouteDirection.Forward;
        SetDirectionButtonState(forwardButton, forward, "ТУДА");
        SetDirectionButtonState(reverseButton, !forward, "ОБРАТНО");
        forwardButton.interactable = true;
        reverseButton.interactable = true;

        directionInfo.text = FormatMenuRecord(SupRouteDirection.Forward) + "\n" +
            FormatMenuRecord(SupRouteDirection.Reverse) + "\nКошелёк: " + SupRunState.Money;
        if (runSetupMenu != null) runSetupMenu.Refresh();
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
        settingsMenu = CreateCleanPanel(settingsMenu, "Panel (Settings) (Mobile)");
        CreateHeading(settingsMenu, "НАСТРОЙКИ");

        SupUiFactory.CreatePanel(settingsMenu, "Mobile Settings Controls Background",
            new Color(0.025f, 0.06f, 0.1f, 0.82f),
            new Vector2(0.08f, 0.5f), new Vector2(0.92f, 0.5f),
            new Vector2(0f, -250f), new Vector2(0f, 290f));

        soundButton = SupUiFactory.CreateButton(settingsMenu, "Mobile Sound", "",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-400f, 40f), new Vector2(400f, 200f), Color.white, ToggleSound);
        qualityButton = SupUiFactory.CreateButton(settingsMenu, "Mobile Quality", "",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-400f, -160f), new Vector2(400f, 0f), Color.white, CycleQuality);
        SupUiFactory.CreateButton(settingsMenu, "Mobile Settings Back", "НАЗАД",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-400f, 140f), new Vector2(400f, 290f), Color.white, ReturnToMain);
        RefreshSettings();
    }

    private void AdaptAboutMenu()
    {
        aboutMenu = CreateCleanPanel(aboutMenu, "Panel (About) (Mobile)");
        CreateHeading(aboutMenu, "ОБ ИГРЕ");

        Image content = SupUiFactory.CreatePanel(aboutMenu, "Mobile About Text Background",
            new Color(0.025f, 0.06f, 0.1f, 0.92f),
            new Vector2(0.07f, 0.5f), new Vector2(0.93f, 0.5f),
            new Vector2(0f, -390f), new Vector2(0f, 430f));
        SupUiFactory.CreateLabel(content.transform, "Mobile About Title", "SUP НА ФОНТАНКЕ",
            60, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero);
        Text body = SupUiFactory.CreateLabel(content.transform, "Mobile About Text",
            "Мы — молодая команда DreamBricsTeam.\n\n" +
            "Создаём игру о сплаве на сапах\nпо рекам и каналам Санкт-Петербурга.\n\n" +
            "Выбирай линию, проходи маршруты\nи улучшай своё время.",
            42, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.79f), Vector2.zero, Vector2.zero);
        body.lineSpacing = 1.1f;
        Text contact = SupUiFactory.CreateLabel(content.transform, "Mobile About Contact",
            "Связаться с нами:\nrates-13@inbox.ru",
            44, new Color(0.65f, 0.95f, 1f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.26f), Vector2.zero, Vector2.zero);
        contact.lineSpacing = 1.1f;
        SupUiFactory.CreateButton(aboutMenu, "Mobile About Back", "НАЗАД",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-400f, 140f), new Vector2(400f, 290f), Color.white, ReturnToMain);
    }

    private void OpenCharacter()
    {
        if (characterMenu == null) return;
        ShowOnly(characterMenu);
        boardShopMessage = null;
        UpdateBoardChoicePage();
        RefreshDirectionControls();
        previewFitPending = true;
    }

    private void OpenRunSetup()
    {
        if (runSetupMenu == null || runSetupMenu.Panel == null) return;
        runSetupMenu.Refresh();
        ShowOnly(runSetupMenu.Panel);
    }

    private void CloseRunSetup()
    {
        if (characterMenu == null) return;
        ShowOnly(characterMenu);
        RefreshDirectionControls();
    }

    private void OpenSettings()
    {
        if (settingsMenu == null) return;
        ShowOnly(settingsMenu);
        RefreshSettings();
    }

    private void OpenAbout()
    {
        if (aboutMenu == null) return;
        ShowOnly(aboutMenu);
    }

    private void ReturnToMain()
    {
        if (mainMenu == null) return;
        ShowOnly(mainMenu);
    }

    private void ShowOnly(RectTransform visiblePanel)
    {
        if (mainMenu != null) mainMenu.gameObject.SetActive(visiblePanel == mainMenu);
        if (characterMenu != null) characterMenu.gameObject.SetActive(visiblePanel == characterMenu);
        if (settingsMenu != null) settingsMenu.gameObject.SetActive(visiblePanel == settingsMenu);
        if (aboutMenu != null) aboutMenu.gameObject.SetActive(visiblePanel == aboutMenu);
        if (runSetupMenu != null && runSetupMenu.Panel != null)
            runSetupMenu.Panel.gameObject.SetActive(visiblePanel == runSetupMenu.Panel);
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

    private RectTransform CreateCleanPanel(RectTransform originalPanel, string name)
    {
        if (originalPanel != null) originalPanel.gameObject.SetActive(false);

        GameObject page = new GameObject(name, typeof(RectTransform), typeof(Image));
        page.layer = menuCanvas.gameObject.layer;
        page.transform.SetParent(menuCanvas.transform, false);
        RectTransform rect = page.GetComponent<RectTransform>();
        PreparePanel(rect);

        Image inputBlocker = page.GetComponent<Image>();
        inputBlocker.color = Color.clear;
        inputBlocker.raycastTarget = true;
        EnsureBackground(rect);
        return rect;
    }

    private static void CreateHeading(RectTransform panel, string value)
    {
        SupUiFactory.CreatePanel(panel, "Mobile Heading Background",
            new Color(0.025f, 0.06f, 0.1f, 0.82f),
            new Vector2(0.08f, 1f), new Vector2(0.92f, 1f),
            new Vector2(0f, -250f), new Vector2(0f, -90f));
        SupUiFactory.CreateLabel(panel, "Mobile Heading", value, 62, Color.white,
            TextAnchor.MiddleCenter, new Vector2(0.1f, 1f), new Vector2(0.9f, 1f),
            new Vector2(0f, -240f), new Vector2(0f, -100f));
    }

    private static RectTransform CreateArea(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject area = new GameObject(name, typeof(RectTransform));
        area.transform.SetParent(parent, false);
        RectTransform rect = area.GetComponent<RectTransform>();
        SupUiFactory.SetRect(rect, anchorMin, anchorMax, offsetMin, offsetMax);
        return rect;
    }

    private static void ConfigureHeroPreview(ModelSelector selector)
    {
        PlacePreviewRoot(selector.transform as RectTransform, new Vector3(0f, 180f, 0f), 1f);
    }

    private static void ConfigureBoardPreview(ModelSelector selector)
    {
        // Keep the established preview scale; fitting below places the board at a safe depth.
        PlacePreviewRoot(selector.transform as RectTransform, new Vector3(-140f, 30f, -15f), 141f);
        if (selector.models == null) return;
        foreach (GameObject model in selector.models)
        {
            if (model == null) continue;
            model.transform.localRotation = Quaternion.Euler(0f, 0f, -16f)
                * model.transform.localRotation;
        }
    }

    private static void ExpandBoardChoices(ModelSelector selector)
    {
        if (selector.models == null || selector.buttons == null ||
            selector.models.Length == 0 || selector.buttons.Length == 0) return;

        while (selector.models.Length < SupRunState.BoardCount)
        {
            int index = selector.models.Length;
            GameObject sourceModel = selector.models[0];
            Button sourceButton = selector.buttons[index % selector.buttons.Length];
            if (sourceModel == null || sourceButton == null) break;

            GameObject model = Instantiate(sourceModel, selector.transform, false);
            model.name = "sup2_2_choice_" + index;
            model.SetActive(false);

            Button button = Instantiate(sourceButton, sourceButton.transform.parent, false);
            button.name = "Board Choice " + index;
            selector.AddChoice(model, button);
        }

        for (int i = 0; i < selector.models.Length && i < SupRunState.BoardCount; i++)
            SupRunState.RecolorBoard(selector.models[i], i);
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

    private static PreviewTransform[] CaptureBaseTransforms(ModelSelector selector)
    {
        int count = selector.models != null ? selector.models.Length : 0;
        PreviewTransform[] result = new PreviewTransform[count];
        for (int i = 0; i < count; i++)
        {
            GameObject model = selector.models[i];
            if (model == null) continue;
            result[i] = new PreviewTransform
            {
                model = model,
                localPosition = model.transform.localPosition,
                localRotation = model.transform.localRotation,
                localScale = model.transform.localScale
            };
        }
        return result;
    }

    private void AppearanceSelectionChanged(int index)
    {
        previewFitPending = true;
    }

    private void LateUpdate()
    {
        if (lastScreenWidth != Screen.width || lastScreenHeight != Screen.height)
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            Canvas.ForceUpdateCanvases();
            RefreshBackgrounds();
            previewFitPending = true;
        }

        if (!previewFitPending || characterMenu == null || !characterMenu.gameObject.activeInHierarchy)
            return;

        Canvas.ForceUpdateCanvases();
        FitAppearancePreview();
        previewFitPending = false;
    }

    private void FitAppearancePreview()
    {
        FitModel(heroSelector, heroBaseTransforms, heroPreviewArea);
        FitModel(boardSelector, boardBaseTransforms, boardPreviewArea);
    }

    private void FitModel(ModelSelector selector, PreviewTransform[] baseTransforms,
        RectTransform targetArea)
    {
        if (selector == null || selector.models == null || baseTransforms == null ||
            targetArea == null || menuCanvas == null) return;

        int index = selector.SelectedCharacterIndex;
        if (index < 0 || index >= selector.models.Length || index >= baseTransforms.Length) return;
        PreviewTransform baseline = baseTransforms[index];
        if (baseline == null || baseline.model == null || !baseline.model.activeInHierarchy) return;

        Camera camera = menuCanvas.worldCamera != null ? menuCanvas.worldCamera : Camera.main;
        if (camera == null) return;

        Transform modelTransform = baseline.model.transform;
        modelTransform.localPosition = baseline.localPosition;
        modelTransform.localRotation = baseline.localRotation;
        modelTransform.localScale = baseline.localScale;

        if (!TryGetBounds(baseline.model, out Bounds bounds)) return;
        Rect targetRect = GetScreenRect(targetArea, camera);
        if (targetRect.width <= 0f || targetRect.height <= 0f) return;

        // Keep both previews in front of the Screen Space - Camera canvas at a known depth.
        float previewDepth = menuCanvas.renderMode == RenderMode.ScreenSpaceCamera
            ? Mathf.Max(camera.nearClipPlane + 5f, menuCanvas.planeDistance * 0.45f)
            : camera.WorldToScreenPoint(bounds.center).z;
        Vector3 targetWorldCenter = camera.ScreenToWorldPoint(new Vector3(
            targetRect.center.x, targetRect.center.y, previewDepth));
        modelTransform.position += targetWorldCenter - bounds.center;
        if (!TryGetBounds(baseline.model, out bounds)) return;

        Vector2 projectedSize = GetProjectedSize(bounds, camera);
        if (projectedSize.x <= 0.001f || projectedSize.y <= 0.001f) return;
        float factor = Mathf.Min(targetRect.width * 0.96f / projectedSize.x,
            targetRect.height * 0.96f / projectedSize.y);
        if (float.IsNaN(factor) || float.IsInfinity(factor) || factor <= 0f) return;

        modelTransform.localScale = baseline.localScale * factor;
        if (!TryGetBounds(baseline.model, out bounds)) return;
        modelTransform.position += targetWorldCenter - bounds.center;
    }

    private static bool TryGetBounds(GameObject model, out Bounds bounds)
    {
        bounds = new Bounds();
        bool initialized = false;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(false);
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled || renderer is ParticleSystemRenderer) continue;
            if (!initialized)
            {
                bounds = renderer.bounds;
                initialized = true;
            }
            else bounds.Encapsulate(renderer.bounds);
        }
        return initialized;
    }

    private Vector2 GetProjectedSize(Bounds bounds, Camera camera)
    {
        Vector3 min = new Vector3(float.MaxValue, float.MaxValue, 0f);
        Vector3 max = new Vector3(float.MinValue, float.MinValue, 0f);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = bounds.center + Vector3.Scale(bounds.extents,
                        new Vector3(x, y, z));
                    Vector3 screen = camera.WorldToScreenPoint(corner);
                    min = Vector3.Min(min, screen);
                    max = Vector3.Max(max, screen);
                }
            }
        }
        return new Vector2(max.x - min.x, max.y - min.y);
    }

    private Rect GetScreenRect(RectTransform rectTransform, Camera camera)
    {
        rectTransform.GetWorldCorners(worldCorners);
        Vector3 bottomLeft = camera.WorldToScreenPoint(worldCorners[0]);
        Vector3 topRight = camera.WorldToScreenPoint(worldCorners[2]);
        return Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
    }

    private void OnDestroy()
    {
        if (heroSelector != null) heroSelector.SelectionChanged -= AppearanceSelectionChanged;
        if (boardSelector != null)
        {
            boardSelector.SelectionChanged -= BoardSelectionChanged;
            boardSelector.SelectionFilter = null;
        }
    }

    private static void PreparePanel(RectTransform panel)
    {
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
        panel.localScale = Vector3.one;

        Animator animator = panel.GetComponent<Animator>();
        if (animator != null) animator.enabled = false;
        LayoutGroup layout = panel.GetComponent<LayoutGroup>();
        if (layout != null) layout.enabled = false;
    }

    private void PrepareMainBackground()
    {
        if (mainMenu == null || mainMenu.parent == null || menuCanvas == null) return;
        Transform root = mainMenu.parent;
        Animator rootAnimator = root.GetComponent<Animator>();
        if (rootAnimator != null) rootAnimator.enabled = false;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (!child.name.StartsWith("Panel (Background)")) continue;
            Image image = child.GetComponent<Image>();
            if (image == null) continue;
            mainBackground = image;
            image.transform.SetParent(menuCanvas.transform, false);
            image.transform.SetAsFirstSibling();
            RegisterBackground(image);
            return;
        }
    }

    private void PrepareBackground(RectTransform panel)
    {
        Image[] images = panel.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (!image.name.StartsWith("Panel (Background)")) continue;
            image.transform.SetParent(panel, false);
            image.transform.SetAsFirstSibling();
            RegisterBackground(image);
        }
    }

    private void RegisterBackground(Image image)
    {
        if (image != null && !backgrounds.Contains(image)) backgrounds.Add(image);
    }

    private void RefreshBackgrounds()
    {
        foreach (Image image in backgrounds)
        {
            if (image == null) continue;
            image.raycastTarget = false;
            image.preserveAspect = false;
            image.transform.localScale = Vector3.one;

            AspectRatioFitter oldFitter = image.GetComponent<AspectRatioFitter>();
            if (oldFitter != null) oldFitter.enabled = false;

            RectTransform rect = image.rectTransform;
            RectTransform parentRect = rect.parent as RectTransform;
            if (parentRect == null && menuCanvas != null)
                parentRect = menuCanvas.transform as RectTransform;
            Vector2 parentSize = parentRect != null ? parentRect.rect.size : PortraitSize;
            if (parentSize.x <= 0f || parentSize.y <= 0f) continue;

            Vector2 size = parentSize;
            if (image.sprite != null)
            {
                float imageAspect = image.sprite.rect.width / Mathf.Max(1f, image.sprite.rect.height);
                float parentAspect = parentSize.x / parentSize.y;
                if (imageAspect > parentAspect) size.x = parentSize.y * imageAspect;
                else size.y = parentSize.x / imageAspect;
            }

            // Right alignment: excess width is cropped from the left, never from the right edge.
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
        }
    }

    private void EnsureBackground(RectTransform panel)
    {
        if (FindBackground(panel) == null)
        {
            Image source = FindBackground(mainMenu);
            if (source == null) source = mainBackground;
            if (source == null) return;
            Image copy = Instantiate(source, panel);
            copy.name = "Panel (Background) (Mobile)";
            copy.gameObject.SetActive(true);
        }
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

    private static TMP_Text FindChoiceLabelTemplate(ModelSelector selector)
    {
        if (selector.buttons == null) return null;
        foreach (Button button in selector.buttons)
        {
            if (button == null) continue;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) return label;
        }
        return null;
    }

    private static void PlaceChoiceButtons(ModelSelector selector, float y, string[] labels,
        bool showArtwork, TMP_Text labelTemplate, bool twoRows = false)
    {
        if (selector.buttons == null) return;
        RectTransform panel = selector.transform.parent as RectTransform;
        if (panel == null) return;

        for (int i = 0; i < selector.buttons.Length; i++)
        {
            Button button = selector.buttons[i];
            if (button == null) continue;

            int pageLocalIndex = twoRows ? i % BoardPageSize : i;
            int column = twoRows ? pageLocalIndex % 3 : i;
            int row = twoRows ? pageLocalIndex / 3 : 0;
            RectTransform rect = button.transform as RectTransform;
            rect.SetParent(panel, false);
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            float columnSpacing = twoRows ? 280f : 310f;
            float rowSpacing = twoRows ? 155f : 0f;
            rect.anchoredPosition = new Vector2((column - 1) * columnSpacing, y - row * rowSpacing);
            rect.sizeDelta = twoRows ? new Vector2(250f, 130f) : new Vector2(280f, 150f);
            rect.localScale = Vector3.one;
            button.interactable = true;
            button.gameObject.SetActive(true);
            ConfigureChoiceArtwork(button, i, showArtwork);
            string label = labels != null && i < labels.Length
                ? labels[i]
                : (!showArtwork ? SupRunState.BoardName(i) : null);
            if (label != null) EnsureChoiceLabel(button, label, labelTemplate);
            NormalizeChoiceButton(button, twoRows);
        }
    }

    private static void ConfigureChoiceArtwork(Button button, int index, bool showArtwork)
    {
        Image rootImage = button.GetComponent<Image>();
        Image[] images = button.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image.gameObject == button.gameObject || image.name == "LockedImage") continue;
            image.gameObject.SetActive(true);
            image.raycastTarget = false;
            image.transform.localScale = Vector3.one;
            image.transform.localRotation = Quaternion.identity;

            RectTransform rect = image.rectTransform;
            if (showArtwork)
            {
                image.color = Color.white;
                image.preserveAspect = true;
                SupUiFactory.SetRect(rect, new Vector2(0.08f, 0.38f),
                    new Vector2(0.92f, 0.96f), Vector2.zero, Vector2.zero);
            }
            else
            {
                image.sprite = rootImage != null ? rootImage.sprite : null;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                image.color = SupRunState.BoardColor(index);
                SupUiFactory.SetRect(rect, new Vector2(0.32f, 0.62f),
                    new Vector2(0.68f, 0.94f), Vector2.zero, Vector2.zero);
            }
        }
    }

    private static void EnsureChoiceLabel(Button button, string value, TMP_Text template)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null && template != null)
        {
            label = Instantiate(template, button.transform);
            label.name = "Choice Label";
        }
        if (label != null)
        {
            label.gameObject.SetActive(true);
            label.text = value;
            return;
        }

        SupUiFactory.CreateLabel(button.transform, "Choice Label", value, 38,
            new Color(0.14901961f, 0f, 0.3254902f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(8f, 8f), new Vector2(-8f, 58f));
    }

    private static void NormalizeChoiceButton(Button button, bool compact)
    {
        NormalizeButton(button);
        float fontSize = compact ? 28f : 38f;
        TMP_Text[] tmpLabels = button.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in tmpLabels)
        {
            label.fontSize = fontSize;
            label.color = new Color(0.14901961f, 0f, 0.3254902f, 1f);
            PlaceChoiceLabel(label.rectTransform, compact);
        }
        Text[] labels = button.GetComponentsInChildren<Text>(true);
        foreach (Text label in labels)
        {
            label.fontSize = Mathf.RoundToInt(fontSize);
            label.color = new Color(0.14901961f, 0f, 0.3254902f, 1f);
            PlaceChoiceLabel(label.rectTransform, compact);
        }
    }

    private static void PlaceChoiceLabel(RectTransform rect, bool compact)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(8f, 6f);
        rect.offsetMax = new Vector2(-8f, compact ? 80f : 52f);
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
