using System;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Infrastructure.Data
{
    public static class CardUpgradeRules
    {
        // User 2026-12-01: max level 13 -> 3. Target Lv.1/2/3 cost 3/33/333 copies and the same account gold.
        public const int MaxLevel = 3;
        private const string FireboltCardId = "firebolt";
        private const string FirewallCardId = "Firewall";
        private const string RpgCardId = "RPG";

        public static bool IsCardUpgradeable(CardDefinition cardDefinition)
        {
            if (cardDefinition == null)
            {
                return false;
            }

            switch (cardDefinition.CardType)
            {
                case CardType.Unit:
                case CardType.Building:
                    return true;

                case CardType.Spell:
                    return string.Equals(cardDefinition.CardId, FireboltCardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, FirewallCardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, RpgCardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, BiochemicalBombRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, NuclearRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, EarthquakeRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, MeteorRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, FireSpearRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, SummonTrapCardRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, ReboundingQiCardRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, DaehwandanCardRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, BioEnhancerRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, LifeInjectorRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, NanoMachineRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, ManaPotionRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, HPPotionRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, FastingPillRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, TimedBombRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, WhitePhosphorusGrenadeRules.CardId, StringComparison.OrdinalIgnoreCase);

                default:
                    return false;
            }
        }

        public static bool IsMaxLevel(int currentLevel)
        {
            return currentLevel >= MaxLevel;
        }

        public static bool TryGetNextUpgradeCost(int currentLevel, out CardUpgradeCost cost)
        {
            var normalizedCurrentLevel = currentLevel < 0 ? 0 : currentLevel;
            if (normalizedCurrentLevel >= MaxLevel)
            {
                cost = default;
                return false;
            }

            var nextLevel = normalizedCurrentLevel + 1;
            var requiredAmount = nextLevel switch
            {
                1 => 3,
                2 => 33,
                _ => 333,
            };
            cost = new CardUpgradeCost(
                normalizedCurrentLevel,
                nextLevel,
                requiredAmount,
                requiredAmount);
            return true;
        }
    }
}
