using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Domain.Cards
{
    public static class R320Rules
    {
        public const string CardId = "R-320";
        public const string DisplayName = "R-320";
        // 2026-12-06 user decision: play cost Power 4 (was 3); the active repair costs nothing (was Power 1).
        public const int PlayPowerCost = 4;
        public const int BaseAttack = 3;
        public const int BaseHealth = 10; // 2026-12-06 user decision (was 20)
        public const int RepairHealAmount = 20;
        public const string RepairEffectId = "r320_repair";
        public const string RepairAnimationStateName = "Repair";
        public const float RepairAnimationDurationSeconds = 0.5f;
        public const string SpecialEffectText = "액티브: 1턴에 1번, 같은 열의 기계 종족의 체력을 20 회복한다";

        public static bool IsR320(OccupantState occupant) =>
            occupant != null &&
            occupant.Kind == OccupantKind.Unit &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);

        public static bool IsEligibleRepairTarget(OccupantState candidate) =>
            candidate is UnitState unit &&
            unit.IsAlive &&
            unit.CanBeAffected &&
            unit.HasRace(UnitRace.Robot);

        public static TileCoord GetOppositeRowCoord(TileCoord source) =>
            new TileCoord(source.Column, source.Row == 0 ? 1 : 0);

        public static OccupantState FindSameColumnRobotTarget(BattleState state, PlayerId ownerId, TileCoord source)
        {
            if (state == null)
            {
                return null;
            }

            var board = state.GetBoard(ownerId);
            if (!board.IsInside(source))
            {
                return null;
            }

            var oppositeCoord = GetOppositeRowCoord(source);
            if (!board.IsInside(oppositeCoord))
            {
                return null;
            }

            var candidate = board.GetOccupant(oppositeCoord);
            return IsEligibleRepairTarget(candidate) ? candidate : null;
        }
    }
}
