using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    public static class AcupointSealRules
    {
        public const string CardId = "AcupointSeal";
        public const string EffectId = "acupoint_seal";
        public const int QiCost = 1;
        public const int StunTurnEnds = 2;
        public const string EffectDescription = "선택한 유닛 또는 마스터에게 2턴동안 스턴 부여";

        public static bool IsLegalTarget(BattleState state, PlayerId casterId,
            PlayerId targetOwnerId, TileCoord targetCoord)
        {
            if (state == null || (casterId != PlayerId.Player && casterId != PlayerId.AI) ||
                (targetOwnerId != PlayerId.Player && targetOwnerId != PlayerId.AI)) return false;
            var board = state.GetBoard(targetOwnerId);
            if (!board.IsInside(targetCoord)) return false;
            var target = board.GetOccupant(targetCoord);
            return target != null && target.IsAlive &&
                (target.Kind == OccupantKind.Unit || target.Kind == OccupantKind.Master) &&
                !target.IsSealbound && (casterId == targetOwnerId || !target.IsHiding);
        }
    }
}
