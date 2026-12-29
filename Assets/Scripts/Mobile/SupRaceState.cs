using UnityEngine;

public enum SupGameMode
{
    TimeTrial = 0,
    Race = 1
}

public enum SupDifficulty
{
    Easy = 0,
    Normal = 1,
    Hard = 2
}

public sealed class SupRaceResult
{
    public bool HasPreviousBest { get; private set; }
    public int PreviousBestPlace { get; private set; }
    public float PreviousBestTime { get; private set; }
    public bool IsNewBest { get; private set; }
    public bool NextDifficultyUnlockedNow { get; private set; }

    public SupRaceResult(bool hasPreviousBest, int previousBestPlace,
        float previousBestTime, bool isNewBest, bool nextDifficultyUnlockedNow)
    {
        HasPreviousBest = hasPreviousBest;
        PreviousBestPlace = previousBestPlace;
        PreviousBestTime = previousBestTime;
        IsNewBest = isNewBest;
        NextDifficultyUnlockedNow = nextDifficultyUnlockedNow;
    }
}

public static class SupRaceState
{
    private const string ProgressPrefix = "SUP.RaceProgress.v1.";
    private const string CustomPrefix = "SUP.CustomRun.v1.";
    private const string CampaignProgressKey = "SUP.Campaign.CompletedStages.v1";

    public const int CampaignStageCount = 12;

    private static SupGameMode selectedMode = SupGameMode.TimeTrial;
    private static SupDifficulty selectedDifficulty = SupDifficulty.Easy;
    private static bool timeCustom;
    private static bool raceCustom;

    public static SupGameMode SelectedMode => selectedMode;
    public static SupDifficulty SelectedDifficulty => selectedDifficulty;
    public static bool UseCustomSettings => selectedMode == SupGameMode.Race ? raceCustom : timeCustom;

    // One saved integer is the contiguous number of successfully completed mandatory stages.
    public static int CompletedStages
    {
        get
        {
            EnsureCampaignMigration();
            return Mathf.Clamp(PlayerPrefs.GetInt(CampaignProgressKey, 0), 0, CampaignStageCount);
        }
    }

    public static bool IsCampaignComplete => CompletedStages >= CampaignStageCount;
    public static bool CustomUnlocked => IsCampaignComplete;
    public static int CurrentStageIndex => Mathf.Min(CompletedStages, CampaignStageCount - 1);
    public static SupGameMode CurrentMode => StageMode(CurrentStageIndex);
    public static SupDifficulty CurrentDifficulty => StageDifficulty(CurrentStageIndex);
    public static SupRouteDirection CurrentDirection => StageDirection(CurrentStageIndex);

    public static SupGameMode StageMode(int stageIndex)
    {
        int index = Mathf.Clamp(stageIndex, 0, CampaignStageCount - 1);
        return index % 4 < 2 ? SupGameMode.TimeTrial : SupGameMode.Race;
    }

    public static SupDifficulty StageDifficulty(int stageIndex)
    {
        int index = Mathf.Clamp(stageIndex, 0, CampaignStageCount - 1);
        return (SupDifficulty)(index / 4);
    }

    public static SupRouteDirection StageDirection(int stageIndex)
    {
        int index = Mathf.Clamp(stageIndex, 0, CampaignStageCount - 1);
        return index % 2 == 0 ? SupRouteDirection.Forward : SupRouteDirection.Reverse;
    }

    public static string CampaignStageName(int stageIndex)
    {
        int index = Mathf.Clamp(stageIndex, 0, CampaignStageCount - 1);
        return (index + 1) + "/" + CampaignStageCount + " • " +
            DifficultyName(StageDifficulty(index)) + " • " + ModeName(StageMode(index)) +
            " • " + SupRunState.DirectionName(StageDirection(index));
    }

