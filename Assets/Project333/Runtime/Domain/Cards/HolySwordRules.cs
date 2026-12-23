namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// Shared constants for the Fantasy Unique weapon card 성검 (HolySword).
    /// User decision 2026-12-22: Mana 3, Melee Fixed, ATK 33 (+1/+2/+3 cumulative to Lv.3 39),
    /// Durability 3, Weapon + Purify, Draft On, Rewards On. Uses Hero's radiant holy sword visual.
    /// </summary>
    public static class HolySwordRules
    {
        public const string CardId = "HolySword";
        public const string DisplayName = "성검";
        public const string DisplayNameEn = "Holy Sword";
        public const int ManaCost = 3;
        public const int BaseAttack = 33;
        public const int BaseDurability = 3;
        public const string SpecialEffectText = "무기, 정화";
        public const string MasterWeaponVisualId = "HolySword";

        public static int GetAttack(int upgradeLevel)
        {
            return SpellUpgradeRules.ApplyLevelBonus(BaseAttack, upgradeLevel);
        }
    }
}
