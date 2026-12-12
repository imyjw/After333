namespace Project333.Runtime.Domain.Cards
{
    // User 2026-12-11: max upgrade level 3; every upgradeable spell gains effect value / damage
    // +1 at Lv.1, +2 at Lv.2 and +3 at Lv.3, summed (totals Lv.1 +1, Lv.2 +3, Lv.3 +6; was +3 per level).
    // Shared by damage spells, traps and the scripted effect-amount spells.
    public static class SpellUpgradeRules
    {
        public const int MaxLevel = 3;

        // Stored levels outside 0..MaxLevel are treated as Lv.0, as before.
        public static int ApplyLevelBonus(int baseAmount, int upgradeLevel)
        {
            return baseAmount + GetLevelBonus(upgradeLevel);
        }

        // Lv.N adds N on top of Lv.N-1: 0, 1, 3, 6.
        public static int GetLevelBonus(int upgradeLevel)
        {
            var level = upgradeLevel < 0 || upgradeLevel > MaxLevel ? 0 : upgradeLevel;
            return level * (level + 1) / 2;
        }
    }
}