    public static void ApplyCurrentCampaignStage()
    {
        if (IsCampaignComplete) return;
        int stage = CompletedStages;
        selectedMode = StageMode(stage);
        selectedDifficulty = StageDifficulty(stage);
        timeCustom = false;
        raceCustom = false;
        SupRunState.SelectDirection(StageDirection(stage));
    }

    public static void ResetSelection()
    {
        timeCustom = false;
        raceCustom = false;
        if (!IsCampaignComplete)
        {
            ApplyCurrentCampaignStage();
            return;
        }
        selectedMode = SupGameMode.TimeTrial;
        selectedDifficulty = SupDifficulty.Easy;
    }

    public static bool SelectMode(SupGameMode mode)
    {
        if (!IsCampaignComplete) return false;
        selectedMode = mode;
        EnsureSelectionValid(SupRunState.SelectedDirection);
        return true;
    }

    public static bool SelectDifficulty(SupDifficulty difficulty)
    {
        if (!IsCampaignComplete) return false;
        selectedDifficulty = difficulty;
        SetCustom(false);
        return true;
    }

    public static bool SetCustom(bool value)
    {
        if (!CustomUnlocked) return false;
        if (selectedMode == SupGameMode.Race) raceCustom = value;
        else timeCustom = value;
        return true;
    }

    public static void EnsureSelectionValid(SupRouteDirection direction)
    {
        if (!IsCampaignComplete)
        {
            ApplyCurrentCampaignStage();
            return;
        }

        // After the campaign all standard combinations and both custom modes are available.
        if (selectedMode != SupGameMode.TimeTrial && selectedMode != SupGameMode.Race)
            selectedMode = SupGameMode.TimeTrial;
        if (selectedDifficulty != SupDifficulty.Easy &&
            selectedDifficulty != SupDifficulty.Normal && selectedDifficulty != SupDifficulty.Hard)
            selectedDifficulty = SupDifficulty.Easy;
    }

    public static bool IsDifficultyUnlocked(SupGameMode mode,
        SupRouteDirection direction, SupDifficulty difficulty)
    {
        if (IsCampaignComplete) return true;
        int stage = CompletedStages;
        return direction == StageDirection(stage) && mode == StageMode(stage) &&
            difficulty == StageDifficulty(stage);
    }

    public static bool IsRaceUnlocked(SupRouteDirection direction)
    {
        if (IsCampaignComplete) return true;
        int stage = CompletedStages;
        return direction == StageDirection(stage) && StageMode(stage) == SupGameMode.Race;
    }

    private static void EnsureCampaignMigration()
    {
        if (PlayerPrefs.HasKey(CampaignProgressKey)) return;

        int confirmed = 0;
        while (confirmed < CampaignStageCount && HasConfirmedLegacyStage(confirmed)) confirmed++;
        PlayerPrefs.SetInt(CampaignProgressKey, confirmed);
        PlayerPrefs.Save();
    }

    private static bool HasConfirmedLegacyStage(int stageIndex)
    {
        SupRouteDirection direction = StageDirection(stageIndex);
        EnsureLegacyMigration(direction);
        return StageMode(stageIndex) == SupGameMode.TimeTrial
            ? HasProgress(TimeCompletedKey(direction, StageDifficulty(stageIndex)))
            : HasProgress(RaceWonKey(direction, StageDifficulty(stageIndex)));
    }

    private static void EnsureLegacyMigration(SupRouteDirection direction)
    {
        string migrationKey = ProgressPrefix + "LegacyMigrated." + SupRunState.DirectionCode(direction);
        if (HasProgress(migrationKey)) return;

        // A legacy normal-time record proves only time finishes, never a race victory.
        if (SupRunState.TryGetBest(direction, out float legacyBest) && legacyBest > 0f)
        {
            PlayerPrefs.SetInt(TimeCompletedKey(direction, SupDifficulty.Easy), 1);
            PlayerPrefs.SetInt(TimeCompletedKey(direction, SupDifficulty.Normal), 1);
        }
        PlayerPrefs.SetInt(migrationKey, 1);
        PlayerPrefs.Save();
    }

