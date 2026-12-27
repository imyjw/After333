using Project333.PvpServer.Auth;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.PvpServer.Shop;

// AG-20261213-01 (docs/economy_design.md §14): per-card drop probability inside a pack kind,
// computed directly from RewardCardEligibility for future odds disclosure.
public sealed record CardPackCardProbability(
    string CardId,
    CardRarity Rarity,
    double Probability);

// AG-20261213-02: unopened card-pack count held in user_pack_inventory.
public sealed record PackInventoryItemDto(
    string PackId,
    int Quantity);

public sealed record PackInventoryResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    IReadOnlyList<PackInventoryItemDto> Packs,
    int TotalPackCount);

// ExpectedUnitGoldCost: the price the app showed (required since CC-20261213-02; old apps send none).
public sealed record PurchaseCardPackRequest(string? RequestId, long? ExpectedUnitGoldCost = null, int PackCount = 1);

// AG-20261213-02: new shop purchases credit user_pack_inventory (PackId="general_5", PackCount=1..100, CardIds=[]).
// Earlier receipts (CardPack5/CardPack10) keep their stored CardIds/SurplusGold/SurplusConversions and replay cleanly.
public sealed record PurchaseCardPackResponse(
    string RequestId,
    bool Replayed,
    long ResourceGoldCost,
    AuthAccountDto Account,
    WalletDto Wallet,
    IReadOnlyList<string> CardIds,
    long SurplusGold = 0,
    IReadOnlyList<Project333.PvpServer.Economy.CardCopyConversionDto>? SurplusConversions = null,
    string? PackId = null,
    int PackCount = 0,
    IReadOnlyList<PackInventoryItemDto>? PackInventory = null);

// AG-20261213-02: open one or more unopened packs of the same PackId from user_pack_inventory.
public sealed record OpenCardPackRequest(
    string? PackId,
    int Count = 1,
    string? RequestId = null);

public sealed record OpenedCardResultDto(
    string CardId,
    bool IsNew,
    int CopyCountBefore,
    int UpgradeLevelBefore,
    bool ConvertedToGold,
    long ConversionGold);

public sealed record OpenedPackBatchEntryDto(
    string PackId,
    IReadOnlyList<OpenedCardResultDto> Cards);

public sealed record OpenCardPackResponse(
    string RequestId,
    bool Replayed,
    string PackId,
    int OpenedCount,
    AuthAccountDto Account,
    WalletDto Wallet,
    IReadOnlyList<OpenedPackBatchEntryDto> Packs,
    IReadOnlyList<string> CardIds,
    long SurplusGold,
    IReadOnlyList<Project333.PvpServer.Economy.CardCopyConversionDto> SurplusConversions,
    int RemainingPackCount,
    IReadOnlyList<PackInventoryItemDto> PackInventory);

public sealed class CardPackServiceException(string code, string message, int statusCode = 409) : Exception(message)
{
    public string Code { get; } = code;
    public int StatusCode { get; } = statusCode;
}
