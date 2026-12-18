using Project333.PvpServer.Auth;

namespace Project333.PvpServer.Cards;

// Expected*: the cost the app showed for this level (required since CC-20261213-03; old apps send none).
public sealed record UpgradeCardRequest(
    string? CardId, string? RequestId = null, int? ExpectedUpgradeLevel = null,
    int? ExpectedCopyCount = null, long? ExpectedGoldCost = null, long? ExpectedStardustCost = null);

public sealed record UpgradeCardCostDto(
    int LevelFrom,
    int LevelTo,
    int RequiredCopyCount,
    long RequiredResourceGold,
    long RequiredStardust = 0);

public sealed record UpgradeCardResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    CollectionSummaryDto CollectionSummary,
    OwnedCardDto UpgradedCard,
    UpgradeCardCostDto UpgradeCost, string RequestId, bool Replayed = false);
