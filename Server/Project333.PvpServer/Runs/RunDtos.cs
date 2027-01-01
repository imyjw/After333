using Project333.PvpServer.Auth;
using Project333.PvpServer.Security;

namespace Project333.PvpServer.Runs;

public sealed record StartRunRequest(
    string? Mode,
    AppIntegrityAttestationDto? Integrity = null);

public sealed record CompleteDraftRequest(
    string? RunId,
    IReadOnlyList<string>? CardIds);

public sealed record SaveDraftPicksRequest(
    string? RunId,
    IReadOnlyList<string>? CardIds,
    IReadOnlyList<string>? CurrentOfferCardIds);

public sealed record DraftStateRequest(
    string? RunId);

public sealed record SelectDraftCardRequest(
    string? RunId,
    string? CardId,
    int PickIndex);

// Deck-building offer reroll (CC-20261212-01). PickIndex and RerollsUsed are the state the client
// shows; RequestId (UUID) lets a resent request return the committed result without rerolling again.
public sealed record RerollDraftOfferRequest(
    string? RunId,
    int PickIndex,
    int RerollsUsed,
    string? RequestId);

public sealed record ClaimRunRewardsRequest(
    string? RunId);

public sealed record AbandonRunRequest(
    string? RunId);

public sealed record AbandonRunResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    RunSummaryDto Run);

public sealed record RunSummaryDto(
    Guid Id,
    string Status,
    string Mode,
    int Wins,
    int Losses,
    int TicketCostPaid,
    DateTimeOffset StartedAt,
    DateTimeOffset? RewardClaimedAt,
    string? OutcomeHistory = null);

public sealed record DeckSummaryDto(
    Guid Id,
    string Name,
    string DeckType,
    Guid SourceRunId,
    int CardCount,
    string CardDefinitionVersion);

public sealed record ActiveRunStateDto(
    RunSummaryDto? ActiveRun,
    DeckSummaryDto? ActiveDeck,
    IReadOnlyList<string> ActiveDeckCardIds,
    IReadOnlyList<string> ActiveDraftPickCardIds,
    IReadOnlyList<string> ActiveDraftOfferCardIds,
    RunSummaryDto? LatestRun,
    DeckSummaryDto? LatestDeck,
    IReadOnlyList<string> LatestDeckCardIds,
    IReadOnlyList<string> LatestDraftPickCardIds,
    IReadOnlyList<string> LatestDraftOfferCardIds);

public sealed record StartRunResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    RunSummaryDto ActiveRun,
    IReadOnlyList<string> DraftPickCardIds,
    IReadOnlyList<string> CurrentOfferCardIds,
    int DraftRerollsUsed,
    int DraftRerollLimit);

public sealed record CompleteDraftResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    RunSummaryDto ActiveRun,
    DeckSummaryDto Deck);

public sealed record SaveDraftPicksResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    RunSummaryDto ActiveRun,
    IReadOnlyList<string> DraftPickCardIds,
    IReadOnlyList<string> CurrentOfferCardIds);

public sealed record DraftStateResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    RunSummaryDto ActiveRun,
    IReadOnlyList<string> DraftPickCardIds,
    IReadOnlyList<string> CurrentOfferCardIds,
    int DraftRerollsUsed,
    int DraftRerollLimit);

public sealed record SelectDraftCardResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    RunSummaryDto ActiveRun,
    bool IsComplete,
    IReadOnlyList<string> DraftPickCardIds,
    IReadOnlyList<string> CurrentOfferCardIds,
    DeckSummaryDto? Deck,
    int DraftRerollsUsed,
    int DraftRerollLimit);

public sealed record RerollDraftOfferResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    RunSummaryDto ActiveRun,
    IReadOnlyList<string> DraftPickCardIds,
    IReadOnlyList<string> CurrentOfferCardIds,
    int DraftRerollsUsed,
    int DraftRerollLimit,
    string RequestId,
    bool Replayed);

// AG-20261213-01 (docs/economy_design.md §8): one opened card pack in a run-end reward, keeping its
// kind (general_5, rarity_*_5) and exact draw order so receipt replays match the original reveal.
public sealed record OpenedCardPackDto(
    string PackKind,
    IReadOnlyList<string> CardIds);

public sealed record RewardGrantDto(
    Guid Id,
    string SourceType,
    Guid SourceId,
    long ResourceGoldDelta,
    int TicketDelta,
    IReadOnlyDictionary<string, int> CardRewards,
    IReadOnlyDictionary<string, int> PackRewards,
    IReadOnlyList<RewardItemDto> CardRewardItems,
    IReadOnlyList<RewardItemDto> PackRewardItems,
    DateTimeOffset CreatedAt,
    long StardustDelta = 0,
    // CC-20261213-03: copies that became gold (already had every copy for Lv.3), paid on top of ResourceGoldDelta.
    long SurplusGoldDelta = 0,
    IReadOnlyList<Project333.PvpServer.Economy.CardCopyConversionDto>? SurplusConversions = null,
    // AG-20261213-01: opened general + rarity milestone packs for pack-grouped reveal and replay.
    IReadOnlyList<OpenedCardPackDto>? OpenedPacks = null);

public sealed record RewardItemDto(
    string Id,
    int Count);

public sealed record ClaimRunRewardsResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    RunSummaryDto Run,
    RewardGrantDto Reward)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Replayed { get; init; }
}
