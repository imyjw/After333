using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Presentation.OwnedCards
{
    public enum OwnedCardOwnershipFilter
    {
        All,
        Owned,
        Unowned
    }

    /// <summary>One catalog card as the collection grid sees it (current battle data + the account's copy).</summary>
    public sealed class OwnedCardCollectionItem
    {
        public OwnedCardCollectionItem(string cardId, string displayName, CardAffiliation affiliation, CardRarity rarity,
            OwnedCardDetailKind kind, int mana, int qi, int power, int gold, IReadOnlyList<UnitRace> races,
            int copyCount, int upgradeLevel, bool isUpgradeable, bool isUpgradeReady,
            string effectText = null, string specialEffectText = null, bool includeInRewards = true)
        {
            CardId = cardId ?? string.Empty;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? CardId : displayName;
            Affiliation = affiliation;
            Rarity = rarity;
            Kind = kind;
            Mana = Math.Max(0, mana);
            Qi = Math.Max(0, qi);
            Power = Math.Max(0, power);
            Gold = Math.Max(0, gold);
            Races = races ?? Array.Empty<UnitRace>();
            CopyCount = Math.Max(0, copyCount);
            UpgradeLevel = Math.Max(0, upgradeLevel);
            IsUpgradeable = isUpgradeable;
            IsUpgradeReady = isUpgradeReady;
            IncludeInRewards = includeInRewards;
            EffectText = effectText ?? string.Empty;
            SpecialEffectText = specialEffectText ?? string.Empty;

            // Pre-compute compact searchable strings once on catalog rebuild (0-GC per search keystroke).
            SearchableCombined = string.IsNullOrEmpty(EffectText) && string.IsNullOrEmpty(SpecialEffectText)
                ? DisplayName
                : DisplayName + "\n" + EffectText + "\n" + SpecialEffectText;
            SearchableNoSpace = OwnedCardSearchMatcher.StripWhitespace(SearchableCombined);
        }

        public string CardId { get; }
        public string DisplayName { get; }
        public CardAffiliation Affiliation { get; }
        public CardRarity Rarity { get; }
        public OwnedCardDetailKind Kind { get; }
        public int Mana { get; }
        public int Qi { get; }
        public int Power { get; }
        public int Gold { get; }
        public int CostTotal => Mana + Qi + Power + Gold;
        public IReadOnlyList<UnitRace> Races { get; }
        public int CopyCount { get; }
        public int UpgradeLevel { get; }
        public bool IsOwned => CopyCount > 0 || UpgradeLevel > 0;
        public bool IsUpgradeable { get; }
        public bool IsUpgradeReady { get; }
        public bool IncludeInRewards { get; }
        public bool IsDraftOnlyNonUpgradeable => !IsUpgradeable && !IncludeInRewards;
        public string EffectText { get; }
        public string SpecialEffectText { get; }
        internal string SearchableCombined { get; }
        internal string SearchableNoSpace { get; }

        public bool UsesResource(OwnedCardCostResource resource)
        {
            switch (resource)
            {
                case OwnedCardCostResource.Mana: return Mana > 0;
                case OwnedCardCostResource.Qi: return Qi > 0;
                case OwnedCardCostResource.Power: return Power > 0;
                default: return Gold > 0;
            }
        }
    }

    /// <summary>
    /// Case-insensitive text + Korean Choseong (초성) search matcher (Stage 3).
    /// Supports full text, pure choseong ("ㄱㅂㄹ", "ㄹㄷ ㄷㄹㄱ", "ㅅㄱ"), and mixed syllable/choseong queries.
    /// </summary>
    public static class OwnedCardSearchMatcher
    {
        private static readonly char[] ChoseongTable =
        {
            'ㄱ', 'ㄲ', 'ㄴ', 'ㄷ', 'ㄸ', 'ㄹ', 'ㅁ', 'ㅂ', 'ㅃ',
            'ㅅ', 'ㅆ', 'ㅇ', 'ㅈ', 'ㅉ', 'ㅊ', 'ㅋ', 'ㅌ', 'ㅍ', 'ㅎ'
        };

        public static bool IsChoseongJamo(char ch)
        {
            for (var i = 0; i < ChoseongTable.Length; i++)
                if (ChoseongTable[i] == ch) return true;
            return false;
        }

        public static char ToChoseong(char ch)
        {
            if (ch >= 0xAC00 && ch <= 0xD7A3)
                return ChoseongTable[(ch - 0xAC00) / 588];
            return ch;
        }

        public static string StripWhitespace(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var chars = new char[text.Length];
            var count = 0;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (!char.IsWhiteSpace(c)) chars[count++] = c;
            }
            return count == text.Length ? text : new string(chars, 0, count);
        }

        public static bool Matches(OwnedCardCollectionItem item, string rawQuery)
        {
            if (item == null) return false;
            if (string.IsNullOrWhiteSpace(rawQuery)) return true;

            var query = rawQuery.Trim();
            if (MatchesTarget(item.SearchableCombined, query)) return true;

            var compactQuery = StripWhitespace(query);
            if (compactQuery.Length > 0 && compactQuery.Length != query.Length)
            {
                if (MatchesTarget(item.SearchableNoSpace, compactQuery)) return true;
            }
            else if (compactQuery.Length > 0 && MatchesTarget(item.SearchableNoSpace, compactQuery))
            {
                return true;
            }

            return false;
        }

        public static bool MatchesTarget(string target, string query)
        {
            if (string.IsNullOrEmpty(query)) return true;
            if (string.IsNullOrEmpty(target) || query.Length > target.Length) return false;

            // Fast path: standard case-insensitive substring match
            if (target.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;

            // Check if query contains any Korean compatibility choseong jamo
            var hasJamo = false;
            for (var i = 0; i < query.Length; i++)
            {
                if (IsChoseongJamo(query[i])) { hasJamo = true; break; }
            }
            if (!hasJamo) return false;

            // Character-by-character window match supporting pure choseong & mixed syllable+choseong
            var limit = target.Length - query.Length;
            for (var start = 0; start <= limit; start++)
            {
                var matched = true;
                for (var j = 0; j < query.Length; j++)
                {
                    var qc = query[j];
                    var tc = target[start + j];
                    if (IsChoseongJamo(qc))
                    {
                        if (ToChoseong(tc) != qc) { matched = false; break; }
                    }
                    else
                    {
                        if (char.ToUpperInvariant(tc) != char.ToUpperInvariant(qc)) { matched = false; break; }
                    }
                }
                if (matched) return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Civilization tab, search query, plus the filter popup's choices. Within a section any chosen value
    /// matches (OR); sections combine with AND; an empty section does not filter.
    /// </summary>
    public sealed class OwnedCardCollectionFilter
    {
        public const int CostSevenPlusBucket = 7;

        public CardAffiliation? Affiliation { get; set; }
        public string SearchQuery { get; set; } = string.Empty;
        public HashSet<OwnedCardDetailKind> Kinds { get; } = new HashSet<OwnedCardDetailKind>();
        public HashSet<CardRarity> Rarities { get; } = new HashSet<CardRarity>();
        public HashSet<OwnedCardCostResource> CostResources { get; } = new HashSet<OwnedCardCostResource>();
        public HashSet<int> CostValues { get; } = new HashSet<int>();
        // "무료" chip: cards whose cost is entirely zero (traps, some spells). Synced with CostValues bucket 0 via UI helpers.
        public bool FreeCost { get; set; }
        public OwnedCardOwnershipFilter Ownership { get; set; }
        public bool UpgradeReadyOnly { get; set; }
        public HashSet<UnitRace> Races { get; } = new HashSet<UnitRace>();

        /// <summary>True when card-kind filter excludes Unit cards, so Race choices must be cleared and disabled.</summary>
        public bool IsRaceFilterDisabled => Kinds.Count > 0 && !Kinds.Contains(OwnedCardDetailKind.Unit);

        public bool IsCostZeroSelected => FreeCost || CostValues.Contains(0);

        /// <summary>Number of active popup sections (the civilization tab and search query are not counted).</summary>
        public int ActiveSectionCount =>
            (Kinds.Count > 0 ? 1 : 0) +
            (Rarities.Count > 0 ? 1 : 0) +
            (CostResources.Count > 0 || (FreeCost && CostValues.Count == 0) ? 1 : 0) +
            (CostValues.Count > 0 ? 1 : 0) +
            (Ownership != OwnedCardOwnershipFilter.All ? 1 : 0) +
            (UpgradeReadyOnly ? 1 : 0) +
            (Races.Count > 0 ? 1 : 0);

        public bool HasAnyActiveConstraint =>
            Affiliation.HasValue || !string.IsNullOrWhiteSpace(SearchQuery) || ActiveSectionCount > 0;

        public void ToggleKind(OwnedCardDetailKind kind)
        {
            if (!Kinds.Remove(kind)) Kinds.Add(kind);
            if (IsRaceFilterDisabled) Races.Clear();
        }

        public void ToggleCostBucket(int bucket)
        {
            var normalized = bucket >= CostSevenPlusBucket ? CostSevenPlusBucket : Math.Max(0, bucket);
            if (!CostValues.Remove(normalized)) CostValues.Add(normalized);
            if (normalized == 0) FreeCost = CostValues.Contains(0);
        }

        public void ToggleFreeCost()
        {
            FreeCost = !FreeCost;
            if (FreeCost) CostValues.Add(0);
            else CostValues.Remove(0);
        }

        public void SetOwnership(OwnedCardOwnershipFilter ownership)
        {
            Ownership = ownership;
            if (ownership == OwnedCardOwnershipFilter.Unowned)
                UpgradeReadyOnly = false;
        }

        public void SetUpgradeReadyOnly(bool enabled)
        {
            UpgradeReadyOnly = enabled;
            if (enabled && Ownership == OwnedCardOwnershipFilter.Unowned)
                Ownership = OwnedCardOwnershipFilter.Owned;
        }

        public void ResetPopupSections()
        {
            Kinds.Clear();
            Rarities.Clear();
            CostResources.Clear();
            CostValues.Clear();
            FreeCost = false;
            Ownership = OwnedCardOwnershipFilter.All;
            UpgradeReadyOnly = false;
            Races.Clear();
        }

        public void ResetAll()
        {
            Affiliation = null;
            SearchQuery = string.Empty;
            ResetPopupSections();
        }
    }

    public static class OwnedCardCollectionQuery
    {
        // Tab and sort order: 판타지 → 무림 → 과학문명 → 중립.
        public static readonly CardAffiliation[] AffiliationOrder =
        {
            CardAffiliation.Fantasy,
            CardAffiliation.Murim,
            CardAffiliation.ScienceCivilization,
            CardAffiliation.Neutral
        };

        public static List<OwnedCardCollectionItem> Apply(IEnumerable<OwnedCardCollectionItem> items, OwnedCardCollectionFilter filter)
        {
            var result = new List<OwnedCardCollectionItem>();
            if (items == null) return result;
            foreach (var item in items)
                if (item != null && Matches(item, filter)) result.Add(item);
            result.Sort(Compare);
            return result;
        }

        public static bool MatchesTab(OwnedCardCollectionItem item, OwnedCardCollectionFilter filter)
        {
            return filter?.Affiliation == null || item.Affiliation == filter.Affiliation.Value;
        }

        public static bool Matches(OwnedCardCollectionItem item, OwnedCardCollectionFilter filter)
        {
            if (filter == null) return true;
            if (!MatchesTab(item, filter)) return false;
            if (!string.IsNullOrWhiteSpace(filter.SearchQuery) && !OwnedCardSearchMatcher.Matches(item, filter.SearchQuery))
                return false;
            if (filter.Kinds.Count > 0 && !filter.Kinds.Contains(item.Kind)) return false;
            if (filter.Rarities.Count > 0 && !filter.Rarities.Contains(item.Rarity)) return false;

            if (!MatchesCostFilters(item, filter)) return false;

            if (filter.Ownership == OwnedCardOwnershipFilter.Owned && !item.IsOwned) return false;
            if (filter.Ownership == OwnedCardOwnershipFilter.Unowned && item.IsOwned) return false;
            if (filter.UpgradeReadyOnly && !item.IsUpgradeReady) return false;
            if (filter.Races.Count > 0)
            {
                // Races exist only on units; buildings/spells never match a race choice.
                var raceMatch = false;
                foreach (var race in item.Races)
                    raceMatch |= filter.Races.Contains(race);
                if (!raceMatch) return false;
            }

            return true;
        }

        private static bool MatchesCostFilters(OwnedCardCollectionItem item, OwnedCardCollectionFilter filter)
        {
            var hasResources = filter.CostResources.Count > 0;
            var hasValues = filter.CostValues.Count > 0;
            var hasFree = filter.FreeCost;
            if (!hasResources && !hasValues && !hasFree) return true;

            var hasNonZeroValues = false;
            var hasZeroValue = false;
            if (hasValues)
            {
                foreach (var bucket in filter.CostValues)
                {
                    if (bucket == 0) hasZeroValue = true;
                    else hasNonZeroValues = true;
                }
            }

            // Free (cost 0) + Resource(s) without non-zero cost buckets: OR (e.g. Free OR Gold)
            if (hasResources && hasFree && !hasNonZeroValues)
            {
                if (item.CostTotal == 0) return true;
                foreach (var resource in filter.CostResources)
                    if (item.UsesResource(resource)) return true;
                return false;
            }

            // Free/0 explicitly selected alongside both resource(s) and non-zero cost values:
            // cost 0 matches immediately; otherwise must satisfy BOTH resource AND non-zero cost bucket.
            if (item.CostTotal == 0 && (hasFree || hasZeroValue))
                return true;

            if (hasResources || (hasFree && !hasValues))
            {
                var resMatch = hasFree && item.CostTotal == 0;
                foreach (var resource in filter.CostResources)
                    resMatch |= item.UsesResource(resource);
                if (!resMatch) return false;
            }

            if (hasValues)
            {
                var valueMatch = false;
                foreach (var bucket in filter.CostValues)
                {
                    if (bucket >= OwnedCardCollectionFilter.CostSevenPlusBucket)
                    {
                        if (item.CostTotal >= OwnedCardCollectionFilter.CostSevenPlusBucket) { valueMatch = true; break; }
                    }
                    else if (item.CostTotal == bucket)
                    {
                        valueMatch = true;
                        break;
                    }
                }
                if (!valueMatch) return false;
            }

            return true;
        }

        public static int Compare(OwnedCardCollectionItem left, OwnedCardCollectionItem right)
        {
            var byAffiliation = AffiliationRank(left.Affiliation).CompareTo(AffiliationRank(right.Affiliation));
            if (byAffiliation != 0) return byAffiliation;
            var byCost = left.CostTotal.CompareTo(right.CostTotal);
            if (byCost != 0) return byCost;
            // User 2026-12-19 (CC-20261219-01): ties break on the card ID, not the shown name, so the order is
            // the same in every language (localized names used to reorder cards between Korean and English).
            return string.CompareOrdinal(left.CardId, right.CardId);
        }

        public static int AffiliationRank(CardAffiliation affiliation)
        {
            var index = Array.IndexOf(AffiliationOrder, affiliation);
            return index < 0 ? AffiliationOrder.Length : index;
        }
    }
}
