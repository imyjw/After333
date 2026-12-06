using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class OrcWarchiefRules
    {
        public const string CardId = "OrcWarchief";
        public const string DisplayName = "오크 대족장";
        public const int ManaCost = 8;
        public const int BaseAttack = 60;
        public const int BaseHealth = 70;
        public const int PhysicalDefense = 10;
        public const int MagicDefense = 10;
        public const int AuraAttackBonus = 30;
        public const string EffectText = "내 전장의 모든 오크족들의 공격력+30";
        public const string SpecialEffectText = "불굴"; // Korean display text (user 2026-12-02)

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
