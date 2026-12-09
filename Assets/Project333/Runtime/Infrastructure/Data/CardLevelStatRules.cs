using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Infrastructure.Data
{
    public static class CardLevelStatRules
    {
        private const string RobotFactoryCardId = "RobotFactory";

        // User 2026-12-01 (max level 3). Standard, incl. Demon King and Hero: Lv.1 HP +3, Lv.2 HP +3, Lv.3 ATK +3
        // (cumulative Lv.1 0/+3, Lv.2 0/+6, Lv.3 +3/+6).
        public const int StandardHpPerLevel = 3;
        public const int StandardAttackLevel = 3;
        public const int StandardAttackBonus = 3;

        // A-212, Cerberus, A-413: Lv.1 HP +3, Lv.2 HP +3, Lv.3 ATK +1 (Lv.3 total +1/+6).
        public const int SmallAttackBonus = 1;

        // HP-only buildings and Scout Drone: HP +3 at every level (Lv.3 total HP +9), no ATK.
        public const int HpOnlyHpPerLevel = 3;

        public static CardLevelStatBonus CalculateBonus(int upgradeLevel)
        {
            return CalculateHpThenAttack(NormalizeLevel(upgradeLevel), StandardAttackBonus);
        }

        public static CardLevelStatBonus CalculateBonus(string cardId, int upgradeLevel)
        {
            var normalizedLevel = NormalizeLevel(upgradeLevel);
            if (string.Equals(cardId, "A-212", System.StringComparison.Ordinal) ||
                string.Equals(cardId, "Cerberus", System.StringComparison.Ordinal) ||
                string.Equals(cardId, A413Rules.CardId, System.StringComparison.Ordinal))
            {
                return CalculateHpThenAttack(normalizedLevel, SmallAttackBonus);
            }

            return GrantsHpAtEveryLevel(cardId)
                ? new CardLevelStatBonus(0, normalizedLevel * HpOnlyHpPerLevel)
                : CalculateBonus(normalizedLevel);
        }

        private static CardLevelStatBonus CalculateHpThenAttack(int normalizedLevel, int attackBonusAtLevelThree)
        {
            var attackBonus = normalizedLevel >= StandardAttackLevel ? attackBonusAtLevelThree : 0;
            var hpLevels = normalizedLevel >= StandardAttackLevel ? StandardAttackLevel - 1 : normalizedLevel;
            return new CardLevelStatBonus(attackBonus, hpLevels * StandardHpPerLevel);
        }

        private static bool GrantsHpAtEveryLevel(string cardId)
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
                   string.Equals(cardId, RandomMachineRules.CardId, System.StringComparison.Ordinal) ||
                   string.Equals(cardId, ScoutDroneRules.CardId, System.StringComparison.Ordinal);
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
