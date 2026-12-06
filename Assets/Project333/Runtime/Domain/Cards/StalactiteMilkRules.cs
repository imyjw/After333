using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    public static class StalactiteMilkRules
    {
        public const string CardId = "StalactiteMilk";
        public const string DisplayName = "영약:공청석유";
        public const string EffectId = "stalactite_milk";
        public const int QiCost = 5;
        public const string EffectDescription = "선택한 유닛(마스터 제외)의 체력을 완전히 회복하고, 모든 상태이상을 해제한다.";

        public static bool IsLegalTarget(
            BattleState state,
            PlayerId casterId,
            PlayerId targetOwnerId,
            TileCoord targetCoord)
        {
            if (state == null ||
                (casterId != PlayerId.Player && casterId != PlayerId.AI) ||
                (targetOwnerId != PlayerId.Player && targetOwnerId != PlayerId.AI))
            {
                return false;
            }

            var board = state.GetBoard(targetOwnerId);
            if (!board.IsInside(targetCoord))
            {
                return false;
            }

            var target = board.GetOccupant(targetCoord);
            return target != null &&
                   target.IsAlive &&
                   target.Kind == OccupantKind.Unit &&
                   !target.IsSealbound &&
                   (casterId == targetOwnerId || !target.IsHiding);
        }
    }
}
