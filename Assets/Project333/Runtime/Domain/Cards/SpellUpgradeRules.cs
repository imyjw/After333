namespace Project333.Runtime.Domain.Cards
{
    // User 2026-12-01: max upgrade level 3 (was 13); every upgradeable spell gains +3 effect value / damage per level
    // (was +1). Shared by damage spells, traps and the scripted effect-amount spells.
    public static class SpellUpgradeRules
    {
        public const int MaxLevel = 3;
        public const int AmountPerLevel = 3;

        // Stored levels outside 0..MaxLevel are treated as Lv.0, as before.
        public static int ApplyLevelBonus(int baseAmount, int upgradeLevel)
        {
            var level = upgradeLevel < 0 || upgradeLevel > MaxLevel ? 0 : upgradeLevel;
            return baseAmount + level * AmountPerLevel;
        }
    }
}
