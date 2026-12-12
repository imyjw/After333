using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Infrastructure.Data
{
    public static class CardLevelStatRules
    {
        private const string RobotFactoryCardId = "RobotFactory";
        private const string GwangmaCardId = "Gwangma";

        // User 2026-12-11 (max level 3). Each schedule lists the gain added by Lv.1, Lv.2 and Lv.3;
        // a card's bonus is the sum of every gain up to its level. Every schedule uses HP +1/+2/+3
        // (totals Lv.1 +1, Lv.2 +3, Lv.3 +6).
        private static readonly int[] HpGains = { 1, 2, 3 };

        // Standard, incl. Demon King, Hero and Scout Drone: ATK +1/+2/+3 (totals +1, +3, +6).
        private static readonly int[] StandardAttackGains = { 1, 2, 3 };

        // A-212, Cerberus, A-413 (multi-hit): ATK +0/+1/+1 (totals 0, +1, +2).
        private static readonly int[] MultiHitAttackGains = { 0, 1, 1 };

        // Gwangma (2 hits): ATK +1/+1/+1 (totals +1, +2, +3).
        private static readonly int[] GwangmaAttackGains = { 1, 1, 1 };

        // All 11 current Buildings: HP only, no ATK.
        private static readonly int[] NoAttackGains = { 0, 0, 0 };

        public static CardLevelStatBonus CalculateBonus(int upgradeLevel)
        {
            return Sum(StandardAttackGains, NormalizeLevel(upgradeLevel));
        }

        public static CardLevelStatBonus CalculateBonus(string cardId, int upgradeLevel)
        {
            return Sum(GetAttackGains(cardId), NormalizeLevel(upgradeLevel));
        }

        private static int[] GetAttackGains(string cardId)
        {
            if (string.Equals(cardId, "A-212", System.StringComparison.Ordinal) ||
                string.Equals(cardId, "Cerberus", System.StringComparison.Ordinal) ||
                string.Equals(cardId, A413Rules.CardId, System.StringComparison.Ordinal))
            {
                return MultiHitAttackGains;
            }

            if (string.Equals(cardId, GwangmaCardId, System.StringComparison.Ordinal))
            {
                return GwangmaAttackGains;
            }

            return IsHpOnlyBuilding(cardId) ? NoAttackGains : StandardAttackGains;
        }

        private static CardLevelStatBonus Sum(int[] attackGains, int normalizedLevel)
        {
            var attackBonus = 0;
            var hpBonus = 0;
            for (var index = 0; index < normalizedLevel; index++)
            {
                attackBonus += attackGains[index];
                hpBonus += HpGains[index];
            }

            return new CardLevelStatBonus(attackBonus, hpBonus);
        }

        private static bool IsHpOnlyBuilding(string cardId)
        {
            return string.Equals(cardId, RobotFactoryCardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, "ManaPond", System.StringComparison.Ordinal) ||
                   string.Equals(cardId, MagicAmplificationCircleRules.CardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, GaebangBranchRules.CardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, InnRules.CardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, MerchantCaravanRules.CardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, PowerPlantRules.CardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, GigaFactoryRules.CardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, PowerSatelliteRules.CardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, NuclearPowerPlantRules.CardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, RandomMachineRules.CardId, System.StringComparison.Ordinal);
        }

        public static int ApplyAttackBonus(int baseAttack, int upgradeLevel)
        {
            return baseAttack + CalculateBonus(upgradeLevel).AttackBonus;
        }

        public static int ApplyAttackBonus(string cardId, int baseAttack, int upgradeLevel)
        {
            return baseAttack + CalculateBonus(cardId, upgradeLevel).AttackBonus;
        }

        public static int ApplyHpBonus(int baseHp, int upgradeLevel)
        {
            return baseHp + CalculateBonus(upgradeLevel).HpBonus;
        }

        public static int ApplyHpBonus(string cardId, int baseHp, int upgradeLevel)
        {
            return baseHp + CalculateBonus(cardId, upgradeLevel).HpBonus;
        }

        private static int NormalizeLevel(int upgradeLevel)
        {
            if (upgradeLevel <= 0)
            {
                return 0;
            }

            return upgradeLevel > CardUpgradeRules.MaxLevel
                ? CardUpgradeRules.MaxLevel
                : upgradeLevel;
        }
    }
}