    private static bool TryAdvanceCampaign(SupRouteDirection direction,
        SupGameMode mode, SupDifficulty difficulty, bool custom, bool success)
    {
        if (custom || !success || IsCampaignComplete) return false;
        int stage = CompletedStages;
        if (direction != StageDirection(stage) || mode != StageMode(stage) ||
            difficulty != StageDifficulty(stage)) return false;

        PlayerPrefs.SetInt(CampaignProgressKey, stage + 1);
        PlayerPrefs.Save();
        if (stage + 1 < CampaignStageCount) ApplyCurrentCampaignStage();
        return true;
    }

    public static SupRunResult RegisterTimeFinish(SupRouteDirection direction,
        SupDifficulty difficulty, bool custom, float time,
        out bool raceUnlockedNow, out bool nextDifficultyUnlockedNow)
    {
        EnsureLegacyMigration(direction);
        int previousStage = CompletedStages;
        bool reverseWasUnlocked = SupRunState.ReverseUnlocked;
        float validTime = Mathf.Max(0f, time);

        SupRunResult result;
        if (!custom && difficulty == SupDifficulty.Normal)
        {
            result = SupRunState.RegisterSuccessfulFinish(direction, validTime);
        }
        else
        {
            bool hasPrevious = TryGetTimeBest(direction, difficulty, custom, out float previousBest);
            bool isNewBest = !hasPrevious || validTime < previousBest;
            if (isNewBest) PlayerPrefs.SetFloat(TimeBestKey(direction, difficulty, custom), validTime);

            bool reverseUnlockedNow = false;
            if (!custom && direction == SupRouteDirection.Forward)
            {
                SupRunState.UnlockReverse();
                reverseUnlockedNow = !reverseWasUnlocked;
            }
            PlayerPrefs.Save();
            result = new SupRunResult(hasPrevious, previousBest, isNewBest, reverseUnlockedNow);
        }

        if (!custom)
        {
            PlayerPrefs.SetInt(TimeCompletedKey(direction, difficulty), 1);
            PlayerPrefs.Save();
        }

        bool advanced = TryAdvanceCampaign(direction, SupGameMode.TimeTrial,
            difficulty, custom, true);
        int newStage = CompletedStages;
        raceUnlockedNow = advanced && newStage < CampaignStageCount &&
            StageMode(newStage) == SupGameMode.Race && StageMode(previousStage) == SupGameMode.TimeTrial;
        nextDifficultyUnlockedNow = advanced && newStage < CampaignStageCount &&
            StageDifficulty(newStage) != StageDifficulty(previousStage);
        return result;
    }

    public static SupRaceResult RegisterRaceFinish(SupRouteDirection direction,
        SupDifficulty difficulty, bool custom, int place, int totalRacers, float time)
    {
        EnsureLegacyMigration(direction);
        int previousStage = CompletedStages;
        int validPlace = Mathf.Clamp(place, 1, Mathf.Max(1, totalRacers));
        float validTime = Mathf.Max(0f, time);

        bool hasPrevious = TryGetRaceBest(direction, difficulty, custom,
            out int previousPlace, out float previousTime);
        bool isNewBest = !hasPrevious || validPlace < previousPlace ||
            (validPlace == previousPlace && validTime < previousTime);
        if (isNewBest)
        {
            string key = RaceBestKey(direction, difficulty, custom);
            PlayerPrefs.SetInt(key + ".Place", validPlace);
            PlayerPrefs.SetFloat(key + ".Time", validTime);
        }

        if (!custom && validPlace == 1)
            PlayerPrefs.SetInt(RaceWonKey(direction, difficulty), 1);
        PlayerPrefs.Save();

        bool advanced = TryAdvanceCampaign(direction, SupGameMode.Race,
            difficulty, custom, validPlace == 1);
        int newStage = CompletedStages;
        bool nextUnlockedNow = advanced && newStage < CampaignStageCount &&
            StageDifficulty(newStage) != StageDifficulty(previousStage);
        return new SupRaceResult(hasPrevious, previousPlace, previousTime,
            isNewBest, nextUnlockedNow);
    }

