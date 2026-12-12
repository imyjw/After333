namespace Project333.Runtime.Domain.Cards
{
    // A-413 (user spec 2026-11-23; cost revised 2026-11-24 to power 5): science Common military robot dog, ATK 10 / HP 10, ranged Physical,
    // DEF 0/0, can move, Robot (기계). Triple Attack (hitsPerAttack 3) + power upkeep 1. No card effect.
    // Upgrade (user 2026-12-11, max level 3): Lv.1 HP +1, Lv.2 ATK +1/HP +2, Lv.3 ATK +1/HP +3 (Lv.3: 12 / 16). See CardLevelStatRules.
    public static class A413Rules
    {
        public const string CardId = "A-413";
        public const string DisplayName = "A-413";
        public const string SpecialEffectText = "3연타\n전력 소모:1";
        public const int PowerCost = 5;
        public const int PowerUpkeep = 1;
        public const int BaseAttack = 10;
        public const int BaseHealth = 10;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;
        public const int HitsPerAttack = 3;
    }
}
