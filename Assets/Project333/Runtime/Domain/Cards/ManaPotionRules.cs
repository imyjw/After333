using System;

namespace Project333.Runtime.Domain.Cards
{
    // Player-wide SpellPower buff until the caster's turn ends; each cast stacks its own amount.
    public static class ManaPotionRules
    {
        public const string CardId = "ManaPotion";
        public const string DisplayName = "마나포션";
        public const string EffectId = "mana_potion";
        public const int ManaCost = 1;
        public const int BaseEffectAmount = 10;
        public const int MaxUpgradeLevel = SpellUpgradeRules.MaxLevel;
        public const string EffectDescription = "턴이 끝날 때까지 주문력+10";

        public static int GetSpellPowerBonus(int baseAmount, int upgradeLevel)
        {
            if (baseAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseAmount));
            }

            return SpellUpgradeRules.ApplyLevelBonus(baseAmount, upgradeLevel);
        }

        public static string DescribeEffect(int bonus) => $"턴이 끝날 때까지 주문력+{bonus}";
    }
}
