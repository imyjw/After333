using System;
using System.Collections.Generic;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Application.Accounts
{
    /// <summary>
    /// Economy numbers the app shows (CC-20261213-02, docs/economy_design.md §12-10).
    /// The server sends them with /me; the constants here are only the fallback before the first
    /// response. The tutorial keeps its own fixed practice values.
    /// </summary>
    public static class EconomyConfigState
    {
        public const long DefaultCardPackGoldCost = 33;
        public const int DefaultCardPackCardCount = 5;
        public const long DefaultStardustGoldCost = 50;
        public const long DefaultTicketGoldCost = 3;
        public const long DefaultDailyDungeonGold = 33;
        public const int DefaultDailyDungeonPackCards = 5;
        public const long DefaultDailyDungeonStardust = 1;
        public const int DefaultDailyDungeonTickets = 1;

        private static readonly Dictionary<int, CardUpgradeCost> ServerUpgradeCosts = new Dictionary<int, CardUpgradeCost>();
        // CC-20261213-03: direct copy purchase price and spare-copy gold by rarity (Common, Uncommon, Rare, Unique, Legendary).
        private static readonly long[] DefaultCopyGold = { 10, 20, 30, 50, 100 };
        private static readonly long[] DefaultSurplusCopyGold = { 1, 2, 3, 5, 10 };
        private static readonly long[] CopyGold = (long[])DefaultCopyGold.Clone();
        private static readonly long[] SurplusCopyGoldByRarity = (long[])DefaultSurplusCopyGold.Clone();

        public static bool HasServerConfig { get; private set; }
        public static long CardPackGoldCost { get; private set; } = DefaultCardPackGoldCost;
        public static int CardPackCardCount { get; private set; } = DefaultCardPackCardCount;
        public static long StardustGoldCost { get; private set; } = DefaultStardustGoldCost;
        public static long TicketGoldCost { get; private set; } = DefaultTicketGoldCost;
        public static long DailyDungeonGold { get; private set; } = DefaultDailyDungeonGold;
        public static int DailyDungeonPackCards { get; private set; } = DefaultDailyDungeonPackCards;
        public static long DailyDungeonStardust { get; private set; } = DefaultDailyDungeonStardust;
        public static int DailyDungeonTickets { get; private set; } = DefaultDailyDungeonTickets;

        public static event Action Changed;

        public static void Apply(EconomyConfigDto config)
        {
            // JsonUtility materializes an empty object for an absent field; version 0 means "not sent".
            if (config == null || config.ResolvedVersion <= 0) return;
            CardPackGoldCost = Positive(config.ResolvedCardPackGoldCost, DefaultCardPackGoldCost);
            CardPackCardCount = Positive(config.ResolvedCardPackCardCount, DefaultCardPackCardCount);
            StardustGoldCost = Positive(config.ResolvedStardustGoldCost, DefaultStardustGoldCost);
            TicketGoldCost = Positive(config.ResolvedTicketGoldCost, DefaultTicketGoldCost);
            var daily = config.ResolvedDailyDungeon;
            if (daily != null)
            {
                DailyDungeonGold = Positive(daily.ResolvedGoldReward, DefaultDailyDungeonGold);
                DailyDungeonPackCards = Positive(daily.ResolvedCardPackCards, DefaultDailyDungeonPackCards);
                DailyDungeonStardust = Positive(daily.ResolvedStardustReward, DefaultDailyDungeonStardust);
                DailyDungeonTickets = Positive(daily.ResolvedTicketReward, DefaultDailyDungeonTickets);
            }

            ApplyRarityGold(CopyGold, DefaultCopyGold, config.ResolvedCopyGold);
            ApplyRarityGold(SurplusCopyGoldByRarity, DefaultSurplusCopyGold, config.ResolvedSurplusCopyGold);

            ServerUpgradeCosts.Clear();
            foreach (var row in config.ResolvedUpgradeCosts)
            {
                if (row == null || row.ResolvedLevelTo != row.ResolvedLevelFrom + 1 || row.ResolvedLevelFrom < 0 ||
                    row.ResolvedCopies <= 0 || row.ResolvedGold < 0 || row.ResolvedStardust < 0) continue;
                ServerUpgradeCosts[row.ResolvedLevelFrom] = new CardUpgradeCost(row.ResolvedLevelFrom, row.ResolvedLevelTo,
                    row.ResolvedCopies, row.ResolvedGold, row.ResolvedStardust);
            }

            HasServerConfig = true;
            Changed?.Invoke();
        }

        // Same contract as CardUpgradeRules.TryGetNextUpgradeCost, with the server's charged costs when known.
        // The tutorial practice is a fixed local state, so it always shows the built-in costs.
        public static bool TryGetNextUpgradeCost(int currentLevel, out CardUpgradeCost cost)
        {
            if (!CardUpgradeRules.TryGetNextUpgradeCost(currentLevel, out cost)) return false;
            if (Project333.Runtime.Presentation.Tutorial.TutorialRuntimeIsolation.IsActive) return true;
            if (ServerUpgradeCosts.TryGetValue(cost.LevelFrom, out var serverCost)) cost = serverCost;
            return true;
        }

        // Logout or a server switch: show the built-in values until the next /me brings that server's numbers.
        public static void Reset()
        {
            HasServerConfig = false;
            CardPackGoldCost = DefaultCardPackGoldCost;
            CardPackCardCount = DefaultCardPackCardCount;
            StardustGoldCost = DefaultStardustGoldCost;
            TicketGoldCost = DefaultTicketGoldCost;
            DailyDungeonGold = DefaultDailyDungeonGold;
            DailyDungeonPackCards = DefaultDailyDungeonPackCards;
            DailyDungeonStardust = DefaultDailyDungeonStardust;
            DailyDungeonTickets = DefaultDailyDungeonTickets;
            ServerUpgradeCosts.Clear();
            DefaultCopyGold.CopyTo(CopyGold, 0);
            DefaultSurplusCopyGold.CopyTo(SurplusCopyGoldByRarity, 0);
        }

        public static long CopyGoldCost(CardRarity rarity) => RarityGold(CopyGold, rarity);

        public static long SurplusCopyGold(CardRarity rarity) => RarityGold(SurplusCopyGoldByRarity, rarity);

        // Copies a card still needs to reach the max level under the shown costs (never below zero). The server applies
        // the same rule to direct purchases and to spare-copy conversion.
        public static int RemainingCopiesToMax(int level, int copyCount)
        {
            var needed = 0;
            for (var from = level < 0 ? 0 : level; from < CardUpgradeRules.MaxLevel; from++)
                if (TryGetNextUpgradeCost(from, out var cost)) needed += cost.RequiredCopyCount;
            var remaining = needed - (copyCount < 0 ? 0 : copyCount);
            return remaining < 0 ? 0 : remaining;
        }

        public static void ResetForTests() => Reset();

        private static long RarityGold(long[] table, CardRarity rarity)
        {
            var index = (int)rarity;
            return index >= 0 && index < table.Length ? table[index] : 0;
        }

        private static void ApplyRarityGold(long[] target, long[] defaults, EconomyRarityGoldDto source)
        {
            var values = source == null ? null : new[] { source.ResolvedCommon, source.ResolvedUncommon, source.ResolvedRare, source.ResolvedUnique, source.ResolvedLegendary };
            for (var i = 0; i < target.Length; i++) target[i] = values != null && values[i] > 0 ? values[i] : defaults[i];
        }

        private static long Positive(long value, long fallback) => value > 0 ? value : fallback;
        private static int Positive(int value, int fallback) => value > 0 ? value : fallback;
    }

    [Serializable]
    public sealed class EconomyUpgradeCostDto
    {
        public int LevelFrom, levelFrom, LevelTo, levelTo, Copies, copies;
        public long Gold, gold, Stardust, stardust;
        public int ResolvedLevelFrom => LevelFrom != 0 ? LevelFrom : levelFrom;
        public int ResolvedLevelTo => LevelTo != 0 ? LevelTo : levelTo;
        public int ResolvedCopies => Copies != 0 ? Copies : copies;
        public long ResolvedGold => Gold != 0 ? Gold : gold;
        public long ResolvedStardust => Stardust != 0 ? Stardust : stardust;
    }

    [Serializable]
    public sealed class EconomyDailyDungeonDto
    {
        public long GoldReward, goldReward;
        public int CardPackCards, cardPackCards;
        public long StardustReward, stardustReward;
        public int TicketReward, ticketReward;
        public long ResolvedGoldReward => GoldReward != 0 ? GoldReward : goldReward;
        public int ResolvedCardPackCards => CardPackCards != 0 ? CardPackCards : cardPackCards;
        public long ResolvedStardustReward => StardustReward != 0 ? StardustReward : stardustReward;
        public int ResolvedTicketReward => TicketReward != 0 ? TicketReward : ticketReward;
    }

    // CC-20261213-03: copies of a card that already had every copy for Lv.3 became this much gold.
    [Serializable]
    public sealed class CardCopyConversionDto
    {
        public string CardId, cardId;
        public int Copies, copies;
        public long Gold, gold;
        public string ResolvedCardId => string.IsNullOrWhiteSpace(CardId) ? cardId : CardId;
        public int ResolvedCopies => Copies != 0 ? Copies : copies;
        public long ResolvedGold => Gold != 0 ? Gold : gold;

        // "완성 카드 2장 → 골드 +6", or empty when nothing became gold.
        public static string Describe(CardCopyConversionDto[] conversions, long gold) =>
            After333Localization.FormatSurplusConversionNote(TotalCopies(conversions), gold);

        public static int TotalCopies(CardCopyConversionDto[] conversions)
        {
            var total = 0;
            if (conversions != null) foreach (var conversion in conversions) total += conversion?.ResolvedCopies ?? 0;
            return total;
        }
    }

    [Serializable]
    public sealed class EconomyRarityGoldDto
    {
        public long Common, common, Uncommon, uncommon, Rare, rare, Unique, unique, Legendary, legendary;
        public long ResolvedCommon => Common != 0 ? Common : common;
        public long ResolvedUncommon => Uncommon != 0 ? Uncommon : uncommon;
        public long ResolvedRare => Rare != 0 ? Rare : rare;
        public long ResolvedUnique => Unique != 0 ? Unique : unique;
        public long ResolvedLegendary => Legendary != 0 ? Legendary : legendary;
    }

    [Serializable]
    public sealed class EconomyConfigDto
    {
        public int Version, version;
        public EconomyUpgradeCostDto[] UpgradeCosts, upgradeCosts;
        public long CardPackGoldCost, cardPackGoldCost;
        public int CardPackCardCount, cardPackCardCount;
        public long StardustGoldCost, stardustGoldCost;
        public long TicketGoldCost, ticketGoldCost;
        public long RunGoldPerWin, runGoldPerWin;
        public int RunStardustWinsPerReward, runStardustWinsPerReward;
        public EconomyDailyDungeonDto DailyDungeon, dailyDungeon;
        public int RewardedAdDailyLimit, rewardedAdDailyLimit;
        public int RewardedAdCooldownSeconds, rewardedAdCooldownSeconds;
        public EconomyRarityGoldDto CopyGold, copyGold;
        public EconomyRarityGoldDto SurplusCopyGold, surplusCopyGold;

        public int ResolvedVersion => Version != 0 ? Version : version;
        public IReadOnlyList<EconomyUpgradeCostDto> ResolvedUpgradeCosts =>
            UpgradeCosts != null && UpgradeCosts.Length > 0 ? UpgradeCosts : upgradeCosts ?? Array.Empty<EconomyUpgradeCostDto>();
        public long ResolvedCardPackGoldCost => CardPackGoldCost != 0 ? CardPackGoldCost : cardPackGoldCost;
        public int ResolvedCardPackCardCount => CardPackCardCount != 0 ? CardPackCardCount : cardPackCardCount;
        public long ResolvedStardustGoldCost => StardustGoldCost != 0 ? StardustGoldCost : stardustGoldCost;
        public long ResolvedTicketGoldCost => TicketGoldCost != 0 ? TicketGoldCost : ticketGoldCost;
        public EconomyRarityGoldDto ResolvedCopyGold => CopyGold != null && CopyGold.ResolvedCommon > 0 ? CopyGold : copyGold;
        public EconomyRarityGoldDto ResolvedSurplusCopyGold =>
            SurplusCopyGold != null && SurplusCopyGold.ResolvedCommon > 0 ? SurplusCopyGold : surplusCopyGold;
        public EconomyDailyDungeonDto ResolvedDailyDungeon =>
            DailyDungeon != null && DailyDungeon.ResolvedGoldReward > 0 ? DailyDungeon : dailyDungeon ?? DailyDungeon;
    }
}
