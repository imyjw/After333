namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// Shared constants for the Fantasy Rare ranged magic weapon card 네크로노미콘 (Necronomicon).
    /// User decision 2026-12-23: Mana 4, Ranged Magic, ATK 24 (+1/+2/+3 cumulative to Lv.3 30),
    /// Durability 2, Weapon + Deploy (grant Revive to a chosen non-Master unit), Draft On, Rewards On.
    /// </summary>
    public static class NecronomiconRules
    {
        public const string CardId = "Necronomicon";
        public const string DisplayName = "네크로노미콘";
        public const string DisplayNameEn = "Necronomicon";
        public const int ManaCost = 4;
        public const int BaseAttack = 24;
        public const int BaseDurability = 2;
        public const string EffectText = "출정: 마스터를 제외한 유닛 하나에게 소생을 부여한다.";
        public const string SpecialEffectText = "무기";
        public const string MasterWeaponVisualId = "Necronomicon";

        public static int GetAttack(int upgradeLevel)
        {
            return SpellUpgradeRules.ApplyLevelBonus(BaseAttack, upgradeLevel);
        }
    }
}
