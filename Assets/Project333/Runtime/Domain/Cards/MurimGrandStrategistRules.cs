using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class MurimGrandStrategistRules
    {
        public const string CardId = "MurimGrandStrategist";
        public const string DisplayName = "무림맹 총군사";
        public const int QiCost = 8; // 2026-11-30: 기 7 → 8
        public const int BaseAttack = 3;
        public const int BaseHealth = 20;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;
        public const int AuraAttackBonus = 20;
        public const string EffectText = "내 유닛들(마스터 포함)의 공격력+20";

        public static bool IsActiveSource(OccupantState occupant) =>
            occupant is UnitState && occupant.Kind == OccupantKind.Unit &&
            !string.IsNullOrWhiteSpace(occupant.RuntimeId) &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal) &&
            occupant.IsAlive && !occupant.EffectsSuppressed;

        // User decision 2026-11-30: the own master also receives the aura (buildings still do not).
        public static bool IsRecipient(OccupantState occupant) =>
            occupant is UnitState && (occupant.Kind == OccupantKind.Unit || occupant.Kind == OccupantKind.Master);

        internal static bool IsAura(CombatStatBuffState buff) =>
            buff != null && string.Equals(buff.SourceCardId, CardId, StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(buff.SourceRuntimeId);
    }
}
