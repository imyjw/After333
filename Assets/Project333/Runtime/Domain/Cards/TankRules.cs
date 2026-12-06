namespace Project333.Runtime.Domain.Cards
{
    // 탱크 (user spec 2026-11-24; revised 2026-11-28): science Uncommon unit, power 8, ATK 60 / HP 60, ranged Physical,
    // DEF 10/0, can move, Robot (기계). Power upkeep 2. No card effect. Standard unit upgrade.
    public static class TankRules
    {
        public const string CardId = "Tank";
        public const string DisplayName = "탱크";
        public const string SpecialEffectText = "전력 소모:2";
        public const int PowerCost = 8;
        public const int PowerUpkeep = 2;
        public const int BaseAttack = 60;
        public const int BaseHealth = 60;
        public const int PhysicalDefense = 10;
        public const int MagicDefense = 0;
    }
}
