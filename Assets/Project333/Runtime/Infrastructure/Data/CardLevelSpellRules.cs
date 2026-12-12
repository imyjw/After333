using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Infrastructure.Data
{
    public static class CardLevelSpellRules
    {
        // User 2026-12-11: damage +1/+2/+3 at Lv.1/2/3, summed (0, 1, 3, 6); out-of-range stored levels count as Lv.0.
        public static int ApplyDamageBonus(int baseDamage, int upgradeLevel)
        {
            return SpellUpgradeRules.ApplyLevelBonus(baseDamage, upgradeLevel);
        }
    }
}
