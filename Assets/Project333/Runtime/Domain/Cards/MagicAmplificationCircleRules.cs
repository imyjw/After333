namespace Project333.Runtime.Domain.Cards
{
    public static class MagicAmplificationCircleRules
    {
        public const string CardId = "MagicAmplificationCircle";
        public const string DisplayName = "마법 증폭진";
        // User-confirmed 2026-11-22: converted from a spell into a non-attacking Building.
        public const int ManaCost = 2;
        public const int BaseHealth = 10;
        public const int BuildingSpellPower = 10;
        public const string SpecialEffectText = "주문력+10";

        // Legacy spell form only: snapshots saved before the conversion may still hold an
        // unexpired turn buff with this effect id; restore, total and expire it unchanged.
        public const string EffectId = "magic_amplification_circle";
        public const int SpellPowerBonus = 10;
    }
}
