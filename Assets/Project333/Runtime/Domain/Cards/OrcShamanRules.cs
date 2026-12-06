using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class OrcShamanRules
    {
        public const string CardId = "OrcShaman";
        public const string DisplayName = "오크 주술사";
        public const int ManaCost = 4;
        public const int BaseAttack = 20;
        public const int BaseHealth = 20;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 10;
        public const int AuraHealthBonus = 10;
        public const string EffectText = "내 전장의 오크족들의 체력+10";

        public static bool IsActiveSource(OccupantState occupant) =>
            occupant is UnitState && occupant.Kind == OccupantKind.Unit &&
            !string.IsNullOrWhiteSpace(occupant.RuntimeId) &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal) &&
            occupant.IsAlive && !occupant.EffectsSuppressed;

        public static bool IsRecipient(OccupantState occupant) =>
            occupant is UnitState unit && occupant.Kind == OccupantKind.Unit && unit.HasRace(UnitRace.Orc);

        internal static bool IsAura(CombatStatBuffState buff) =>
            buff != null && string.Equals(buff.SourceCardId, CardId, StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(buff.SourceRuntimeId);
    }
}
