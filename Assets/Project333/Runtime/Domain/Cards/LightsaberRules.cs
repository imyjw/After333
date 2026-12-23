namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// Shared constants for the Science Civilization Common weapon card 광선검 (Lightsaber).
    /// User decision 2026-12-21: Power 2, Melee Physical, ATK 25 (+1/+2/+3 cumulative to Lv.3 31),
    /// Durability 2, Weapon + Power Upkeep 1 (unpaid destroys weapon; exempt when adjacent to PowerSatellite),
    /// Draft On, Rewards On.
    /// </summary>
    public static class LightsaberRules
    {
        public const string CardId = "Lightsaber";
        public const string DisplayName = "광선검";
        public const string DisplayNameEn = "Lightsaber";
        public const int PowerCost = 2;
        public const int BaseAttack = 25;
        public const int BaseDurability = 2;
        public const int PowerUpkeep = 1;
        public const string SpecialEffectText = "무기, 전력 소모:1";
        public const string MasterWeaponVisualId = "Lightsaber";

        public static int GetAttack(int upgradeLevel)
        {
            return SpellUpgradeRules.ApplyLevelBonus(BaseAttack, upgradeLevel);
        }
    }
}
