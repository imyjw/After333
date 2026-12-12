using System;
using Project333.Runtime.Domain.Battle;

namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// 플라잉 아이즈 (user-confirmed 2026-12-02): Neutral Common Unit, gold 4, ATK/HP 35/35 (2026-12-03, was 30/30), melee Physical, DEF 0/0, movable,
    /// no race, Flying. Effect: at the start of my turn draw 2 cards (same timing and suppression rules as ScoutDrone/플라잉 아이).
    /// Standard upgrade (cumulative ATK/HP +1/+2/+3 at Lv.1/2/3); draft and random rewards on.
    /// </summary>
    public static class FlyingEyesRules
    {
        public const string CardId = "FlyingEyes";
        public const string DisplayName = "플라잉 아이즈";
        public const int GoldCost = 4;
        public const int BaseAttack = 35;
        public const int BaseHealth = 35;
        public const int TurnStartDrawCount = 2;
        public const string EffectText = "내 턴 시작 시 카드 2장 드로우";
        public const string SpecialEffectText = "비행";

        public static bool IsFlyingEyes(OccupantState occupant) =>
            occupant != null &&
            occupant.Kind == OccupantKind.Unit &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);

        public static bool CanTriggerTurnStartDraw(OccupantState occupant) =>
            IsFlyingEyes(occupant) &&
            occupant.IsAlive &&
            !occupant.EffectsSuppressed &&
            !occupant.IsSealbound;
    }
}
