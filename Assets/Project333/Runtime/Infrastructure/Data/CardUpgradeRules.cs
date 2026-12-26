using System;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Infrastructure.Data
{
    public static class CardUpgradeRules
    {
        // User 2026-12-01: max level 13 -> 3.
        // User 2026-12-12 (CC-20261212-07): target Lv.1/2/3 cost card copies 3/13/33, account gold 10/100/333
        // and Stardust 3/33/333 (previously copies and gold 3/33/333). Server truth: card_upgrade_costs (0032).
        // User 2026-12-13 (CC-20261213-02, docs/economy_design.md): copies 3/10/30, gold 10/100/333, Stardust 1/5/20
        // (card_upgrade_costs 0034). The app shows the server economy config; these values are the fallback and tutorial.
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
                           string.Equals(cardDefinition.CardId, FrostStormRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, SupereruptionRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, HPPotionRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, FastingPillRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, TimedBombRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(cardDefinition.CardId, WhitePhosphorusGrenadeRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                           WeaponRules.IsUpgradeableWeaponCard(cardDefinition.CardId);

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
            cost = nextLevel switch
            {
                1 => new CardUpgradeCost(normalizedCurrentLevel, nextLevel, 3, 10, 1),
                2 => new CardUpgradeCost(normalizedCurrentLevel, nextLevel, 10, 100, 5),
                _ => new CardUpgradeCost(normalizedCurrentLevel, nextLevel, 30, 333, 20),
            };
            return true;
        }
    }
}
