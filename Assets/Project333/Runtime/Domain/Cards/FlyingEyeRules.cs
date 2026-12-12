using System;
using Project333.Runtime.Domain.Battle;

namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// 플라잉 아이 (user-confirmed 2026-12-02): Neutral Common Unit, gold 2, ATK/HP 12/12 (2026-12-03, was 10/10), melee Physical, DEF 0/0, movable,
    /// no race, Flying. Effect: at the start of my turn draw 1 card (same timing and suppression rules as ScoutDrone).
    /// Standard upgrade (cumulative ATK/HP +1/+2/+3 at Lv.1/2/3); draft and random rewards on.
    /// </summary>
    public static class FlyingEyeRules
    {
        public const string CardId = "FlyingEye";
        public const string DisplayName = "플라잉 아이";
        public const int GoldCost = 2;
        public const int BaseAttack = 12;
        public const int BaseHealth = 12;
        public const int TurnStartDrawCount = 1;
        public const string EffectText = "내 턴 시작 시 카드 1장 드로우";
        public const string SpecialEffectText = "비행";

        public static bool IsFlyingEye(OccupantState occupant) =>
            occupant != null &&
            occupant.Kind == OccupantKind.Unit &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);

        public static bool CanTriggerTurnStartDraw(OccupantState occupant) =>
            IsFlyingEye(occupant) &&
            occupant.IsAlive &&
            !occupant.EffectsSuppressed &&
            !occupant.IsSealbound;
    }
}
