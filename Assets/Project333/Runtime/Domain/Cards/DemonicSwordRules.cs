namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// Shared constants for the Fantasy Rare weapon card 마검 (DemonicSword).
    /// User decision 2026-12-22 (rarity revised Unique -> Rare 2026-12-23):
    /// Mana 4, Melee Physical, ATK 44 (+1/+2/+3 cumulative to Lv.3 50),
    /// Durability 1, Weapon + Lifesteal, Draft On, Rewards On.
    /// </summary>
    public static class DemonicSwordRules
    {
        public const string CardId = "DemonicSword";
        public const string DisplayName = "마검";
        public const string DisplayNameEn = "Demonic Sword";
        public const int ManaCost = 4;
        public const int BaseAttack = 44;
        public const int BaseDurability = 1;
        public const string SpecialEffectText = "무기, 흡혈";
        public const string MasterWeaponVisualId = "DemonicSword";

        public static int GetAttack(int upgradeLevel)
        {
            return SpellUpgradeRules.ApplyLevelBonus(BaseAttack, upgradeLevel);
        }
    }
}