    public static bool TryGetTimeBest(SupRouteDirection direction,
        SupDifficulty difficulty, bool custom, out float bestTime)
    {
        if (!custom && difficulty == SupDifficulty.Normal)
            return SupRunState.TryGetBest(direction, out bestTime);

        string key = TimeBestKey(direction, difficulty, custom);
        if (!PlayerPrefs.HasKey(key))
        {
            bestTime = 0f;
            return false;
        }
        bestTime = PlayerPrefs.GetFloat(key, 0f);
        return bestTime > 0f;
    }

    public static bool TryGetRaceBest(SupRouteDirection direction,
        SupDifficulty difficulty, bool custom, out int bestPlace, out float bestTime)
    {
        string key = RaceBestKey(direction, difficulty, custom);
        bestPlace = PlayerPrefs.GetInt(key + ".Place", 0);
        bestTime = PlayerPrefs.GetFloat(key + ".Time", 0f);
        return bestPlace > 0 && bestTime > 0f;
    }

    private static string TimeCompletedKey(SupRouteDirection direction, SupDifficulty difficulty)
    {
        return ProgressPrefix + "TimeCompleted." + SupRunState.DirectionCode(direction) + "." + difficulty;
    }

    private static string RaceWonKey(SupRouteDirection direction, SupDifficulty difficulty)
    {
        return ProgressPrefix + "RaceWon." + SupRunState.DirectionCode(direction) + "." + difficulty;
    }

    private static string TimeBestKey(SupRouteDirection direction,
        SupDifficulty difficulty, bool custom)
    {
        if (custom)
            return CustomPrefix + "TimeBest." + SupRunState.DirectionCode(direction) + "." + CustomSignature(SupGameMode.TimeTrial);
        return "SUP." + SupRunState.DirectionCode(direction) + "." + difficulty + ".BestTime.v1";
    }

    private static string RaceBestKey(SupRouteDirection direction,
        SupDifficulty difficulty, bool custom)
    {
        if (custom)
            return CustomPrefix + "RaceBest." + SupRunState.DirectionCode(direction) + "." + CustomSignature(SupGameMode.Race);
        return "SUP." + SupRunState.DirectionCode(direction) + "." + difficulty + ".RaceBest.v1";
    }

    private static bool HasProgress(string key)
    {
        return PlayerPrefs.GetInt(key, 0) == 1;
    }

    public static int BotCount
    {
        get
        {
            if (selectedMode != SupGameMode.Race) return 0;
            if (UseCustomSettings) return CustomBotCount;
            return selectedDifficulty == SupDifficulty.Easy ? 3 :
                (selectedDifficulty == SupDifficulty.Normal ? 5 : 7);
        }
    }

    public static float BotSpeedMultiplier
    {
        get
        {
            if (UseCustomSettings) return CustomBotSpeed / 100f;
            return selectedDifficulty == SupDifficulty.Easy ? 0.9f :
                (selectedDifficulty == SupDifficulty.Normal ? 1f : 1.1f);
        }
    }

    public static float ObstacleDensity
    {
        get { return Density(UseCustomSettings ? CustomObstacleLevel : (int)selectedDifficulty); }
    }

    public static float TrafficDensity
    {
        get { return Density(UseCustomSettings ? CustomTrafficLevel : (int)selectedDifficulty); }
    }

    public static float TrafficSpeedMultiplier
    {
        get
        {
            if (UseCustomSettings) return TrafficSpeed(CustomTrafficSpeedLevel);
            return selectedDifficulty == SupDifficulty.Easy ? 0.8f :
                (selectedDifficulty == SupDifficulty.Normal ? 1f : 1.15f);
        }
    }

    private static float Density(int level)
    {
        return level <= 0 ? 0.5f : (level == 1 ? 1f : 1.5f);
    }

