namespace Project333.Runtime.Domain.Cards
{
    public static class PowerPlantRules
    {
        public const string CardId = "PowerPlant";
        public const int PlayPowerCost = 1;
        public const int BaseHealth = 30;
        public const int TriggerGoldCost = 1;
        public const int PowerGain = 2;
        // Board presentation (2026-11-30): the Active clip plays once on activation, then Idle.
        public const string ActiveAnimationStateName = "Active";
        public const float ActiveAnimationDurationSeconds = 5f / 12f;
    }
}
