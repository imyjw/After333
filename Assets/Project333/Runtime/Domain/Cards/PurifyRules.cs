namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// Shared rules and tooltip strings for the Purify (정화) special effect (user decision 2026-12-22):
    /// Silences an Undead target before damage calculation on normal attacks, melee counterattacks, and piercing hits.
    /// </summary>
    public static class PurifyRules
    {
        public const string KeywordKo = "정화";
        public const string KeywordEn = "Purify";

        public const string TooltipDescriptionKo = "언데드를 공격할 때 대상을 <b>침묵</b>시킨다.";
        public const string TooltipDescriptionEn = "<b>Silences</b> an Undead target before dealing damage when attacking.";

        public const string SilenceTooltipTitleKo = "침묵";
        public const string SilenceTooltipTitleEn = "Silence";

        public const string SilenceTooltipDescriptionKo = "부여된 버프와 카드 효과·특수효과를 제거한다.";
        public const string SilenceTooltipDescriptionEn = "Removes buffs, card effects, and special abilities.";

        public static bool IsPurifyTarget(OccupantState target)
        {
            return target is UnitState unit &&
                   unit.IsAlive &&
                   !unit.IsSealbound &&
                   unit.HasRace(UnitRace.Undead);
        }
    }
}
