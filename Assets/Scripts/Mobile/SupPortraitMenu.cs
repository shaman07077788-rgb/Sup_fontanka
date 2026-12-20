using UnityEngine;
using UnityEngine.UI;

public class SupPortraitMenu : MonoBehaviour
{
    private static readonly Vector2 PortraitSize = new Vector2(1080f, 1920f);

    private MainMenuControls controls;
    private RectTransform mainMenu;
    private RectTransform characterMenu;
    private Button forwardButton;
    private Button reverseButton;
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
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = PortraitSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        mainMenu = FindRect(controls.transform, "Panel (MainMenu)");
        characterMenu = FindRect(controls.transform, "Panel (ChooseHero) (1)");

        if (mainMenu != null) AdaptMainMenu();
        if (characterMenu != null) AdaptCharacterMenu();

        SupUiFactory.EnsureEventSystem();
        controls.BackPressed();
    }

    private void AdaptMainMenu()
    {
        PreparePanel(mainMenu);
        PrepareBackground(mainMenu);
        PlaceTitle(mainMenu, "Text (TMP) (Head)");

        PlaceButton(mainMenu, "PlayPressed", new Vector2(0f, 590f), new Vector2(780f, 150f));
        PlaceButton(mainMenu, "PressSettingsButton", new Vector2(0f, 420f), new Vector2(780f, 140f));
        PlaceButton(mainMenu, "PressAboutButton", new Vector2(0f, 260f), new Vector2(780f, 140f));
        PlaceButton(mainMenu, "ExitPressed", new Vector2(0f, 100f), new Vector2(780f, 140f));
    }

    private void AdaptCharacterMenu()
    {
        PreparePanel(characterMenu);
        PrepareBackground(characterMenu);
        PlaceTitle(characterMenu, "Text (TMP) (Team)");

        PlaceButton(characterMenu, "StartPressed", new Vector2(0f, 250f), new Vector2(800f, 150f));
        PlaceButton(characterMenu, "BackPressed", new Vector2(0f, 80f), new Vector2(800f, 140f));

        ModelSelector[] selectors = characterMenu.GetComponentsInChildren<ModelSelector>(true);
        foreach (ModelSelector selector in selectors)
        {
            if (selector.name == "Hero")
            {
                selector.SelectCharacter(SupRunState.SelectedHero);
                CenterPreview(selector.transform as RectTransform);
                PlaceChoiceButtons(selector, 710f);
            }
            else if (selector.name == "Boards")
            {
                selector.SelectCharacter(SupRunState.SelectedBoard);
                CenterPreview(selector.transform as RectTransform);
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
            new Vector2(-450f, 1060f), new Vector2(-20f, 1190f),
            new Color(0.03f, 0.58f, 0.75f, 0.98f), SelectForward);
        reverseButton = SupUiFactory.CreateButton(panel, "Direction Reverse", "ОБРАТНО",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(20f, 1060f), new Vector2(450f, 1190f),
            new Color(0.03f, 0.58f, 0.75f, 0.98f), SelectReverse);
        directionInfo = SupUiFactory.CreateLabel(panel, "Direction Records", "", 32,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-500f, 880f), new Vector2(500f, 1040f));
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
            image.color = selected
                ? new Color(0.03f, 0.72f, 0.48f, 0.98f)
                : new Color(0.03f, 0.58f, 0.75f, 0.98f);

        Text label = button.GetComponentInChildren<Text>();
        if (label != null) label.text = text;
    }

    private static string FormatMenuRecord(SupRouteDirection direction)
    {
        string code = SupRunState.DirectionCode(direction);
        return SupRunState.TryGetBest(direction, out float best)
            ? code + " • рекорд: " + best.ToString("0.00") + " с"
            : code + " • рекорда пока нет";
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

    private static void PlaceButton(RectTransform panel, string methodName,
        Vector2 position, Vector2 size)
    {
        Button button = FindButton(panel, methodName);
        if (button == null) return;

        RectTransform rect = button.transform as RectTransform;
        rect.SetParent(panel, false);
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        button.gameObject.SetActive(true);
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
            button.gameObject.SetActive(true);
        }
    }

    private static void CenterPreview(RectTransform preview)
    {
        if (preview == null) return;
        preview.anchorMin = new Vector2(0.5f, 0.5f);
        preview.anchorMax = new Vector2(0.5f, 0.5f);
        preview.pivot = new Vector2(0.5f, 0.5f);
        preview.anchoredPosition = new Vector2(0f, 170f);
        preview.sizeDelta = new Vector2(100f, 100f);
        preview.localScale = Vector3.one;
    }

    private static Button FindButton(RectTransform panel, string methodName)
    {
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
