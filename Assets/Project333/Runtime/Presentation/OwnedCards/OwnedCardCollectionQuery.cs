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
            int copyCount, int upgradeLevel, bool isUpgradeable, bool isUpgradeReady)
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
    /// Civilization tab plus the filter popup's choices (user 2026-12-02). Within a section any chosen value
    /// matches; sections combine with AND; an empty section does not filter.
    /// </summary>
    public sealed class OwnedCardCollectionFilter
    {
        public CardAffiliation? Affiliation { get; set; }
        public HashSet<OwnedCardDetailKind> Kinds { get; } = new HashSet<OwnedCardDetailKind>();
        public HashSet<CardRarity> Rarities { get; } = new HashSet<CardRarity>();
        public HashSet<OwnedCardCostResource> CostResources { get; } = new HashSet<OwnedCardCostResource>();
        // "무료" chip: cards whose cost is entirely zero (traps, some spells). Part of the cost section.
        public bool FreeCost { get; set; }
        public OwnedCardOwnershipFilter Ownership { get; set; }
        public bool UpgradeReadyOnly { get; set; }
        public HashSet<UnitRace> Races { get; } = new HashSet<UnitRace>();

        /// <summary>Number of active popup sections (the tab is not counted).</summary>
        public int ActiveSectionCount =>
            (Kinds.Count > 0 ? 1 : 0) + (Rarities.Count > 0 ? 1 : 0) +
            (CostResources.Count > 0 || FreeCost ? 1 : 0) + (Ownership != OwnedCardOwnershipFilter.All ? 1 : 0) +
            (UpgradeReadyOnly ? 1 : 0) + (Races.Count > 0 ? 1 : 0);

        public void ResetPopupSections()
        {
            Kinds.Clear();
            Rarities.Clear();
            CostResources.Clear();
            FreeCost = false;
            Ownership = OwnedCardOwnershipFilter.All;
            UpgradeReadyOnly = false;
            Races.Clear();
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
            if (filter.Kinds.Count > 0 && !filter.Kinds.Contains(item.Kind)) return false;
            if (filter.Rarities.Count > 0 && !filter.Rarities.Contains(item.Rarity)) return false;
            if (filter.CostResources.Count > 0 || filter.FreeCost)
            {
                var costMatch = filter.FreeCost && item.CostTotal == 0;
                foreach (var resource in filter.CostResources)
                    costMatch |= item.UsesResource(resource);
                if (!costMatch) return false;
            }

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
