namespace Project333.Runtime.Domain.Cards
{
    // The card reuses the shared Berserker trait and confirmed standard unit upgrade schedule.
    public static class OrcBerserkerRules
    {
        public const string CardId = "OrcBerserker";
        public const string DisplayName = "오크 광전사";
        public const int BaseAttack = 30;
        public const int BaseHealth = 50;
        public const int ManaCost = 5;
        public const string SpecialEffectText = "버서커"; // Korean display text (user 2026-12-02)
    }
}
