using Project333.Runtime.Infrastructure.Data;

namespace Project333.PvpServer.Economy;

/// <summary>
/// Economy phase 1 (CC-20261213-02, docs/economy_design.md §14): one place for the server's
/// shop prices and reward numbers so the server and the economy config sent to the app agree.
/// </summary>
public static class EconomyRules
{
    // Pre-launch test price kept at the user's request (2026-12-13). Official launch price is 333 (§4).
    public const string TicketPurchaseGoldCostKey = "PROJECT333_TICKET_PURCHASE_GOLD_COST";
    public const long DefaultTicketPurchaseGoldCost = 3;

    public const string RunRewardGoldPerWinKey = "PROJECT333_RUN_REWARD_RESOURCE_GOLD_PER_WIN";
    public const long DefaultRunRewardGoldPerWin = 10;

    // A 5-card pack at 1/3/5/7... run wins (wins / 2 rounded up), opened at run end.
    public const int CardPackCardCount = 5;
    public const long CardPackGoldCost = 33;
    public const long StardustPurchaseGoldCost = 50;

    // Phase 3 (AG-20261213-01, docs/economy_design.md §8): canonical card pack kind IDs shared across
    // draws, run receipts, ledger pack_open records, weekly reports and future odds disclosure.
    public const string GeneralCardPackKind = "general_5";
    public const string CommonCardPackKind = "rarity_common_5";
    public const string UncommonCardPackKind = "rarity_uncommon_5";
    public const string RareCardPackKind = "rarity_rare_5";
    public const string UniqueCardPackKind = "rarity_unique_5";
    public const string LegendaryCardPackKind = "rarity_legendary_5";

    public static readonly string[] AllCardPackKinds =
    {
        GeneralCardPackKind,
        CommonCardPackKind,
        UncommonCardPackKind,
        RareCardPackKind,
        UniqueCardPackKind,
        LegendaryCardPackKind,
    };

    public static bool TryResolveCardPackSpec(string? packKind, out CardRarity? fixedRarity, out int cardCount)
    {
        fixedRarity = null;
        cardCount = CardPackCardCount;
        if (string.IsNullOrWhiteSpace(packKind)) return false;

        switch (packKind.Trim().ToLowerInvariant())
        {
            case GeneralCardPackKind:
                fixedRarity = null;
                return true;
            case CommonCardPackKind:
                fixedRarity = CardRarity.Common;
                return true;
            case UncommonCardPackKind:
                fixedRarity = CardRarity.Uncommon;
                return true;
            case RareCardPackKind:
                fixedRarity = CardRarity.Rare;
                return true;
            case UniqueCardPackKind:
                fixedRarity = CardRarity.Unique;
                return true;
            case LegendaryCardPackKind:
                fixedRarity = CardRarity.Legendary;
                return true;
            default:
                cardCount = 0;
                return false;
        }
    }

    // Phase 2 (CC-20261213-03, docs/economy_design.md §5, §6): direct card copy purchase prices and the gold a
    // copy turns into when that card already has every copy it needs for Lv.3.
    public const int MaxCopyPurchaseQuantity = 100;

    public static long CopyGoldCost(CardRarity rarity) => rarity switch
    {
        CardRarity.Common => 10,
        CardRarity.Uncommon => 20,
        CardRarity.Rare => 30,
        CardRarity.Unique => 50,
        CardRarity.Legendary => 100,
        _ => 0,
    };

    public static long SurplusCopyGold(CardRarity rarity) => rarity switch
    {
        CardRarity.Common => 1,
        CardRarity.Uncommon => 2,
        CardRarity.Rare => 3,
        CardRarity.Unique => 5,
        CardRarity.Legendary => 10,
        _ => 0,
    };

    // Purchase requests must carry the unit price the app showed. Old apps send none.
    public const string ClientUpdateRequiredCode = "client_update_required";
    public const string PriceChangedCode = "price_changed";

    public static long TicketPurchaseGoldCost(IConfiguration? configuration)
    {
        return long.TryParse(configuration?[TicketPurchaseGoldCostKey], out var value) && value > 0
            ? value
            : DefaultTicketPurchaseGoldCost;
    }

    public static long RunRewardGoldPerWin(IConfiguration? configuration)
    {
        return long.TryParse(configuration?[RunRewardGoldPerWinKey], out var value)
            ? value
            : DefaultRunRewardGoldPerWin;
    }

    public static int RunCardPackCount(int wins) => wins <= 0 ? 0 : (wins + 1) / 2;

    // Phase 3 (AG-20261213-01, docs/economy_design.md §8): cumulative win-milestone rarity packs.
    // 3: Common, 5: Uncommon, 7: Rare, 10: Unique, 13: Legendary 1, 20: Legendary +1 (2),
    // 30: Legendary +1 (3), 33: Legendary +2 (5 total). Wins already include Bonus Dungeon wins.
    public static IReadOnlyList<string> RunRarityCardPackKinds(int wins)
    {
        if (wins < 3) return Array.Empty<string>();
        var packs = new List<string>(9);
        if (wins >= 3) packs.Add(CommonCardPackKind);
        if (wins >= 5) packs.Add(UncommonCardPackKind);
        if (wins >= 7) packs.Add(RareCardPackKind);
        if (wins >= 10) packs.Add(UniqueCardPackKind);
        if (wins >= 13) packs.Add(LegendaryCardPackKind);
        if (wins >= 20) packs.Add(LegendaryCardPackKind);
        if (wins >= 30) packs.Add(LegendaryCardPackKind);
        if (wins >= 33)
        {
            packs.Add(LegendaryCardPackKind);
            packs.Add(LegendaryCardPackKind);
        }

        return packs;
    }

    public static IReadOnlyList<string> RunOpenedCardPackKinds(int wins)
    {
        var generalCount = RunCardPackCount(wins);
        var rarityPacks = RunRarityCardPackKinds(wins);
        if (generalCount == 0 && rarityPacks.Count == 0) return Array.Empty<string>();

        var result = new List<string>(generalCount + rarityPacks.Count);
        for (var i = 0; i < generalCount; i++) result.Add(GeneralCardPackKind);
        result.AddRange(rarityPacks);
        return result;
    }

    /// <summary>Null when the request carries the current price; otherwise the rejection code.</summary>
    public static string? CheckExpectedUnitPrice(long? expectedUnitGoldCost, long currentUnitGoldCost)
    {
        if (!expectedUnitGoldCost.HasValue) return ClientUpdateRequiredCode;
        return expectedUnitGoldCost.Value == currentUnitGoldCost ? null : PriceChangedCode;
    }
}
