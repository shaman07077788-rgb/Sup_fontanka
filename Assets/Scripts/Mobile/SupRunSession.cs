using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SupRunSession : MonoBehaviour
{
    public static SupRunSession Instance { get; private set; }

    public SupRouteDirection Direction { get; private set; }
    public SupGameMode Mode { get; private set; }
    public SupDifficulty Difficulty { get; private set; }
    public bool CustomSettings { get; private set; }
    public SupRunResult LastResult { get; private set; }
    public SupRaceResult LastRaceResult { get; private set; }
    public float FinalTime { get; private set; }
    public int FinalPlace { get; private set; }
    public string RaceWinnerName { get; private set; }
    public int TotalRacers => Mode == SupGameMode.Race ? raceBots.Count + 1 : 1;
    public bool RaceUnlockedNow { get; private set; }
    public bool NextDifficultyUnlockedNow { get; private set; }
    public bool IsResolving => deathSequenceStarted || resolved;
    public float ElapsedTime => gameTime != null ? gameTime.PlayerTime : Time.timeSinceLevelLoad;

    [SerializeField] private float deathEffectDuration = 1.8f;

    private readonly List<SupRaceBot> raceBots = new List<SupRaceBot>();
    private GameObject player;
    private Health playerHealth;
    private PersRBController playerMovement;
    private Rigidbody playerBody;
    private InGameTime gameTime;
    private float nextPlayerRacerContact;
    private float startZ;
    private float finishZ;
    private bool finishRequested;
    private bool deathRequested;
    private bool deathSequenceStarted;
    private bool resolved;

    public int CurrentPlace
    {
        get
        {
            if (Mode != SupGameMode.Race || player == null) return 1;
            float playerProgress = SupRaceState.RouteProgress(player.transform.position.z, startZ, finishZ);
            int ahead = 0;
            for (int i = 0; i < raceBots.Count; i++)
            {
                SupRaceBot bot = raceBots[i];
                if (bot != null && !bot.Eliminated &&
                    (bot.Finished || bot.Progress > playerProgress + 0.0005f)) ahead++;
            }
            return Mathf.Clamp(ahead + 1, 1, TotalRacers);
        }
    }

    private void Awake()
    {
        Instance = this;
        Direction = SupRunState.SelectedDirection;
        SupRaceState.EnsureSelectionValid(Direction);
        Mode = SupRaceState.SelectedMode;
        Difficulty = SupRaceState.SelectedDifficulty;
        CustomSettings = SupRaceState.UseCustomSettings;
        LastResult = null;
        LastRaceResult = null;
        FinalTime = 0f;
        FinalPlace = 0;
        RaceWinnerName = "";
        nextPlayerRacerContact = 0f;
        RaceUnlockedNow = false;
        NextDifficultyUnlockedNow = false;
        SupControlState.Reset();
        gameTime = FindObjectOfType<InGameTime>();

        ConfigurePlayer();
        ConfigureFinish();
        ConfigureRaceBots();
    }

    private void ConfigurePlayer()
    {
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        playerHealth = player.GetComponent<Health>();
        playerMovement = player.GetComponent<PersRBController>();
        playerBody = player.GetComponent<Rigidbody>();
        ApplyAppearance(player.transform);

        if (Direction == SupRouteDirection.Forward) return;

        Vector3 startPosition = new Vector3(player.transform.position.x,
            player.transform.position.y, -770f);
        Quaternion startRotation = Quaternion.Euler(0f, 180f, 0f);
        SetPlayerPose(startPosition, startRotation);
    }

    private void SetPlayerPose(Vector3 position, Quaternion rotation)
    {
        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = position;
            body.rotation = rotation;
        }

        player.transform.SetPositionAndRotation(position, rotation);
    }

    private static void ApplyAppearance(Transform playerRoot)
    {
        string[] heroNames = { "metarig6-11", "girl_supper", "racer 1" };
        int selectedHero = Mathf.Clamp(SupRunState.SelectedHero, 0, heroNames.Length - 1);
        for (int i = 0; i < heroNames.Length; i++)
        {
            Transform hero = FindDirectChild(playerRoot, heroNames[i]);
            if (hero != null) hero.gameObject.SetActive(i == selectedHero);
        }

        Transform board = FindChildRecursive(playerRoot, "sup2_2");
        if (board == null) return;

        SupRunState.RecolorBoard(board.gameObject, SupRunState.SelectedBoard);
    }

    private void ConfigureFinish()
    {
        FinishLineTrigger finish = FindObjectOfType<FinishLineTrigger>();
        if (finish != null && Direction == SupRouteDirection.Reverse)
            finish.transform.position = new Vector3(0.17f, 12.6f, 31.17f);

        startZ = player != null ? player.transform.position.z :
            (Direction == SupRouteDirection.Forward ? 28f : -770f);
        finishZ = finish != null ? finish.transform.position.z :
            (Direction == SupRouteDirection.Forward ? -777f : 31.17f);
    }

    private void ConfigureRaceBots()
    {
        NavAgentBot[] existingBots = FindObjectsOfType<NavAgentBot>();
        if (Mode != SupGameMode.Race)
        {
            foreach (NavAgentBot bot in existingBots) bot.gameObject.SetActive(false);
            return;
        }

        if (existingBots.Length == 0 || existingBots[0] == null)
        {
            Debug.LogError("SUP race: no existing bot was found in the scene.");
            return;
        }

        NavAgentBot source = existingBots[0];
        for (int i = 1; i < existingBots.Length; i++) existingBots[i].gameObject.SetActive(false);
        source.gameObject.SetActive(true);
        float baseY = source.transform.position.y;
        float baseYaw = source.transform.rotation.eulerAngles.y;
        int directionSign = SupRunState.DirectionSign(Direction);
        int botCount = Mathf.Clamp(SupRaceState.BotCount, 1, 7);

        for (int i = 0; i < botCount; i++)
        {
            GameObject botObject = i == 0 ? source.gameObject :
                Instantiate(source.gameObject, source.transform.position, source.transform.rotation);
            botObject.name = "Race Bot " + (i + 1);
            botObject.SetActive(true);

            float lane = LaneForIndex(i);
            botObject.transform.position = new Vector3(lane, baseY, startZ);
            botObject.transform.rotation = Quaternion.Euler(0f,
                baseYaw + (Direction == SupRouteDirection.Reverse ? 180f : 0f), 0f);

            SupRaceBot raceBot = botObject.GetComponent<SupRaceBot>();
            if (raceBot == null) raceBot = botObject.AddComponent<SupRaceBot>();
            float individualPace = IndividualPace(i);
            raceBot.Configure(this, directionSign, startZ, finishZ, lane,
                8f * SupRaceState.BotSpeedMultiplier * individualPace, Difficulty, i);
            ApplyBotAppearance(botObject.transform, i);
            raceBots.Add(raceBot);
        }
    }

    private static float LaneForIndex(int index)
    {
        float[] lanes = { -12f, -6f, 6f, 12f, -2.5f, 2.5f, 9f };
        return lanes[Mathf.Clamp(index, 0, lanes.Length - 1)];
    }

    private static float IndividualPace(int index)
    {
        float[] pace = { 0.98f, 1f, 1.02f, 0.99f, 1.01f, 0.975f, 1.015f };
        return pace[Mathf.Clamp(index, 0, pace.Length - 1)];
    }

    private static void ApplyBotAppearance(Transform botRoot, int index)
    {
        string[] heroNames = { "metarig6-11", "girl_supper", "racer 1" };
        int selectedHero = Mathf.Clamp(SupRunState.SelectedHero, 0, heroNames.Length - 1);
        int firstAvailableHero = (selectedHero + 1) % heroNames.Length;
        int secondAvailableHero = (selectedHero + 2) % heroNames.Length;
        int heroIndex = index % 2 == 0 ? firstAvailableHero : secondAvailableHero;
        Transform activeHero = null;

        for (int i = 0; i < heroNames.Length; i++)
        {
            Transform hero = FindChildRecursive(botRoot, heroNames[i]);
            if (hero == null) continue;
            hero.gameObject.SetActive(i == heroIndex);
            if (i == heroIndex) activeHero = hero;
        }

        if (activeHero != null) RecolorBotCharacter(activeHero, heroIndex, index);

        Transform board = FindChildRecursive(botRoot, "sup2_2");
        if (board != null)
            SupRunState.RecolorBoard(board.gameObject, BotBoardColorIndex(index));
    }

    private static void RecolorBotCharacter(Transform heroRoot, int heroIndex, int variant)
    {
        Color[] accentColors =
        {
            new Color(0.12f, 0.48f, 0.95f, 1f),
            new Color(1f, 0.38f, 0.08f, 1f),
            new Color(0.05f, 0.72f, 0.58f, 1f),
            new Color(0.62f, 0.24f, 0.85f, 1f),
            new Color(0.9f, 0.12f, 0.2f, 1f),
            new Color(0.3f, 0.72f, 0.12f, 1f),
            new Color(0.95f, 0.42f, 0.65f, 1f)
        };
        Color accent = accentColors[variant % accentColors.Length];

        if (heroIndex == 0)
        {
            TintRenderer(FindChildRecursive(heroRoot, "Robo_metarig"), accent);
            return;
        }

        if (heroIndex == 2)
        {
            RecolorMaleSuit(FindChildRecursive(heroRoot, "Ch20"), variant / 2);
            return;
        }

        if (heroIndex != 1) return;

        Color[] hairColors =
        {
            new Color(0.22f, 0.1f, 0.045f, 1f),
            new Color(0.95f, 0.72f, 0.28f, 1f),
            new Color(0.055f, 0.045f, 0.04f, 1f),
            new Color(0.5f, 0.12f, 0.045f, 1f),
            new Color(0.38f, 0.2f, 0.09f, 1f),
            new Color(0.72f, 0.74f, 0.78f, 1f),
            new Color(0.8f, 0.32f, 0.1f, 1f)
        };
        TintRenderer(FindChildRecursive(heroRoot, "Ch02_Cloth"), accent);
        TintRenderer(FindChildRecursive(heroRoot, "Ch02_Sneakers"), accent);
        TintRenderer(FindChildRecursive(heroRoot, "Ch02_Hair"),
            hairColors[variant % hairColors.Length]);
    }

    private static void RecolorMaleSuit(Transform target, int variant)
    {
        if (target == null) return;
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null) return;

        string[] textureNames = { "Blue", "Gold", "Violet", "Teal" };
        string resourcePath = "BotSuits/Ch20_Suit_" +
            textureNames[variant % textureNames.Length];
        Texture2D suitTexture = Resources.Load<Texture2D>(resourcePath);
        if (suitTexture == null)
        {
            Debug.LogWarning("SUP race: male suit texture was not found at " + resourcePath);
            return;
        }

        Material[] materials = renderer.materials;
        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];
            if (material != null && material.HasProperty("_MainTex"))
                material.SetTexture("_MainTex", suitTexture);
        }
        renderer.materials = materials;
    }

    private static int BotBoardColorIndex(int botIndex)
    {
        int[] colors = { 10, 4, 1, 6, 7, 8, 15, 19 };
        int selectedBoard = SupRunState.SelectedBoard;
        int remaining = Mathf.Max(0, botIndex);
        for (int i = 0; i < colors.Length; i++)
        {
            if (colors[i] == selectedBoard) continue;
            if (remaining == 0) return colors[i];
            remaining--;
        }
        return colors[Mathf.Max(0, botIndex) % colors.Length];
    }

    private static void TintRenderer(Transform target, Color color)
    {
        if (target == null) return;
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null) return;

        Material[] materials = renderer.materials;
        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];
            if (material != null && material.HasProperty("_Color")) material.color = color;
        }
        renderer.materials = materials;
    }

    private static Transform FindDirectChild(Transform parent, string childName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == childName) return child;
        }
        return null;
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent.name == childName) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform result = FindChildRecursive(parent.GetChild(i), childName);
            if (result != null) return result;
        }
        return null;
    }

    private void FixedUpdate()
    {
        if (Mode != SupGameMode.Race || resolved || deathSequenceStarted || EndGame.HasEnded) return;
        ResolveBotContacts();
        ResolvePlayerContacts();
    }

    private void ResolveBotContacts()
    {
        for (int i = 0; i < raceBots.Count; i++)
        {
            SupRaceBot first = raceBots[i];
            if (first == null || !first.CanRacerContact) continue;
            for (int j = i + 1; j < raceBots.Count; j++)
            {
                SupRaceBot second = raceBots[j];
                if (second == null || !second.CanRacerContact) continue;
                if (!HasRacerContact(first.Position, second.Position, out float side)) continue;

                float speedDifference = (first.CurrentSpeed - second.CurrentSpeed) * 0.08f;
                first.ApplyRacerContact(side, Mathf.Clamp(1.1f - speedDifference, 0.7f, 1.8f));
                second.ApplyRacerContact(-side, Mathf.Clamp(1.1f + speedDifference, 0.7f, 1.8f));
                break;
            }
        }
    }

    private void ResolvePlayerContacts()
    {
        if (player == null || playerMovement == null || Time.time < nextPlayerRacerContact) return;
        for (int i = 0; i < raceBots.Count; i++)
        {
            SupRaceBot bot = raceBots[i];
            if (bot == null || !bot.CanRacerContact) continue;
            if (!HasRacerContact(player.transform.position, bot.Position, out float playerSide)) continue;

            float playerSpeed = 8f;
            if (playerBody != null)
            {
                Vector3 velocity = playerBody.velocity;
                playerSpeed = Mathf.Sqrt(velocity.x * velocity.x + velocity.z * velocity.z);
            }

            float playerAdvantage = (playerSpeed - bot.CurrentSpeed) * 0.08f;
            bot.ApplyRacerContact(-playerSide, Mathf.Clamp(1.3f + playerAdvantage, 0.8f, 2.3f));
            playerMovement.ApplyRacerContact(bot.Position,
                Mathf.Clamp(2f - playerAdvantage, 1.2f, 3.2f));
            nextPlayerRacerContact = Time.time + 0.65f;
            break;
        }
    }

    private static bool HasRacerContact(Vector3 first, Vector3 second, out float side)
    {
        float deltaX = first.x - second.x;
        float deltaZ = first.z - second.z;
        side = Mathf.Abs(deltaX) > 0.05f ? Mathf.Sign(deltaX) :
            (Mathf.Abs(deltaZ) > 0.01f ? Mathf.Sign(deltaZ) : 1f);
        return Mathf.Abs(deltaX) <= 2f && Mathf.Abs(deltaZ) <= 2.4f &&
            deltaX * deltaX + deltaZ * deltaZ <= 5.2f;
    }

    public void NotifyBotFinished(SupRaceBot bot)
    {
        if (bot == null || resolved) return;
        SupPortraitGameUI.ShowRaceEvent(bot.DisplayName + " финишировал");
    }

    public void NotifyBotEliminated(SupRaceBot bot)
    {
        if (bot == null || resolved) return;
        SupPortraitGameUI.ShowRaceEvent(bot.DisplayName + " выбыл");
    }

    public void RequestPlayerFinish(Collider other)
    {
        if (resolved || deathSequenceStarted || other == null || !other.CompareTag("Player")) return;
        Health health = other.GetComponentInParent<Health>();
        if (health != null) playerHealth = health;
        finishRequested = true;
    }

    public void RequestPlayerDeath()
    {
        if (!resolved && !deathSequenceStarted) deathRequested = true;
    }

    private void LateUpdate()
    {
        if (resolved || deathSequenceStarted) return;

        bool dead = deathRequested || (playerHealth != null && playerHealth.HP <= 0f);
        if (dead)
        {
            BeginDeathSequence();
            return;
        }

        if (finishRequested) ResolveRun(true);
    }

    private void BeginDeathSequence()
    {
        deathSequenceStarted = true;
        finishRequested = false;
        deathRequested = false;
        SupControlState.Reset();
        CaptureFinalTime();

        if (player != null)
        {
            PersRBController controller = player.GetComponent<PersRBController>();
            if (controller != null) controller.enabled = false;

            Rigidbody body = player.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }

            Sinking sinking = player.GetComponent<Sinking>();
            if (sinking != null) sinking.PlayerSink();
        }

        StartCoroutine(CompleteDeathSequence());
    }

    private IEnumerator CompleteDeathSequence()
    {
        yield return new WaitForSeconds(deathEffectDuration);
        ResolveRun(false);
    }

    private void CaptureFinalTime()
    {
        if (gameTime == null) gameTime = FindObjectOfType<InGameTime>();
        if (gameTime != null)
        {
            gameTime.StopTimer();
            FinalTime = gameTime.PlayerTime;
        }
    }

    private void ResolveRun(bool success)
    {
        resolved = true;
        finishRequested = false;
        deathRequested = false;
        SupControlState.Reset();
        CaptureFinalTime();

        if (success && Mode == SupGameMode.TimeTrial)
        {
            LastResult = SupRaceState.RegisterTimeFinish(Direction, Difficulty,
                CustomSettings, FinalTime, out bool raceUnlockedNow,
                out bool nextDifficultyUnlockedNow);
            RaceUnlockedNow = raceUnlockedNow;
            NextDifficultyUnlockedNow = nextDifficultyUnlockedNow;
        }
        else if (success && Mode == SupGameMode.Race)
        {
            int finishedBeforePlayer = 0;
            for (int i = 0; i < raceBots.Count; i++)
            {
                SupRaceBot bot = raceBots[i];
                if (bot != null && bot.Finished && bot.FinishTime <= FinalTime + 0.0001f)
                    finishedBeforePlayer++;
            }
            FinalPlace = Mathf.Clamp(finishedBeforePlayer + 1, 1, TotalRacers);
            RaceWinnerName = DetermineRaceWinner();
            LastRaceResult = SupRaceState.RegisterRaceFinish(Direction, Difficulty,
                CustomSettings, FinalPlace, TotalRacers, FinalTime);
            NextDifficultyUnlockedNow = LastRaceResult.NextDifficultyUnlockedNow;
        }

        EndGame endGame = FindObjectOfType<EndGame>();
        if (endGame == null)
        {
            Debug.LogError("SUP run: EndGame was not found; the run result cannot be shown.");
            return;
        }

        if (success) endGame.GameComplete();
        else endGame.GameFail();
    }

    private string DetermineRaceWinner()
    {
        if (FinalPlace == 1) return "Игрок";
        SupRaceBot winner = null;
        for (int i = 0; i < raceBots.Count; i++)
        {
            SupRaceBot bot = raceBots[i];
            if (bot == null || bot.Eliminated || !bot.Finished ||
                bot.FinishTime > FinalTime + 0.0001f) continue;
            if (winner == null || bot.FinishTime < winner.FinishTime) winner = bot;
        }
        return winner != null ? winner.DisplayName : "Соперник";
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
