using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    // Grants Berserker whose baseline is the target's Current HP at cast time, not its Max HP.
    public static class KillingStarRules
    {
        public const string CardId = "KillingStar";
        public const string DisplayName = "천살성";
        public const string EffectId = "killing_star";
        public const int QiCost = 4;
        public const string EffectDescription = "선택한 유닛(마스터 제외)에게 버서커 특성을 부여한다.(기준 HP:부여 당시 HP)";
        public const string InnateBerserkerTooltip = "잃은 HP 1당 공격력이 1 증가한다.";
        public const string SpellCardBerserkerTooltip = "천살성 부여 당시 HP를 기준으로 HP 1 감소당 공격력이 1 증가한다.";

        public static string GrantedBerserkerTooltip(int baselineHp) =>
            $"천살성 부여 당시 HP {baselineHp} 기준으로 HP 1 감소당 공격력이 1 증가한다.";

        public static bool IsLegalTarget(BattleState state, PlayerId casterId,
            PlayerId targetOwnerId, TileCoord targetCoord)
        {
            if (state == null || (casterId != PlayerId.Player && casterId != PlayerId.AI) ||
                (targetOwnerId != PlayerId.Player && targetOwnerId != PlayerId.AI)) return false;
            var board = state.GetBoard(targetOwnerId);
            if (!board.IsInside(targetCoord)) return false;
            var target = board.GetOccupant(targetCoord);
            return target != null && target.IsAlive &&
                // User decision 2026-11-30: masters are not legal targets (마스터 제외).
                target.Kind == OccupantKind.Unit &&
                !target.HasBerserker && !target.IsSealbound &&
                (casterId == targetOwnerId || !target.IsHiding);
        }
    }
}
