using System;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    public static class PowerSatelliteRules
    {
        public const string CardId = "PowerSatellite";
        public const string DisplayName = "발전 위성";
        public const int PlayPowerCost = 3;
        public const int BaseHealth = 20;
        // 비행 추가 (2026-12-26): hasFlying true, keyword shown on its own line like ScoutDrone.
        public const string SpecialEffectText = "인접한 타일의 소환물들의 전력 소모를 면제한다.\n비행";
        public const string TransmitAnimationStateName = "Transmit";
        public const float TransmitAnimationDurationSeconds = 6f / 12f;

        public static bool IsPowerSatellite(OccupantState occupant) =>
            occupant != null &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);

        public static bool IsActiveSource(OccupantState occupant) =>
            occupant is BuildingState &&
            IsPowerSatellite(occupant) &&
            occupant.IsAlive &&
            !occupant.EffectsSuppressed &&
            !occupant.IsSealbound;

        public static bool AreAdjacent(TileCoord a, TileCoord b) =>
            Math.Abs(a.Column - b.Column) + Math.Abs(a.Row - b.Row) == 1;

        public static bool IsUpkeepExempt(BoardState board, OccupantState occupant)
        {
            if (board == null || occupant == null || !occupant.IsAlive)
            {
                return false;
            }

            foreach (var candidate in board.EnumerateOccupants())
            {
                if (candidate == null || candidate == occupant || !IsActiveSource(candidate))
                {
                    continue;
                }

                if (AreAdjacent(candidate.Position, occupant.Position))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
