namespace Project333.PvpServer.DailyDungeon;

/// <summary>
/// Daily Dungeon (요일 던전) weekday schedule and per-win rewards, user-confirmed 2026-12-12 (CC-20261212-08):
/// Mon/Thu gold 33, Tue/Fri one card pack, Wed/Sat Stardust 1, Sun tickets.
/// CC-20261213-02 (docs/economy_design.md §7-3): the pack has 5 cards (was 10) and Sunday pays 1 ticket per win (was 3).
/// The day is the Korean calendar day (UTC+9, no daylight saving) taken from the database clock.
/// </summary>
public static class DailyDungeonSchedule
{
    public const string Gold = "gold";
    public const string CardPack = "card_pack";
    public const string Stardust = "stardust";
    public const string Tickets = "tickets";

    public const int DailyAttemptLimit = 3;
    public const int DraftRerollLimit = 3;
    public const long GoldReward = 33;
    public const int CardPackCards = Economy.EconomyRules.CardPackCardCount;
    public const long StardustReward = 1;
    public const int TicketReward = 1;
    public static readonly TimeSpan KoreaOffset = TimeSpan.FromHours(9);

    public static DateOnly KoreanDay(DateTimeOffset now) => DateOnly.FromDateTime(now.ToOffset(KoreaOffset).DateTime);

    public static DateTimeOffset NextResetUtc(DateOnly koreanDay) =>
        new DateTimeOffset(koreanDay.AddDays(1).ToDateTime(TimeOnly.MinValue), KoreaOffset).ToUniversalTime();

    public static string RewardKind(DateOnly koreanDay) => koreanDay.DayOfWeek switch
    {
        DayOfWeek.Monday or DayOfWeek.Thursday => Gold,
        DayOfWeek.Tuesday or DayOfWeek.Friday => CardPack,
        DayOfWeek.Wednesday or DayOfWeek.Saturday => Stardust,
        _ => Tickets,
    };

    public static int RewardAmount(string rewardKind) => rewardKind switch
    {
        Gold => (int)GoldReward,
        CardPack => 1,
        Stardust => (int)StardustReward,
        Tickets => TicketReward,
        _ => throw new ArgumentOutOfRangeException(nameof(rewardKind)),
    };
}
