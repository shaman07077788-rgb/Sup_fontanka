using UnityEngine;

public enum SupRouteDirection
{
    Forward = 0,
    Reverse = 1
}

public sealed class SupRunResult
{
    public bool HasPreviousBest { get; private set; }
    public float PreviousBest { get; private set; }
    public bool IsNewBest { get; private set; }
    public bool ReverseUnlockedNow { get; private set; }

    public SupRunResult(bool hasPreviousBest, float previousBest, bool isNewBest,
        bool reverseUnlockedNow)
    {
        HasPreviousBest = hasPreviousBest;
        PreviousBest = previousBest;
        IsNewBest = isNewBest;
        ReverseUnlockedNow = reverseUnlockedNow;
    }
}

public static class SupRunState
{
    private const string ForwardBestKey = "SUP.KG-01.BestTime.v1";
    private const string ReverseBestKey = "SUP.KG-02.BestTime.v1";
    private const string ReverseUnlockedKey = "SUP.KG-02.Unlocked.v1";
    private const string HeroKey = "SUP.Selection.Hero.v1";
    private const string BoardKey = "SUP.Selection.Board.v1";

    private static SupRouteDirection selectedDirection = SupRouteDirection.Forward;

    public static SupRouteDirection SelectedDirection
    {
        get { return selectedDirection; }
    }

    public static int SelectedHero
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(HeroKey, 0), 0, 2); }
        set
        {
            PlayerPrefs.SetInt(HeroKey, Mathf.Clamp(value, 0, 2));
            PlayerPrefs.Save();
        }
    }

    public static int SelectedBoard
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(BoardKey, 0), 0, 2); }
        set
        {
            PlayerPrefs.SetInt(BoardKey, Mathf.Clamp(value, 0, 2));
            PlayerPrefs.Save();
        }
    }

    public static bool ReverseUnlocked
    {
        get { return PlayerPrefs.GetInt(ReverseUnlockedKey, 0) == 1; }
    }

    public static bool SelectDirection(SupRouteDirection direction)
    {
        if (direction == SupRouteDirection.Reverse && !ReverseUnlocked)
            return false;

        selectedDirection = direction;
        return true;
    }

    public static int DirectionSign(SupRouteDirection direction)
    {
        return direction == SupRouteDirection.Forward ? -1 : 1;
    }

    public static string DirectionCode(SupRouteDirection direction)
    {
        return direction == SupRouteDirection.Forward ? "KG-01" : "KG-02";
    }

    public static string DirectionName(SupRouteDirection direction)
    {
        return direction == SupRouteDirection.Forward ? "Туда" : "Обратно";
    }

    public static bool TryGetBest(SupRouteDirection direction, out float bestTime)
    {
        string key = direction == SupRouteDirection.Forward ? ForwardBestKey : ReverseBestKey;
        if (!PlayerPrefs.HasKey(key))
        {
            bestTime = 0f;
            return false;
        }

        bestTime = PlayerPrefs.GetFloat(key, 0f);
        return bestTime > 0f;
    }

    public static SupRunResult RegisterSuccessfulFinish(SupRouteDirection direction, float time)
    {
        bool hasPrevious = TryGetBest(direction, out float previousBest);
        bool isNewBest = !hasPrevious || time < previousBest;
        bool reverseUnlockedNow = direction == SupRouteDirection.Forward && !ReverseUnlocked;

        if (isNewBest)
        {
            string key = direction == SupRouteDirection.Forward ? ForwardBestKey : ReverseBestKey;
            PlayerPrefs.SetFloat(key, time);
        }

        if (direction == SupRouteDirection.Forward)
            PlayerPrefs.SetInt(ReverseUnlockedKey, 1);

        PlayerPrefs.Save();
        return new SupRunResult(hasPrevious, previousBest, isNewBest, reverseUnlockedNow);
    }
}
