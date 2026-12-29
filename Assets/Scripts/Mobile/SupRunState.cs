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
    private const string BoardOwnershipKey = "SUP.BoardShop.OwnedMask.v1";
    private const string BoardSelectionMigrationKey = "SUP.BoardShop.SelectionMigration.v1";
    private const string MoneyKey = "SUP.Wallet.Money.v1";

    public const int BoardCount = 24;
    public const int DefaultBoardIndex = 0;
    public const int BoardPurchasePrice = 500;

    private static readonly string[] BoardNames =
    {
        "СЕРЫЙ", "СИНИЙ", "ЧЁРНЫЙ", "ЗЕЛЁНЫЙ", "ЖЁЛТЫЙ", "ЛИЛОВЫЙ",
        "ОРАНЖЕВЫЙ", "БИРЮЗОВЫЙ", "РОЗОВЫЙ", "БЕЛЫЙ", "КРАСНЫЙ", "БОРДОВЫЙ",
        "ТЁМНО-СИНИЙ", "ГОЛУБОЙ", "САЛАТОВЫЙ", "ИЗУМРУДНЫЙ", "ФИОЛЕТОВЫЙ", "ПУРПУРНЫЙ",
        "КОРАЛЛОВЫЙ", "ЗОЛОТОЙ", "БЕЖЕВЫЙ", "ШОКОЛАДНЫЙ", "МЯТНЫЙ", "ЛАВАНДОВЫЙ"
    };

    private static readonly Color[] BoardPalette =
    {
        new Color(0.52f, 0.56f, 0.6f, 1f),
        new Color(0f, 0.7905237f, 0.990566f, 1f),
        new Color(0.3490566f, 0.3490566f, 0.3490566f, 1f),
        new Color(0.12f, 0.78f, 0.36f, 1f),
        new Color(1f, 0.72f, 0.08f, 1f),
        new Color(0.68f, 0.32f, 0.9f, 1f),
        new Color(1f, 0.36f, 0.05f, 1f),
        new Color(0f, 0.72f, 0.68f, 1f),
        new Color(1f, 0.28f, 0.55f, 1f),
        new Color(0.92f, 0.95f, 0.97f, 1f),
        new Color(0.9339623f, 0.14538093f, 0.14538093f, 1f),
        new Color(0.55f, 0.04f, 0.12f, 1f),
        new Color(0.03f, 0.16f, 0.48f, 1f),
        new Color(0.35f, 0.78f, 1f, 1f),
        new Color(0.55f, 0.95f, 0.12f, 1f),
        new Color(0f, 0.45f, 0.28f, 1f),
        new Color(0.38f, 0.08f, 0.65f, 1f),
        new Color(0.78f, 0.05f, 0.48f, 1f),
        new Color(1f, 0.38f, 0.28f, 1f),
        new Color(0.83f, 0.58f, 0.08f, 1f),
        new Color(0.78f, 0.66f, 0.48f, 1f),
        new Color(0.32f, 0.15f, 0.07f, 1f),
        new Color(0.45f, 0.9f, 0.72f, 1f),
        new Color(0.72f, 0.62f, 0.95f, 1f)
    };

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

    public static int Money
    {
        get { return System.Math.Max(0, PlayerPrefs.GetInt(MoneyKey, 0)); }
    }

    public static void EarnMoney(int amount)
    {
        if (amount <= 0) return;
        long total = (long)Money + amount;
        int balance = total > int.MaxValue ? int.MaxValue : (int)total;
        PlayerPrefs.SetInt(MoneyKey, balance);
        PlayerPrefs.Save();
    }

    public static bool IsBoardOwned(int index)
    {
        int boardIndex = Mathf.Clamp(index, 0, BoardCount - 1);
        if (boardIndex == DefaultBoardIndex) return true;
        int defaultMask = 1 << DefaultBoardIndex;
        int ownedMask = PlayerPrefs.GetInt(BoardOwnershipKey, defaultMask);
        return (ownedMask & (1 << boardIndex)) != 0;
    }

    public static int BoardPrice(int index)
    {
        return IsBoardOwned(index) ? 0 : BoardPurchasePrice;
    }

    public static bool TryPurchaseBoard(int index)
    {
        int boardIndex = Mathf.Clamp(index, 0, BoardCount - 1);
        if (IsBoardOwned(boardIndex)) return true;

        int balance = Money;
        if (balance < BoardPurchasePrice) return false;

        int defaultMask = 1 << DefaultBoardIndex;
        int ownedMask = PlayerPrefs.GetInt(BoardOwnershipKey, defaultMask);
        PlayerPrefs.SetInt(MoneyKey, balance - BoardPurchasePrice);
        PlayerPrefs.SetInt(BoardOwnershipKey, ownedMask | (1 << boardIndex));
        PlayerPrefs.Save();
        return true;
    }

    public static int SelectedBoard
    {
        get
        {
            EnsureBoardSelectionMigration();
            int index = Mathf.Clamp(PlayerPrefs.GetInt(BoardKey, DefaultBoardIndex), 0, BoardCount - 1);
            return IsBoardOwned(index) ? index : DefaultBoardIndex;
        }
        set
        {
            EnsureBoardSelectionMigration();
            int index = Mathf.Clamp(value, 0, BoardCount - 1);
            if (!IsBoardOwned(index)) return;
            PlayerPrefs.SetInt(BoardKey, index);
            PlayerPrefs.Save();
        }
    }

    private static void EnsureBoardSelectionMigration()
    {
        if (PlayerPrefs.GetInt(BoardSelectionMigrationKey, 0) == 1) return;

        if (!PlayerPrefs.HasKey(BoardKey))
        {
            PlayerPrefs.SetInt(BoardKey, DefaultBoardIndex);
        }
        else
        {
            // Grey and red exchanged positions when grey became the free starter board.
            int oldIndex = Mathf.Clamp(PlayerPrefs.GetInt(BoardKey, 0), 0, BoardCount - 1);
            if (oldIndex == 0) oldIndex = 10;
            else if (oldIndex == 10) oldIndex = 0;
            PlayerPrefs.SetInt(BoardKey, oldIndex);
        }

        PlayerPrefs.SetInt(BoardSelectionMigrationKey, 1);
        PlayerPrefs.Save();
    }

    public static string BoardName(int index)
    {
        return BoardNames[Mathf.Clamp(index, 0, BoardCount - 1)];
    }

    public static Color BoardColor(int index)
    {
        return BoardPalette[Mathf.Clamp(index, 0, BoardCount - 1)];
    }

    public static void RecolorBoard(GameObject board, int index)
    {
        if (board == null) return;
        Color selectedColor = BoardColor(index);
        Renderer[] renderers = board.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null || !IsBoardBodyMaterial(material.name)) continue;
                if (material.HasProperty("_Color")) material.color = selectedColor;
            }
            renderer.materials = materials;
        }
    }

    private static bool IsBoardBodyMaterial(string materialName)
    {
        return materialName.IndexOf("plastic", System.StringComparison.OrdinalIgnoreCase) >= 0
            || materialName.IndexOf("textile", System.StringComparison.OrdinalIgnoreCase) >= 0
            || materialName.IndexOf("rubber", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static bool ReverseUnlocked
    {
        get { return PlayerPrefs.GetInt(ReverseUnlockedKey, 0) == 1; }
    }

    public static void UnlockReverse()
    {
        PlayerPrefs.SetInt(ReverseUnlockedKey, 1);
        PlayerPrefs.Save();
    }

    public static bool SelectDirection(SupRouteDirection direction)
    {
        if (!SupRaceState.IsCampaignComplete && direction != SupRaceState.CurrentDirection)
            return false;

        // The legacy flag remains readable for old saves, but campaign order owns access.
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
