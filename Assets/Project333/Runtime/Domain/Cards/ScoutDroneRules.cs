using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Domain.Cards
{
    public static class ScoutDroneRules
    {
        public const string CardId = "ScoutDrone";
        public const string DisplayName = "정찰 드론";
        public const int PowerCost = 2;
        public const int BaseAttack = 10;
        public const int BaseHealth = 10;
        public const int TurnStartDrawCount = 1;
        // 비행 추가 (2026-12-03): hasFlying true, keyword shown on its own line like other science flyers.
        public const string SpecialEffectText = "내 턴 시작 시 드로우+1\n비행";
        public const string ScanAnimationStateName = "Scan";
        public const float ScanAnimationDurationSeconds = 0.5f;

        public static bool IsScoutDrone(OccupantState occupant) =>
            occupant != null &&
            occupant.Kind == OccupantKind.Unit &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);

        public static bool CanTriggerTurnStartDraw(OccupantState occupant) =>
            IsScoutDrone(occupant) &&
            occupant.IsAlive &&
            !occupant.EffectsSuppressed &&
            !occupant.IsSealbound;
    }
}
