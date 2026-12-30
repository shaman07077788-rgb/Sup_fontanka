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
    private Button resultActionButton;
    private Text resultActionLabel;
    private GameObject pickupPanel;
    private Text pickupLabel;
    private float pickupMessageEndTime;
    private bool paused;
    private bool resultShown;
    private static SupPortraitGameUI activeInstance;

    private GameObject boardShopPanel;
    private Image boardSwatch;
    private Text boardNameLabel;
    private Text boardWalletLabel;
    private Button boardActionButton;
    private Text boardActionLabel;
    private int shopBoardIndex;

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
        SupUiFactory.CreateButton(pausePanel.transform, "Restart", "ПОВТОРИТЬ ЭТАП",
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
        resultTitle = SupUiFactory.CreateLabel(resultPanel.transform, "Result Title", "", 62,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-490f, 490f), new Vector2(490f, 630f));
        resultTitle.resizeTextForBestFit = true;
        resultTitle.resizeTextMinSize = 36;
        resultTitle.resizeTextMaxSize = 62;

        resultStats = SupUiFactory.CreateLabel(resultPanel.transform, "Result Stats", "", 34,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-480f, 160f), new Vector2(480f, 480f));
        resultStats.resizeTextForBestFit = true;
        resultStats.resizeTextMinSize = 24;
        resultStats.resizeTextMaxSize = 34;

        BuildBoardShop(resultPanel.transform);

        resultActionButton = SupUiFactory.CreateButton(resultPanel.transform, "Result Action", "ДАЛЬШЕ",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-430f, -290f), new Vector2(430f, -150f),
            new Color(0.03f, 0.72f, 0.48f, 0.98f), OnResultAction);
        resultActionLabel = resultActionButton.GetComponentInChildren<Text>();

        SupUiFactory.CreateButton(resultPanel.transform, "Menu", "В ГЛАВНОЕ МЕНЮ",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-390f, -450f), new Vector2(390f, -310f),
            new Color(0.08f, 0.16f, 0.23f, 0.98f), ToMenu);
        resultPanel.SetActive(false);
    }

    private void BuildBoardShop(Transform root)
    {
        Image background = SupUiFactory.CreatePanel(root, "Between Runs Board Shop",
            new Color(0.03f, 0.11f, 0.17f, 0.96f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-480f, -140f), new Vector2(480f, 140f));
        boardShopPanel = background.gameObject;

        SupUiFactory.CreateLabel(boardShopPanel.transform, "Shop Header",
            "САП МЕЖДУ ЗАПЛЫВАМИ • НЕОБЯЗАТЕЛЬНО", 26, new Color(0.65f, 0.9f, 1f),
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-450f, 88f), new Vector2(450f, 126f));
        boardSwatch = SupUiFactory.CreatePanel(boardShopPanel.transform, "Board Color", Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-440f, 32f), new Vector2(-370f, 82f));
        boardNameLabel = SupUiFactory.CreateLabel(boardShopPanel.transform, "Board Name", "", 32,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-355f, 30f), new Vector2(440f, 84f));
        boardWalletLabel = SupUiFactory.CreateLabel(boardShopPanel.transform, "Wallet", "", 26,
            new Color(1f, 0.86f, 0.35f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-440f, -8f), new Vector2(440f, 26f));

        SupUiFactory.CreateButton(boardShopPanel.transform, "Previous Board", "‹",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-440f, -122f), new Vector2(-320f, -25f),
            new Color(0.03f, 0.58f, 0.75f, 0.98f), () => CycleShopBoard(-1));
        SupUiFactory.CreateButton(boardShopPanel.transform, "Next Board", "›",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(320f, -122f), new Vector2(440f, -25f),
            new Color(0.03f, 0.58f, 0.75f, 0.98f), () => CycleShopBoard(1));
        boardActionButton = SupUiFactory.CreateButton(boardShopPanel.transform, "Board Action", "",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-300f, -122f), new Vector2(300f, -25f),
            new Color(0.95f, 0.55f, 0.1f, 0.98f), BuyOrSelectShopBoard);
        boardActionLabel = boardActionButton.GetComponentInChildren<Text>();
    }

    private static GameObject CreateOverlay(Transform root, string name)
    {
        Image overlay = SupUiFactory.CreatePanel(root, name, new Color(0.015f, 0.04f, 0.07f, 0.94f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        overlay.raycastTarget = true;
        return overlay.gameObject;
    }

    public void PrepareForRun()
    {
        resultShown = false;
        paused = false;
        Time.timeScale = 1f;
        GameSettings.IsPlaying = true;
        SupControlState.Reset();
        if (pausePanel != null) pausePanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(false);
        if (pickupPanel != null) pickupPanel.SetActive(false);
        if (raceLabel != null) raceLabel.gameObject.SetActive(false);
        if (timeLabel != null) timeLabel.color = Color.white;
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

        SupRunSession session = SupRunSession.Instance;
        if (session != null && session.HasTimeLimit)
        {
            float remaining = session.RemainingTime;
            timeLabel.text = "Осталось: " + FormatRemainingTime(remaining);
            timeLabel.color = remaining <= 10f
                ? new Color(1f, 0.38f, 0.32f)
                : Color.white;
        }
        else
        {
            if (gameTime != null) timeLabel.text = "Время: " + gameTime.PlayerTime.ToString("0.00");
            else if (session != null) timeLabel.text = "Время: " + session.ElapsedTime.ToString("0.00");
            timeLabel.color = Color.white;
        }
        if (score != null)
        {
            string direction = session != null ? SupRunState.DirectionCode(session.Direction) + " • " : "";
            scoreLabel.text = direction + "Счёт: " + score.score;
        }
        if (raceLabel != null)
        {
            bool race = session != null && session.Mode == SupGameMode.Race;
            raceLabel.gameObject.SetActive(race && !EndGame.HasEnded && !resultShown);
            if (race) raceLabel.text = "МЕСТО\n" + session.CurrentPlace + "/" + session.TotalRacers;
        }

        if (!resultShown && EndGame.HasEnded) ShowResult();
    }

    private static string FormatRemainingTime(float seconds)
    {
        float safeSeconds = Mathf.Max(0f, seconds);
        if (safeSeconds < 10f)
        {
            int wholePart = Mathf.FloorToInt(safeSeconds);
            int tenths = Mathf.FloorToInt((safeSeconds - wholePart) * 10f + 0.0001f);
            return "00:" + wholePart.ToString("00") + "." + tenths;
        }
        int wholeSeconds = Mathf.CeilToInt(safeSeconds);
        return (wholeSeconds / 60).ToString("00") + ":" +
            (wholeSeconds % 60).ToString("00");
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
        float time = session != null ? session.FinalTime : (gameTime != null ? gameTime.PlayerTime : 0f);
        int points = score != null ? score.score : 0;
        bool race = session != null && session.Mode == SupGameMode.Race;
        bool success = EndGame.Success;
        bool advanced = session != null && session.CampaignAdvancedNow;
        bool completed = session != null && session.CampaignCompletedNow;
        string settingsName = session == null ? "" :
            (session.CustomSettings ? "Своя настройка" : SupRaceState.DifficultyName(session.Difficulty));
        string stageName = session != null && !session.CustomSettings
            ? "Этап " + (session.StageIndex + 1) + "/" + SupRaceState.CampaignStageCount + "\n"
            : "";

        resultTitle.text = success ? "ФИНИШ!" : "ЗАПЛЫВ ОКОНЧЕН";
        resultTitle.color = success ? new Color(0.35f, 1f, 0.65f) : new Color(1f, 0.45f, 0.4f);
        string stats = stageName + SupRunState.DirectionCode(direction) + " • " +
            SupRunState.DirectionName(direction) + "\n" + SupRaceState.ModeName(
                race ? SupGameMode.Race : SupGameMode.TimeTrial) +
            (string.IsNullOrEmpty(settingsName) ? "" : " • " + settingsName) +
            "\nВремя: " + time.ToString("0.00") + " с";

        if (race && success && session != null)
        {
            int place = session.FinalPlace;
            resultTitle.text = place == 1 ? "ПОБЕДА!" : "НУЖНО 1 МЕСТО";
            if (place != 1) resultTitle.color = new Color(1f, 0.72f, 0.25f);
            stats += "\nПобедитель: " + session.RaceWinnerName +
                "\nМесто: " + place + " из " + session.TotalRacers;
            SupRaceResult raceResult = session.LastRaceResult;
            if (raceResult != null)
            {
                if (!raceResult.HasPreviousBest) stats += "\nПервый результат сохранён";
                else if (raceResult.IsNewBest) stats += "\nНовый лучший результат";
                else stats += "\nЛучший результат: " + raceResult.PreviousBestPlace +
                    " место • " + raceResult.PreviousBestTime.ToString("0.00") + " с";
            }
            if (place != 1 && !session.CustomSettings)
                stats += "\nЭтап не засчитан — повторите заплыв";
        }
        else if (success && session != null && session.LastResult != null)
        {
            SupRunResult timeResult = session.LastResult;
            if (!timeResult.HasPreviousBest) resultTitle.text = "ПЕРВЫЙ ФИНИШ";
            else if (timeResult.IsNewBest) resultTitle.text = "НОВЫЙ РЕКОРД";
            if (timeResult.HasPreviousBest)
            {
                float difference = time - timeResult.PreviousBest;
                if (Mathf.Abs(difference) < 0.005f) stats += "\nРезультат равен прежнему рекорду";
                else if (difference < 0f)
                    stats += "\nНа " + Mathf.Abs(difference).ToString("0.00") + " с быстрее";
                else stats += "\nНа " + difference.ToString("0.00") + " с медленнее рекорда";
            }
            else stats += "\nПервый результат сохранён";
        }
        else if (!success)
        {
            bool expired = session != null && session.TimeExpired;
            resultTitle.text = race ? "НЕ ФИНИШИРОВАЛ" : (expired ? "ВРЕМЯ ВЫШЛО" : "ЗАПЛЫВ ОКОНЧЕН");
            if (expired)
                stats += "\nЛимит " + session.TimeLimitSeconds.ToString("0") + " с истёк";
            else if (health != null && health.HP <= 0f) stats += "\nЗдоровье закончилось";
            stats += "\nЭтап не засчитан — повторите заплыв";
        }

        stats += "\nСчёт: " + points;
        if (session != null && session.CustomSettings)
            stats += "\nСвободный заплыв: прогресс кампании не изменён";
        else if (completed)
            stats += "\nВсе 12 заплывов пройдены!\nОткрыты «Своя настройка» и свободный выбор";
        else if (advanced)
            stats += "\nПройдено этапов: " + SupRaceState.CompletedStages + "/12" +
                "\nДальше: " + SupRaceState.CampaignStageName(SupRaceState.CompletedStages);

        resultStats.text = stats;
        if (completed) resultActionLabel.text = "ОТКРЫТЬ СВОБОДНУЮ ИГРУ";
        else if (advanced)
            resultActionLabel.text = "ДАЛЬШЕ • ЭТАП " + (SupRaceState.CompletedStages + 1) + "/12";
        else if (!SupRaceState.IsCampaignComplete) resultActionLabel.text = "ПОВТОРИТЬ ТЕКУЩИЙ ЭТАП";
        else resultActionLabel.text = "ЕЩЁ РАЗ";

        shopBoardIndex = SupRunState.SelectedBoard;
        RefreshBoardShop();
    }

    private void CycleShopBoard(int delta)
    {
        shopBoardIndex = (shopBoardIndex + delta + SupRunState.BoardCount) % SupRunState.BoardCount;
        RefreshBoardShop();
    }

    private void BuyOrSelectShopBoard()
    {
        if (shopBoardIndex == SupRunState.SelectedBoard) return;
        if (!SupRunState.IsBoardOwned(shopBoardIndex) && !SupRunState.TryPurchaseBoard(shopBoardIndex))
        {
            RefreshBoardShop();
            return;
        }
        SupRunState.SelectedBoard = shopBoardIndex;
        RefreshBoardShop();
    }

    private void RefreshBoardShop()
    {
        if (boardShopPanel == null) return;
        bool owned = SupRunState.IsBoardOwned(shopBoardIndex);
        bool selected = shopBoardIndex == SupRunState.SelectedBoard;
        boardSwatch.color = SupRunState.BoardColor(shopBoardIndex);
        boardNameLabel.text = SupRunState.BoardName(shopBoardIndex) + " • " + (shopBoardIndex + 1) +
            "/" + SupRunState.BoardCount;
        boardWalletLabel.text = "Кошелёк: " + SupRunState.Money + " ₽" +
            (owned ? " • куплен" : " • цена " + SupRunState.BoardPurchasePrice + " ₽");
        boardActionLabel.text = selected ? "ВЫБРАН" :
            (owned ? "ВЫБРАТЬ" : (SupRunState.Money >= SupRunState.BoardPurchasePrice
                ? "КУПИТЬ И ВЫБРАТЬ • 500 ₽" : "НУЖНО 500 ₽"));
        boardActionButton.interactable = !selected && (owned ||
            SupRunState.Money >= SupRunState.BoardPurchasePrice);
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

    private void OnResultAction()
    {
        SupRunSession session = SupRunSession.Instance;
        if (session == null) return;
        if (session.CampaignCompletedNow) ToMenu();
        else Restart();
    }

    private void Restart()
    {
        Time.timeScale = 1f;
        SupControlState.Reset();
        SupRunSession session = SupRunSession.Instance;
        if (session != null) session.RestartRun();
        else Debug.LogError("SUP run: RestartRun requires an active SupRunSession.");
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
