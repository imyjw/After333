using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    // Grants Flying to one own or enemy Unit (never a Master or Building) that does not already fly.
    public static class JetpackRules
    {
        public const string CardId = "Jetpack";
        public const string DisplayName = "제트팩";
        public const string EffectId = "jetpack";
        public const int PowerCost = 5;
        public const string EffectDescription = "선택한 유닛(마스터 제외)에게 비행을 부여한다.";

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
                   !target.HasFlying &&
                   !target.IsSealbound &&
                   (casterId == targetOwnerId || !target.IsHiding);
        }
    }
}
