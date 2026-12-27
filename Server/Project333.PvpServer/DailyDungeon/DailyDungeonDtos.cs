namespace Project333.PvpServer.DailyDungeon;

public sealed record DailyDungeonDraftStartRequest(string? RequestId = null);

public sealed record DailyDungeonSelectRequest(string? DraftId, string? CardId, int PickIndex);

public sealed record DailyDungeonRerollRequest(string? DraftId, int PickIndex, int RerollsUsed, string? RequestId);

public sealed record DailyDungeonStartRequest(Guid RequestId, string? DraftId, string? DeckId);

public sealed record DailyDungeonDraftDto(
    Guid DraftId,
    string DungeonDay,
    string Status,
    IReadOnlyList<string> PickCardIds,
    IReadOnlyList<string> CurrentOfferCardIds,
    int RerollsUsed,
    int RerollLimit,
    Guid? DeckId);

public sealed record DailyDungeonStatusResponse(
    string DungeonDay,
    string DayOfWeek,
    string RewardKind,
    int RewardAmount,
    DateTimeOffset NextResetUtc,
    DateTimeOffset ServerNowUtc,
    int AttemptLimit,
    int RemainingAttempts,
    DailyDungeonDraftDto? Draft,
    Project333.PvpServer.Challenges.AiChallengeAttemptDto? PendingAttempt,
    IReadOnlyList<DailyOutcome> History,
    string[] Week);

public sealed record DailyOutcome(Guid AttemptId, string Outcome, string RewardKind, long Amount);

public sealed record DailyDungeonDraftResponse(
    DailyDungeonDraftDto Draft,
    bool Replayed);

public sealed record DailyDungeonStartResponse(
    Guid AttemptId,
    string MatchId,
    Guid DraftId,
    Guid DeckId,
    string Status,
    string RewardKind,
    int RemainingAttempts,
    bool Replayed);
