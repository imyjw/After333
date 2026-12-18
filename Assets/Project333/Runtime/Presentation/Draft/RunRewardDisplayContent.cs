using System;
using System.Collections.Generic;
using System.Globalization;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation.Draft
{
    // Text is literal: consumers must disable rich text when displaying server/catalog names.
    public sealed class RunRewardDisplayContent
    {
        public const string GeneralPackKind = "general_5";
        public const string CommonPackKind = "rarity_common_5";
        public const string UncommonPackKind = "rarity_uncommon_5";
        public const string RarePackKind = "rarity_rare_5";
        public const string UniquePackKind = "rarity_unique_5";
        public const string LegendaryPackKind = "rarity_legendary_5";

        public string Title { get; private set; }
        public string RecordText { get; private set; }
        public long GoldAmount { get; private set; }
        public int TicketAmount { get; private set; }
        // 2026-12-12 (CC-20261212-07): one Stardust per three run wins.
        public long StardustAmount { get; private set; }
        public string StardustText { get; private set; }
        // CC-20261213-03: card copies that became gold because the card already had every copy for Lv.3.
        public long SurplusGold { get; private set; }
        public int SurplusCopies { get; private set; }
        public string SurplusRowLabel { get; private set; }
        public string SurplusRowValue { get; private set; }
        public long CurrentGold { get; private set; }
        public string GoldText { get; private set; }
        public string TicketText { get; private set; }
        public string CurrentGoldText { get; private set; }
        public long CardTotalCount { get; private set; }
        public string CardSummaryText { get; private set; }
        public IReadOnlyList<RunRewardDisplayRow> Rows { get; private set; }
        // AG-20261213-01: opened packs grouped in server draw order; empty on legacy pre-0036 receipts.
        public IReadOnlyList<RunRewardPackGroup> PackGroups { get; private set; }
        public IReadOnlyList<RunRewardDisplayRow> ExtraRows { get; private set; }
        public int TotalPackCount => PackGroups?.Count ?? 0;
        public int GeneralPackCount { get; private set; }
        public int RarityPackCount { get; private set; }
        // AG-20261213-02: unopened packs credited directly to user_pack_inventory (opened in CardPackOpening_VSlice).
        public long UnopenedPackTotalCount { get; private set; }
        public long UnopenedGeneralPackCount { get; private set; }
        public long UnopenedRarityPackCount { get; private set; }
        public bool HasUnopenedPackRewards => UnopenedPackTotalCount > 0 && (PackGroups == null || PackGroups.Count == 0);
        public string EmptyMessage { get; private set; }

        private Func<RunRewardDisplayContent> _rebuild;

        // The same receipt in the current language: card and pack names, counts and summary lines.
        public RunRewardDisplayContent Relocalized() => _rebuild?.Invoke() ?? this;

        public static RunRewardDisplayContent Build(
            RewardGrantDto reward,
            int wins,
            int losses,
            long currentGold,
            Func<string, string> resolveName = null)
        {
            var cardRows = CollectRows(reward?.ResolvedCardRewardItems, true, resolveName);
            var packRows = CollectRows(reward?.ResolvedPackRewardItems, false, resolveName);
            long flatCardCount = 0;
            foreach (var row in cardRows)
            {
                flatCardCount += row.Count;
            }

            var rows = new List<RunRewardDisplayRow>(cardRows.Count + packRows.Count);
            rows.AddRange(cardRows);
            rows.AddRange(packRows);

            var packGroups = CollectPackGroups(reward?.ResolvedOpenedPacks, resolveName,
                out var packCardCount, out var generalPackCount, out var rarityPackCount);
            var hasOpenedPacks = packGroups.Count > 0;
            var displayedCardCount = hasOpenedPacks ? packCardCount : flatCardCount;

            long unopenedPackTotal = 0, unopenedGeneralCount = 0, unopenedRarityCount = 0;
            if (!hasOpenedPacks)
            {
                foreach (var packRow in packRows)
                {
                    unopenedPackTotal += packRow.Count;
                    if (IsRarityMilestonePack(packRow.CardId)) unopenedRarityCount += packRow.Count;
                    else unopenedGeneralCount += packRow.Count;
                }
            }

            var gold = Math.Max(0L, reward?.ResolvedResourceGoldDelta ?? 0L);
            var tickets = Math.Max(0, reward?.ResolvedTicketDelta ?? 0);
            var stardust = Math.Max(0L, reward?.ResolvedStardustDelta ?? 0L);
            var surplusGold = Math.Max(0L, reward?.ResolvedSurplusGoldDelta ?? 0L);
            var surplusCopies = CardCopyConversionDto.TotalCopies(reward?.ResolvedSurplusConversions);

            string cardSummaryText;
            if (hasOpenedPacks)
            {
                cardSummaryText = BuildPackSummaryText(packGroups.Count, generalPackCount, rarityPackCount, displayedCardCount);
            }
            else if (unopenedPackTotal > 0)
            {
                cardSummaryText = BuildUnopenedPackSummaryText(unopenedPackTotal, unopenedGeneralCount, unopenedRarityCount);
            }
            else
            {
                cardSummaryText = flatCardCount > 0
                    ? After333Localization.Tf("reward.cards_kinds", FormatNumber(flatCardCount), cardRows.Count)
                    : After333Localization.T("reward.no_cards");
            }

            return new RunRewardDisplayContent
            {
                _rebuild = () => Build(reward, wins, losses, currentGold, resolveName),
                Title = After333Localization.T("reward.title"),
                RecordText = After333Localization.Tf("reward.record", Math.Max(0, wins), Math.Max(0, losses)),
                GoldAmount = gold,
                TicketAmount = tickets,
                CurrentGold = currentGold,
                GoldText = "+" + FormatNumber(gold),
                TicketText = tickets > 0 ? "+" + FormatNumber(tickets) : string.Empty,
                StardustAmount = stardust,
                StardustText = stardust > 0 ? "+" + FormatNumber(stardust) : string.Empty,
                SurplusGold = surplusGold,
                SurplusCopies = surplusCopies,
                SurplusRowLabel = surplusGold > 0
                    ? After333Localization.Tf("reward.surplus_row", FormatNumber(surplusCopies))
                    : string.Empty,
                SurplusRowValue = surplusGold > 0 ? "+" + FormatNumber(surplusGold) : string.Empty,
                CurrentGoldText = After333Localization.Tf("reward.current_gold", FormatNumber(currentGold)),
                CardTotalCount = displayedCardCount,
                CardSummaryText = cardSummaryText,
                Rows = rows.AsReadOnly(),
                PackGroups = packGroups.AsReadOnly(),
                ExtraRows = packRows.AsReadOnly(),
                GeneralPackCount = generalPackCount,
                RarityPackCount = rarityPackCount,
                UnopenedPackTotalCount = unopenedPackTotal,
                UnopenedGeneralPackCount = unopenedGeneralCount,
                UnopenedRarityPackCount = unopenedRarityCount,
                EmptyMessage = gold == 0 && tickets == 0 && stardust == 0 && surplusGold == 0 && rows.Count == 0 && !hasOpenedPacks
                    ? After333Localization.T("reward.none")
                    : string.Empty,
            };
        }

        public static string FormatPackKindLabel(string packKind)
        {
            if (string.IsNullOrWhiteSpace(packKind)) return After333Localization.T("gift.pack_generic");
            switch (packKind.Trim().ToLowerInvariant())
            {
                case GeneralPackKind: return After333Localization.T("gift.pack_general");
                // docs/economy_design.md §8: keep Common and Uncommon milestone packs understated.
                case CommonPackKind: return After333Localization.T("pack.spec_common_sub");
                case UncommonPackKind: return After333Localization.T("pack.spec_uncommon_sub");
                case RarePackKind: return After333Localization.T("reward.pack_rare");
                case UniquePackKind: return After333Localization.T("reward.pack_unique");
                case LegendaryPackKind: return After333Localization.T("reward.pack_legendary");
                default: return packKind.Trim();
            }
        }

        public static bool IsRarityMilestonePack(string packKind)
        {
            if (string.IsNullOrWhiteSpace(packKind)) return false;
            var normalized = packKind.Trim().ToLowerInvariant();
            return normalized == CommonPackKind ||
                   normalized == UncommonPackKind ||
                   normalized == RarePackKind ||
                   normalized == UniquePackKind ||
                   normalized == LegendaryPackKind;
        }

        private static string BuildPackSummaryText(int totalPacks, int generalPacks, int rarityPacks, long cardCount)
        {
            if (generalPacks > 0 && rarityPacks > 0)
            {
                return After333Localization.Tf("reward.packs_mixed",
                    FormatNumber(totalPacks), FormatNumber(generalPacks), FormatNumber(rarityPacks), FormatNumber(cardCount));
            }

            if (rarityPacks > 0)
            {
                return After333Localization.Tf("reward.packs_rarity", FormatNumber(totalPacks), FormatNumber(cardCount));
            }

            return After333Localization.Tf("reward.packs_general", FormatNumber(totalPacks), FormatNumber(cardCount));
        }

        private static string BuildUnopenedPackSummaryText(long totalPacks, long generalPacks, long rarityPacks)
        {
            if (generalPacks > 0 && rarityPacks > 0)
                return After333Localization.Tf("reward.unopened_mixed",
                    FormatNumber(totalPacks), FormatNumber(generalPacks), FormatNumber(rarityPacks));
            if (rarityPacks > 0)
                return After333Localization.Tf("reward.unopened_rarity", FormatNumber(totalPacks));
            return After333Localization.Tf("reward.unopened_general", FormatNumber(totalPacks));
        }

        private static int CanonicalPackSortOrder(string packKind)
        {
            if (string.IsNullOrWhiteSpace(packKind)) return int.MaxValue;
            switch (packKind.Trim().ToLowerInvariant())
            {
                case GeneralPackKind: return 0;
                case CommonPackKind: return 1;
                case UncommonPackKind: return 2;
                case RarePackKind: return 3;
                case UniquePackKind: return 4;
                case LegendaryPackKind: return 5;
                default: return 100;
            }
        }

        private static List<RunRewardPackGroup> CollectPackGroups(
            OpenedCardPackDto[] openedPacks,
            Func<string, string> resolveName,
            out long totalCards,
            out int generalCount,
            out int rarityCount)
        {
            totalCards = 0;
            generalCount = 0;
            rarityCount = 0;
            var groups = new List<RunRewardPackGroup>();
            if (openedPacks == null || openedPacks.Length == 0)
            {
                return groups;
            }

            // Count occurrences per pack kind first so repeated kinds (e.g. general 1/17, legendary 1/5) get numbered.
            var totalsByKind = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var validPacks = new List<(string PackKind, List<string> CardIds)>(openedPacks.Length);
            foreach (var pack in openedPacks)
            {
                var kind = pack?.ResolvedPackKind?.Trim();
                var rawCards = pack?.ResolvedCardIds;
                if (string.IsNullOrWhiteSpace(kind) || rawCards == null || rawCards.Length == 0)
                {
                    continue;
                }

                var cards = new List<string>(rawCards.Length);
                foreach (var rawId in rawCards)
                {
                    var id = rawId?.Trim();
                    if (!string.IsNullOrWhiteSpace(id)) cards.Add(id);
                }

                if (cards.Count == 0) continue;
                validPacks.Add((kind, cards));
                totalsByKind.TryGetValue(kind, out var existing);
                totalsByKind[kind] = existing + 1;
            }

            var seenByKind = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var (kind, cardIds) in validPacks)
            {
                seenByKind.TryGetValue(kind, out var index);
                index++;
                seenByKind[kind] = index;

                var isRarity = IsRarityMilestonePack(kind);
                if (isRarity) rarityCount++;
                else generalCount++;

                var baseLabel = FormatPackKindLabel(kind);
                var kindTotal = totalsByKind[kind];
                var title = kindTotal > 1 ? $"{baseLabel} ({index}/{kindTotal})" : baseLabel;

                var drawnNames = new List<string>(cardIds.Count);
                var mergedOrder = new List<string>();
                var mergedCounts = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                var canonicalIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var cardId in cardIds)
                {
                    drawnNames.Add(ResolveLabel(cardId, resolveName));
                    if (!mergedCounts.TryGetValue(cardId, out var count))
                    {
                        mergedOrder.Add(cardId);
                        canonicalIds[cardId] = cardId;
                    }
                    mergedCounts[cardId] = count + 1;
                }

                var cardRows = new List<RunRewardDisplayRow>(mergedOrder.Count);
                foreach (var id in mergedOrder)
                {
                    var canonicalId = canonicalIds[id];
                    cardRows.Add(new RunRewardDisplayRow(canonicalId, ResolveLabel(canonicalId, resolveName), mergedCounts[id], true));
                }

                totalCards += cardIds.Count;
                groups.Add(new RunRewardPackGroup(
                    kind,
                    title,
                    cardIds.Count,
                    isRarity,
                    cardRows.AsReadOnly(),
                    drawnNames.AsReadOnly()));
            }

            return groups;
        }

        private static string ResolveLabel(string id, Func<string, string> resolveName)
        {
            var label = resolveName?.Invoke(id);
            return string.IsNullOrWhiteSpace(label) ? id : label;
        }

        private static List<RunRewardDisplayRow> CollectRows(
            RewardItemDto[] items,
            bool isCard,
            Func<string, string> resolveName)
        {
            var counts = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            if (items != null)
            {
                foreach (var item in items)
                {
                    var id = item?.ResolvedId?.Trim();
                    var count = item?.ResolvedCount ?? 0;
                    if (string.IsNullOrWhiteSpace(id) || count <= 0)
                    {
                        continue;
                    }

                    counts.TryGetValue(id, out var previous);
                    counts[id] = previous + count;
                }
            }

            var rows = new List<RunRewardDisplayRow>(counts.Count);
            foreach (var pair in counts)
            {
                var label = !isCard && CanonicalPackSortOrder(pair.Key) < 100
                    ? FormatPackKindLabel(pair.Key)
                    : ResolveLabel(pair.Key, resolveName);
                rows.Add(new RunRewardDisplayRow(pair.Key, label, pair.Value, isCard));
            }

            rows.Sort((left, right) =>
            {
                if (!isCard)
                {
                    var packOrder = CanonicalPackSortOrder(left.CardId).CompareTo(CanonicalPackSortOrder(right.CardId));
                    if (packOrder != 0) return packOrder;
                }
                var labelOrder = string.Compare(left.Label, right.Label, StringComparison.Ordinal);
                return labelOrder != 0
                    ? labelOrder
                    : string.Compare(left.CardId, right.CardId, StringComparison.OrdinalIgnoreCase);
            });
            return rows;
        }

        private static string FormatNumber(long value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }
    }

    public sealed class RunRewardPackGroup
    {
        public string PackKind { get; }
        public string Title { get; }
        public int TotalCardCount { get; }
        public bool IsRarityMilestone { get; }
        public IReadOnlyList<RunRewardDisplayRow> Cards { get; }
        public IReadOnlyList<string> DrawnCardNames { get; }

        internal RunRewardPackGroup(
            string packKind,
            string title,
            int totalCardCount,
            bool isRarityMilestone,
            IReadOnlyList<RunRewardDisplayRow> cards,
            IReadOnlyList<string> drawnCardNames)
        {
            PackKind = packKind;
            Title = title;
            TotalCardCount = totalCardCount;
            IsRarityMilestone = isRarityMilestone;
            Cards = cards;
            DrawnCardNames = drawnCardNames;
        }
    }

    public sealed class RunRewardDisplayRow
    {
        public string CardId { get; }
        public string Label { get; }
        public long Count { get; }
        public bool IsCard { get; }

        internal RunRewardDisplayRow(string cardId, string label, long count, bool isCard)
        {
            CardId = cardId;
            Label = label;
            Count = count;
            IsCard = isCard;
        }
    }
}
