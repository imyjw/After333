using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Infrastructure.Data
{
    public static class CardLevelSpellRules
    {
        // User 2026-12-01: +3 damage per level (Lv.0-3); out-of-range stored levels count as Lv.0.
        public static int ApplyDamageBonus(int baseDamage, int upgradeLevel)
        {
            return SpellUpgradeRules.ApplyLevelBonus(baseDamage, upgradeLevel);
        }
    }
}
