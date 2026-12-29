using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SupRunSetupMenu : MonoBehaviour
{
    private RectTransform panel;
    private Button summaryButton;
    private Button timeButton;
    private Button raceButton;
    private Button customButton;
    private Button[] difficultyButtons;
    private Button[] customButtons;
    private Text standardLabel;
    private Text infoLabel;

    public RectTransform Panel => panel;

    public void Build(Canvas menuCanvas, RectTransform characterPanel,
        RectTransform setupPanel, UnityAction open, UnityAction close, float bottomInset)
    {
        panel = setupPanel;
        summaryButton = SupUiFactory.CreateButton(characterPanel, "Run Mode Setup", "",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-400f, bottomInset + 300f), new Vector2(400f, bottomInset + 390f),
            Color.white, open);

        CreateHeading(panel, "РЕЖИМ И СЛОЖНОСТЬ");
        timeButton = CreateCenterButton(panel, "Time Mode", "НА ВРЕМЯ",
            -400f, -20f, 520f, 630f, SelectTime);
        raceButton = CreateCenterButton(panel, "Race Mode", "ГОНКА",
            20f, 400f, 520f, 630f, SelectRace);

        difficultyButtons = new Button[3];
        difficultyButtons[0] = CreateCenterButton(panel, "Difficulty Easy", "ЛЁГКАЯ",
            -400f, -145f, 360f, 470f, delegate { SelectDifficulty(SupDifficulty.Easy); });
        difficultyButtons[1] = CreateCenterButton(panel, "Difficulty Normal", "ОБЫЧНАЯ",
            -130f, 130f, 360f, 470f, delegate { SelectDifficulty(SupDifficulty.Normal); });
        difficultyButtons[2] = CreateCenterButton(panel, "Difficulty Hard", "СЛОЖНАЯ",
            145f, 400f, 360f, 470f, delegate { SelectDifficulty(SupDifficulty.Hard); });

        customButton = CreateCenterButton(panel, "Custom Toggle", "",
            -400f, 400f, 220f, 310f, ToggleCustom);

        customButtons = new Button[5];
        customButtons[0] = CreateCenterButton(panel, "Custom Obstacles", "",
            -400f, 400f, 70f, 160f, delegate { SupRaceState.CycleCustomObstacles(); Refresh(); });
        customButtons[1] = CreateCenterButton(panel, "Custom Traffic", "",
            -400f, 400f, -30f, 60f, delegate { SupRaceState.CycleCustomTraffic(); Refresh(); });
        customButtons[2] = CreateCenterButton(panel, "Custom Traffic Speed", "",
            -400f, 400f, -130f, -40f, delegate { SupRaceState.CycleCustomTrafficSpeed(); Refresh(); });
        customButtons[3] = CreateCenterButton(panel, "Custom Bot Count", "",
            -400f, 400f, -230f, -140f, delegate { SupRaceState.CycleCustomBotCount(); Refresh(); });
        customButtons[4] = CreateCenterButton(panel, "Custom Bot Speed", "",
            -400f, 400f, -330f, -240f, delegate { SupRaceState.CycleCustomBotSpeed(); Refresh(); });

        standardLabel = SupUiFactory.CreateLabel(panel, "Standard Settings", "", 35,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-420f, -240f), new Vector2(420f, 160f));
        infoLabel = SupUiFactory.CreateLabel(panel, "Run Setup Info", "", 32,
            new Color(0.75f, 0.92f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-450f, -640f), new Vector2(450f, -420f));

        SupUiFactory.CreateButton(panel, "Run Setup Back", "НАЗАД",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-400f, 140f), new Vector2(400f, 280f), Color.white, close);
        Refresh();
    }

    public void Refresh()
    {
        if (panel == null) return;
        bool campaign = !SupRaceState.IsCampaignComplete;
        SupRaceState.EnsureSelectionValid(SupRunState.SelectedDirection);
        SupRouteDirection direction = SupRunState.SelectedDirection;
        SupGameMode mode = SupRaceState.SelectedMode;
        SupDifficulty difficulty = SupRaceState.SelectedDifficulty;
        bool custom = !campaign && SupRaceState.UseCustomSettings;
        bool raceUnlocked = SupRaceState.IsRaceUnlocked(direction);

        if (campaign)
        {
            SetButtonText(summaryButton, "ЭТАП " + (SupRaceState.CompletedStages + 1) + "/12 • " +
                SupRaceState.ModeName(mode).ToUpperInvariant() + " • " +
                SupRunState.DirectionName(direction).ToUpperInvariant());
        }
        else
        {
            string selection = custom ? "СВОЯ НАСТРОЙКА" :
                SupRaceState.DifficultyName(difficulty).ToUpperInvariant();
            SetButtonText(summaryButton, SupRaceState.ModeName(mode).ToUpperInvariant() + " • " + selection);
        }

        timeButton.gameObject.SetActive(!campaign);
        raceButton.gameObject.SetActive(!campaign);
        customButton.gameObject.SetActive(!campaign);
        SetButtonText(timeButton, "НА ВРЕМЯ");
        SetButtonText(raceButton, "ГОНКА");
        raceButton.interactable = raceUnlocked;
        SetSelected(timeButton, mode == SupGameMode.TimeTrial);
        SetSelected(raceButton, mode == SupGameMode.Race);

        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            SupDifficulty value = (SupDifficulty)i;
            bool unlocked = SupRaceState.IsDifficultyUnlocked(mode, direction, value);
            difficultyButtons[i].gameObject.SetActive(!campaign);
            difficultyButtons[i].interactable = unlocked;
            SetButtonText(difficultyButtons[i], SupRaceState.DifficultyName(value).ToUpperInvariant());
            SetSelected(difficultyButtons[i], !custom && difficulty == value);
        }

        SetButtonText(customButton, "СВОЯ НАСТРОЙКА: " + (custom ? "ВКЛ" : "ВЫКЛ"));
        SetSelected(customButton, custom);
        for (int i = 0; i < customButtons.Length; i++)
            customButtons[i].gameObject.SetActive(!campaign && custom &&
                (i < 3 || mode == SupGameMode.Race));

        SetButtonText(customButtons[0], "ПРЕПЯТСТВИЯ: " +
            SupRaceState.DensityName(SupRaceState.CustomObstacleLevel));
        SetButtonText(customButtons[1], "ВСТРЕЧНЫЙ ТРАНСПОРТ: " +
            SupRaceState.DensityName(SupRaceState.CustomTrafficLevel));
        SetButtonText(customButtons[2], "СКОРОСТЬ ТРАНСПОРТА: " +
            SupRaceState.TrafficSpeedName(SupRaceState.CustomTrafficSpeedLevel));
        SetButtonText(customButtons[3], "БОТЫ: " + SupRaceState.CustomBotCount);
        SetButtonText(customButtons[4], "СКОРОСТЬ БОТОВ: " + SupRaceState.CustomBotSpeed + "%");

        standardLabel.gameObject.SetActive(campaign || !custom);
        if (campaign || !custom)
        {
            standardLabel.text = "Препятствия: " + Mathf.RoundToInt(SupRaceState.ObstacleDensity * 100f) + "%\n" +
                "Транспорт: " + Mathf.RoundToInt(SupRaceState.TrafficDensity * 100f) + "%\n" +
                "Скорость транспорта: " + Mathf.RoundToInt(SupRaceState.TrafficSpeedMultiplier * 100f) + "%" +
                (mode == SupGameMode.Race ? "\nБоты: " + SupRaceState.BotCount +
                " • скорость: " + Mathf.RoundToInt(SupRaceState.BotSpeedMultiplier * 100f) + "%" : "");
        }

        string header = SupRunState.DirectionCode(direction) + " • " +
            SupRunState.DirectionName(direction) + "\n" + SupRaceState.ModeName(mode) + " • " +
            (custom ? "Своя настройка" : SupRaceState.DifficultyName(difficulty));
        string best = "";
        if (mode == SupGameMode.TimeTrial)
        {
            if (SupRaceState.TryGetTimeBest(direction, difficulty, custom, out float bestTime))
                best = "\nЛучшее время: " + bestTime.ToString("0.00") + " с";
        }
        else if (SupRaceState.TryGetRaceBest(direction, difficulty, custom,
            out int bestPlace, out float bestRaceTime))
        {
            best = "\nЛучший результат: " + bestPlace + " место • " + bestRaceTime.ToString("0.00") + " с";
        }

        if (campaign)
        {
            int stage = SupRaceState.CompletedStages;
            infoLabel.text = "ОБЯЗАТЕЛЬНЫЙ ЭТАП " + (stage + 1) + " ИЗ 12\n" + header + best +
                (mode == SupGameMode.Race ? "\nДля прохождения нужно 1 место" : "") +
                (stage == SupRaceState.CampaignStageCount - 1
                    ? "\nПобеда откроет свою настройку"
                    : "\nУспех откроет ровно один следующий этап") +
                "\nСвоя настройка закрыта до завершения всех 12 заплывов";
            return;
        }

        infoLabel.text = header + best + "\nКампания завершена: все стандартные режимы и своя настройка открыты" +
            (custom ? "\nСвоя настройка не меняет пройденную кампанию" : "");
    }

    private void SelectTime()
    {
        SupRaceState.SelectMode(SupGameMode.TimeTrial);
        Refresh();
    }

    private void SelectRace()
    {
        SupRaceState.SelectMode(SupGameMode.Race);
        Refresh();
    }

    private void SelectDifficulty(SupDifficulty difficulty)
    {
        SupRaceState.SelectDifficulty(difficulty);
        Refresh();
    }

    private void ToggleCustom()
    {
        SupRaceState.SetCustom(!SupRaceState.UseCustomSettings);
        Refresh();
    }

    private static Button CreateCenterButton(RectTransform parent, string name, string text,
        float minX, float maxX, float minY, float maxY, UnityAction action)
    {
        return SupUiFactory.CreateButton(parent, name, text,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(minX, minY), new Vector2(maxX, maxY), Color.white, action);
    }

    private static void CreateHeading(RectTransform panel, string value)
    {
        SupUiFactory.CreatePanel(panel, "Run Setup Heading Background",
            new Color(0.025f, 0.06f, 0.1f, 0.82f),
            new Vector2(0.08f, 1f), new Vector2(0.92f, 1f),
            new Vector2(0f, -250f), new Vector2(0f, -90f));
        SupUiFactory.CreateLabel(panel, "Run Setup Heading", value, 56, Color.white,
            TextAnchor.MiddleCenter, new Vector2(0.1f, 1f), new Vector2(0.9f, 1f),
            new Vector2(0f, -240f), new Vector2(0f, -100f));
    }

    private static void SetButtonText(Button button, string value)
    {
        if (button == null) return;
        Text label = button.GetComponentInChildren<Text>();
        if (label != null) label.text = value;
    }

    private static void SetSelected(Button button, bool selected)
    {
        if (button == null) return;
        Image image = button.GetComponent<Image>();
        if (image != null) image.color = selected ? new Color(0.72f, 1f, 0.86f, 1f) : Color.white;
    }
}
