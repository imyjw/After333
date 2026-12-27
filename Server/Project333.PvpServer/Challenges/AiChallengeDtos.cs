namespace Project333.PvpServer.Challenges;

public sealed record AiChallengeStartRequest(Guid RequestId, string? RunId, string? DeckId);

public sealed record AiChallengeAttemptDto(
    Guid AttemptId, string MatchId, Guid RunId, Guid DeckId, string Status,
    int RewardGold = 0, Guid? ResultId = null, bool? Won = null, bool RunWinAwarded = false,
    string Kind = "bonus", string? DailyRewardKind = null, int RewardTickets = 0, long RewardStardust = 0,
    IReadOnlyList<string>? RewardCardIds = null,
    // CC-20261213-03: card-pack copies that became gold because the card already had every copy for Lv.3.
    long SurplusGold = 0, IReadOnlyList<Economy.CardCopyConversionDto>? SurplusConversions = null,
    // AG-20261213-02: unopened pack granted to user_pack_inventory on Daily Dungeon card-pack wins.
    string? RewardPackId = null, bool IsDraw = false, string? DungeonDay = null);

public sealed record AiChallengeStartResponse(
    Guid AttemptId, string MatchId, Guid RunId, Guid DeckId, string Status,
    int RemainingAttempts, bool Replayed);

public sealed record AiChallengeStatusResponse(
    int RunLimit, int RemainingAttempts, Guid? RunId,
    AiChallengeAttemptDto? PendingAttempt);
