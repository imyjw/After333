using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class SangunRules
    {
        public const string CardId = "Sangun";
        public const string DisplayName = "영물:산군";
        public const int BaseAttack = 30;
        public const int BaseHealth = 30;
        public const int QiCost = 4;
        public const int AuraAttackBonus = 10;

        public static bool IsActiveSource(OccupantState occupant) =>
            occupant is UnitState && occupant.Kind == OccupantKind.Unit &&
            !string.IsNullOrWhiteSpace(occupant.RuntimeId) &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal) &&
            occupant.IsAlive && !occupant.EffectsSuppressed;

        public static bool IsRecipient(OccupantState occupant) =>
            occupant is UnitState unit && occupant.Kind == OccupantKind.Unit && unit.HasRace(UnitRace.Beast);

        internal static bool IsAura(CombatStatBuffState buff) =>
            buff != null && string.Equals(buff.SourceCardId, CardId, StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(buff.SourceRuntimeId);
    }
}