    private static float TrafficSpeed(int level)
    {
        return level <= 0 ? 0.8f : (level == 1 ? 1f : 1.15f);
    }

    public static int CustomObstacleLevel => GetCustomInt(selectedMode, "Obstacles", 1, 0, 2);
    public static int CustomTrafficLevel => GetCustomInt(selectedMode, "Traffic", 1, 0, 2);
    public static int CustomTrafficSpeedLevel => GetCustomInt(selectedMode, "TrafficSpeed", 1, 0, 2);
    public static int CustomBotCount => GetCustomInt(SupGameMode.Race, "BotCount", 3, 1, 7);
    public static int CustomBotSpeed => GetCustomInt(SupGameMode.Race, "BotSpeed", 100, 80, 120);

    public static void CycleCustomObstacles()
    {
        int value = (GetCustomInt(selectedMode, "Obstacles", 1, 0, 2) + 1) % 3;
        SetCustomInt(selectedMode, "Obstacles", value);
    }

    public static void CycleCustomTraffic()
    {
        int value = (GetCustomInt(selectedMode, "Traffic", 1, 0, 2) + 1) % 3;
        SetCustomInt(selectedMode, "Traffic", value);
    }

    public static void CycleCustomTrafficSpeed()
    {
        int value = (GetCustomInt(selectedMode, "TrafficSpeed", 1, 0, 2) + 1) % 3;
        SetCustomInt(selectedMode, "TrafficSpeed", value);
    }

    public static void CycleCustomBotCount()
    {
        int value = CustomBotCount + 1;
        if (value > 7) value = 1;
        SetCustomInt(SupGameMode.Race, "BotCount", value);
    }

    public static void CycleCustomBotSpeed()
    {
        int value = CustomBotSpeed + 5;
        if (value > 120) value = 80;
        SetCustomInt(SupGameMode.Race, "BotSpeed", value);
    }

    private static int GetCustomInt(SupGameMode mode, string name, int fallback, int min, int max)
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(CustomSettingKey(mode, name), fallback), min, max);
    }

    private static void SetCustomInt(SupGameMode mode, string name, int value)
    {
        PlayerPrefs.SetInt(CustomSettingKey(mode, name), value);
        PlayerPrefs.Save();
    }

    private static string CustomSettingKey(SupGameMode mode, string name)
    {
        return CustomPrefix + "Setting." + mode + "." + name;
    }

    private static string CustomSignature(SupGameMode mode)
    {
        string signature = GetCustomInt(mode, "Obstacles", 1, 0, 2) + "." +
            GetCustomInt(mode, "Traffic", 1, 0, 2) + "." +
            GetCustomInt(mode, "TrafficSpeed", 1, 0, 2);
        if (mode == SupGameMode.Race)
            signature += "." + CustomBotCount + "." + CustomBotSpeed;
        return signature;
    }

    public static float RouteProgress(float positionZ, float startZ, float finishZ)
    {
        float distance = finishZ - startZ;
        if (Mathf.Abs(distance) < 0.001f) return 0f;
        return Mathf.Clamp01((positionZ - startZ) / distance);
    }

    public static string ModeName(SupGameMode mode)
    {
        return mode == SupGameMode.Race ? "Гонка" : "На время";
    }

    public static string DifficultyName(SupDifficulty difficulty)
    {
        return difficulty == SupDifficulty.Easy ? "Лёгкая" :
            (difficulty == SupDifficulty.Normal ? "Обычная" : "Сложная");
    }

    public static string DensityName(int level)
    {
        return level <= 0 ? "МАЛО • 50%" : (level == 1 ? "ОБЫЧНО • 100%" : "МНОГО • 150%");
    }

    public static string TrafficSpeedName(int level)
    {
        return level <= 0 ? "МЕДЛЕННАЯ • 80%" : (level == 1 ? "ОБЫЧНАЯ • 100%" : "БЫСТРАЯ • 115%");
    }
}
