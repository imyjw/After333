namespace Project333.Runtime.Domain.Cards
{
    // 장갑차 (user spec 2026-11-24; HP revised 2026-11-26 to 25): science Common unit, power 3, ATK 15 / HP 25, melee Physical,
    // DEF 20/0, can move, Robot (기계). Power upkeep 1. No card effect. Standard unit upgrade.
    public static class ArmoredVehicleRules
    {
        public const string CardId = "ArmoredVehicle";
        public const string DisplayName = "장갑차";
        public const string SpecialEffectText = "전력 소모:1";
        public const int PowerCost = 3;
        public const int PowerUpkeep = 1;
        public const int BaseAttack = 15;
        public const int BaseHealth = 25;
        public const int PhysicalDefense = 20;
        public const int MagicDefense = 0;
    }
}
