using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SupPortraitGameUI : MonoBehaviour
{
    private Health health;
    private Stamina stamina;
    private Score score;
    private InGameTime gameTime;

    private Image healthBar;
    private Image staminaBar;
    private Text healthLabel;
    private Text staminaLabel;
    private Text timeLabel;
    private Text scoreLabel;
    private Text raceLabel;
    private Text resultTitle;
    private Text resultStats;
    private GameObject pausePanel;
    private GameObject resultPanel;
    private Button switchDirectionButton;
    private GameObject pickupPanel;
    private Text pickupLabel;
    private float pickupMessageEndTime;
    private bool paused;
    private bool resultShown;
    private static SupPortraitGameUI activeInstance;

    private void Start()
    {
        Canvas[] oldCanvases = FindObjectsOfType<Canvas>();
        foreach (Canvas oldCanvas in oldCanvases)
        {
            oldCanvas.enabled = false;
            GraphicRaycaster raycaster = oldCanvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null) raycaster.enabled = false;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            health = player.GetComponent<Health>();
            stamina = player.GetComponent<Stamina>();
            score = player.GetComponent<Score>();
        }
        gameTime = FindObjectOfType<InGameTime>();

        GameSettings.IsPlaying = true;
        activeInstance = this;
        BuildInterface();
    }

    private void BuildInterface()
    {
        Canvas canvas = SupUiFactory.CreateCanvas("SUP Portrait Game Canvas", 200);
        Transform root = canvas.transform;

        SupUiFactory.CreatePanel(root, "Top Shade", new Color(0.02f, 0.06f, 0.1f, 0.55f),
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(20f, -245f), new Vector2(-20f, -20f));

        healthBar = SupUiFactory.CreateBar(root, "HP", new Color(0.95f, 0.2f, 0.24f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(45f, -105f), new Vector2(470f, -50f));
        staminaBar = SupUiFactory.CreateBar(root, "SP", new Color(0.15f, 0.9f, 0.55f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(45f, -180f), new Vector2(470f, -125f));

        healthLabel = SupUiFactory.CreateLabel(root, "HP Label", "ЗДОРОВЬЕ 100/100", 25, Color.white,
            TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(50f, -145f), new Vector2(460f, -105f));
        staminaLabel = SupUiFactory.CreateLabel(root, "SP Label", "СИЛЫ 100/100", 25, Color.white,
            TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(50f, -220f), new Vector2(460f, -180f));

        timeLabel = SupUiFactory.CreateLabel(root, "Time", "Время: 0", 40, Color.white,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-220f, -105f), new Vector2(220f, -35f));
        scoreLabel = SupUiFactory.CreateLabel(root, "Score", "Счёт: 0", 34, Color.white,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-220f, -175f), new Vector2(220f, -110f));
        raceLabel = SupUiFactory.CreateLabel(root, "Race Place", "", 36, Color.white,
            TextAnchor.MiddleCenter, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-480f, -225f), new Vector2(-35f, -125f));
        raceLabel.gameObject.SetActive(false);

        Image pickupBackground = SupUiFactory.CreatePanel(root, "Pickup Reward",
            new Color(0.02f, 0.06f, 0.1f, 0.88f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-460f, -345f), new Vector2(460f, -260f));
        pickupPanel = pickupBackground.gameObject;
        pickupLabel = SupUiFactory.CreateLabel(pickupPanel.transform, "Pickup Reward Text", "", 38,
            Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
            new Vector2(20f, 8f), new Vector2(-20f, -8f));
        pickupPanel.SetActive(false);

        SupUiFactory.CreateButton(root, "Pause", "ПАУЗА",
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-265f, -115f), new Vector2(-45f, -40f),
            new Color(0.95f, 0.7f, 0.12f, 0.94f), TogglePause);

        CreateTouchButton(root, "Left", "ЛЕВО", SupTouchControl.ControlType.Left,
            new Vector2(0f, 0f), new Vector2(40f, 70f), new Vector2(300f, 250f),
            new Color(0.03f, 0.58f, 0.75f, 0.82f));
        CreateTouchButton(root, "Right", "ПРАВО", SupTouchControl.ControlType.Right,
            new Vector2(0f, 0f), new Vector2(320f, 70f), new Vector2(580f, 250f),
            new Color(0.03f, 0.58f, 0.75f, 0.82f));
        CreateTouchButton(root, "Sprint", "СПРИНТ", SupTouchControl.ControlType.Sprint,
            new Vector2(1f, 0f), new Vector2(-340f, 70f), new Vector2(-40f, 290f),
            new Color(0.96f, 0.43f, 0.12f, 0.88f));

        BuildPausePanel(root);
        BuildResultPanel(root);
    }

    private static void CreateTouchButton(Transform parent, string name, string text,
        SupTouchControl.ControlType control, Vector2 anchor, Vector2 offsetMin, Vector2 offsetMax,
        Color color)
    {
        Button button = SupUiFactory.CreateButton(parent, name, text, anchor, anchor,
            offsetMin, offsetMax, color, null);
        SupTouchControl touch = button.gameObject.AddComponent<SupTouchControl>();
        touch.Configure(control);
    }

    private void BuildPausePanel(Transform root)
    {
        pausePanel = CreateOverlay(root, "Portrait Pause");
        SupUiFactory.CreateLabel(pausePanel.transform, "Pause Title", "ПАУЗА", 72, Color.white,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-350f, 240f), new Vector2(350f, 380f));
        SupUiFactory.CreateButton(pausePanel.transform, "Continue", "ПРОДОЛЖИТЬ",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-390f, 50f), new Vector2(390f, 190f),
            new Color(0.03f, 0.72f, 0.48f, 0.98f), TogglePause);
        SupUiFactory.CreateButton(pausePanel.transform, "Restart", "НАЧАТЬ ЗАНОВО",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-390f, -100f), new Vector2(390f, 30f),
            new Color(0.03f, 0.58f, 0.75f, 0.98f), Restart);
        SupUiFactory.CreateButton(pausePanel.transform, "Menu", "В ГЛАВНОЕ МЕНЮ",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-390f, -250f), new Vector2(390f, -120f),
            new Color(0.08f, 0.16f, 0.23f, 0.98f), ToMenu);
        pausePanel.SetActive(false);
    }

    private void BuildResultPanel(Transform root)
    {
        resultPanel = CreateOverlay(root, "Portrait Result");
        resultTitle = SupUiFactory.CreateLabel(resultPanel.transform, "Result Title", "", 66,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-470f, 350f), new Vector2(470f, 500f));
        resultStats = SupUiFactory.CreateLabel(resultPanel.transform, "Result Stats", "", 36,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-470f, 20f), new Vector2(470f, 340f));
        resultStats.resizeTextForBestFit = true;
        resultStats.resizeTextMinSize = 26;
        resultStats.resizeTextMaxSize = 36;
        switchDirectionButton = SupUiFactory.CreateButton(resultPanel.transform, "Switch Direction",
            "ПЛЫТЬ ОБРАТНО", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-390f, -120f), new Vector2(390f, 20f),
            new Color(0.03f, 0.58f, 0.75f, 0.98f), SwitchDirection);
        SupUiFactory.CreateButton(resultPanel.transform, "Restart", "ЕЩЁ РАЗ",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-390f, -280f), new Vector2(390f, -140f),
            new Color(0.03f, 0.72f, 0.48f, 0.98f), Restart);
        SupUiFactory.CreateButton(resultPanel.transform, "Menu", "В ГЛАВНОЕ МЕНЮ",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-390f, -440f), new Vector2(390f, -300f),
            new Color(0.08f, 0.16f, 0.23f, 0.98f), ToMenu);
        resultPanel.SetActive(false);
    }

    private static GameObject CreateOverlay(Transform root, string name)
    {
        Image overlay = SupUiFactory.CreatePanel(root, name, new Color(0.015f, 0.04f, 0.07f, 0.92f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        overlay.raycastTarget = true;
        return overlay.gameObject;
    }

    public static void ShowPickupReward(string message)
    {
        if (activeInstance == null || activeInstance.resultShown || activeInstance.pickupPanel == null ||
            activeInstance.pickupLabel == null || string.IsNullOrEmpty(message)) return;

        activeInstance.pickupLabel.text = message;
        activeInstance.pickupMessageEndTime = Time.time + 2.5f;
        activeInstance.pickupPanel.SetActive(true);
    }

    public static void ShowRaceEvent(string message)
    {
        // A race event must not immediately hide the result of the player's own contact.
        if (activeInstance != null && activeInstance.pickupPanel != null &&
            activeInstance.pickupPanel.activeSelf) return;
        ShowPickupReward(message);
    }

    private void Update()
    {
        if (pickupPanel != null && pickupPanel.activeSelf && Time.time >= pickupMessageEndTime)
            pickupPanel.SetActive(false);

        if (health != null)
        {
            healthBar.fillAmount = health.MaxHP > 0f ? Mathf.Clamp01(health.HP / health.MaxHP) : 0f;
            healthLabel.text = "ЗДОРОВЬЕ " + Mathf.CeilToInt(health.HP) + "/" +
                Mathf.CeilToInt(health.MaxHP);
        }
        if (stamina != null)
        {
            staminaBar.fillAmount = stamina.MaxSP > 0f ? Mathf.Clamp01(stamina.SP / stamina.MaxSP) : 0f;
            staminaLabel.text = "СИЛЫ " + Mathf.CeilToInt(stamina.SP) + "/" +
                Mathf.CeilToInt(stamina.MaxSP);
        }
        if (gameTime != null)
            timeLabel.text = "Время: " + gameTime.PlayerTime.ToString("0.00");
        if (score != null)
        {
            string direction = SupRunSession.Instance != null
                ? SupRunState.DirectionCode(SupRunSession.Instance.Direction) + " • "
                : "";
            scoreLabel.text = direction + "Счёт: " + score.score;
        }
        if (raceLabel != null)
        {
            SupRunSession session = SupRunSession.Instance;
            bool race = session != null && session.Mode == SupGameMode.Race;
            raceLabel.gameObject.SetActive(race && !EndGame.HasEnded);
            if (race) raceLabel.text = "МЕСТО\n" + session.CurrentPlace + "/" + session.TotalRacers;
        }

        if (!resultShown && EndGame.HasEnded)
            ShowResult();
    }

    private void ShowResult()
    {
        resultShown = true;
        paused = false;
        if (pickupPanel != null) pickupPanel.SetActive(false);
        if (raceLabel != null) raceLabel.gameObject.SetActive(false);
        pausePanel.SetActive(false);
        resultPanel.SetActive(true);
        SupControlState.Reset();

        SupRunSession session = SupRunSession.Instance;
        SupRouteDirection direction = session != null ? session.Direction : SupRouteDirection.Forward;
        float time = session != null
            ? session.FinalTime
            : (gameTime != null ? gameTime.PlayerTime : 0f);
        int points = score != null ? score.score : 0;
        bool race = session != null && session.Mode == SupGameMode.Race;
        string settingsName = session == null ? "" :
            (session.CustomSettings ? "Своя настройка" : SupRaceState.DifficultyName(session.Difficulty));

        resultTitle.text = EndGame.Success ? "ФИНИШ!" : "ЗАПЛЫВ ОКОНЧЕН";
        resultTitle.color = EndGame.Success ? new Color(0.35f, 1f, 0.65f) : new Color(1f, 0.45f, 0.4f);

        bool canSwitch = EndGame.Success && session != null;
        if (canSwitch && direction == SupRouteDirection.Forward && !SupRunState.ReverseUnlocked)
            canSwitch = false;
        switchDirectionButton.gameObject.SetActive(canSwitch);

        if (race)
        {
            if (EndGame.Success)
            {
                int place = session.FinalPlace;
                resultTitle.text = place == 1 ? "ПОБЕДА!" : place + " МЕСТО";
                string stats = SupRunState.DirectionCode(direction) + " • " +
                    SupRunState.DirectionName(direction) +
                    "\nГонка • " + settingsName +
                    "\nПобедитель: " + session.RaceWinnerName +
                    "\nМесто: " + place + " из " + session.TotalRacers +
                    "\nВремя: " + time.ToString("0.00") + " с";

                SupRaceResult result = session.LastRaceResult;
                if (result != null)
                {
                    if (!result.HasPreviousBest) stats += "\nПервый результат сохранён";
                    else if (result.IsNewBest) stats += "\nНовый лучший результат";
                    else stats += "\nЛучший результат: " + result.PreviousBestPlace +
                        " место • " + result.PreviousBestTime.ToString("0.00") + " с";
                    if (result.NextDifficultyUnlockedNow) stats += "\nОткрыта следующая сложность";
                }
                if (session.CustomSettings) stats += "\nСтандартный прогресс не изменён";
                else if (place != 1) stats += "\nДля следующего уровня нужно 1 место";
                stats += "\nСчёт: " + points;
                resultStats.text = stats;
            }
            else
            {
                resultTitle.text = "НЕ ФИНИШИРОВАЛ";
                resultStats.text = SupRunState.DirectionCode(direction) + " • " +
                    SupRunState.DirectionName(direction) +
                    "\nГонка • " + settingsName +
                    "\nВремя: " + time.ToString("0.00") + " с\nСчёт: " + points +
                    (health != null && health.HP <= 0f ? "\nЗдоровье закончилось" : "") +
                    "\nМесто не засчитано\nПрогресс и рекорды не изменены";
            }
        }
        else if (EndGame.Success && session != null && session.LastResult != null)
        {
            SupRunResult result = session.LastResult;
            if (!result.HasPreviousBest) resultTitle.text = "ПЕРВЫЙ ФИНИШ";
            else if (result.IsNewBest) resultTitle.text = "НОВЫЙ РЕКОРД";

            string stats = SupRunState.DirectionCode(direction) + " • " +
                SupRunState.DirectionName(direction) +
                "\nНа время • " + settingsName +
                "\nВремя: " + time.ToString("0.00") + " с";

            if (result.HasPreviousBest)
            {
                float difference = time - result.PreviousBest;
                if (Mathf.Abs(difference) < 0.005f)
                    stats += "\nРезультат равен прежнему рекорду";
                else if (difference < 0f)
                    stats += "\nНа " + Mathf.Abs(difference).ToString("0.00") + " с быстрее";
                else
                    stats += "\nНа " + difference.ToString("0.00") + " с медленнее рекорда";
            }
            else
            {
                stats += "\nПервый результат сохранён";
            }

            if (result.ReverseUnlockedNow) stats += "\nОткрыт обратный путь";
            if (session.RaceUnlockedNow) stats += "\nОткрыта гонка с ботами";
            if (session.NextDifficultyUnlockedNow) stats += "\nОткрыта следующая сложность времени";
            if (session.CustomSettings) stats += "\nСтандартный прогресс не изменён";
            stats += "\nСчёт: " + points;
            resultStats.text = stats;
        }
        else
        {
            resultStats.text = SupRunState.DirectionCode(direction) + " • " +
                SupRunState.DirectionName(direction) +
                "\nНа время" + (session != null ? " • " + settingsName : "") +
                "\nВремя: " + time.ToString("0.00") + " с\nСчёт: " + points +
                (health != null && health.HP <= 0f ? "\nЗдоровье закончилось" : "") +
                "\nПрогресс и рекорды не изменены";
        }

        Text switchLabel = switchDirectionButton.GetComponentInChildren<Text>();
        if (switchLabel != null)
            switchLabel.text = direction == SupRouteDirection.Forward
                ? "ПЛЫТЬ ОБРАТНО"
                : "ПЛЫТЬ ТУДА";
    }

    private void TogglePause()
    {
        if (resultShown) return;
        SetPaused(!paused);
    }

    private void SetPaused(bool value)
    {
        paused = value;
        pausePanel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        GameSettings.IsPlaying = !paused;
        SupControlState.Reset();
    }

    private void SwitchDirection()
    {
        SupRunSession session = SupRunSession.Instance;
        if (session == null || !EndGame.Success) return;

        SupRouteDirection next = session.Direction == SupRouteDirection.Forward
            ? SupRouteDirection.Reverse
            : SupRouteDirection.Forward;
        if (SupRunState.SelectDirection(next))
        {
            SupRaceState.EnsureSelectionValid(next);
            Restart();
        }
    }

    private void Restart()
    {
        Time.timeScale = 1f;
        SupControlState.Reset();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ToMenu()
    {
        Time.timeScale = 1f;
        SupControlState.Reset();
        SceneManager.LoadScene("Menu");
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && !resultShown && !paused) SetPaused(true);
        if (pauseStatus) SupControlState.Reset();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && !resultShown && !paused) SetPaused(true);
        if (!hasFocus) SupControlState.Reset();
    }

    private void OnDestroy()
    {
        if (activeInstance == this) activeInstance = null;
        SupControlState.Reset();
    }
}
