using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    // 무형지독 (user spec 2026-11-26): Murim Unique ScriptedSpell, Qi 7,
    // immediately destroys one selected unit (excluding Master). Non-upgradeable, draft On, rewards Off.
    public static class FormlessPoisionRules
    {
        public const string CardId = "FormlessPoision";
        public const string DisplayName = "무형지독";
        public const string EffectId = "formless_poision";
        public const int QiCost = 7;
        public const string EffectDescription = "선택한 유닛(마스터 제외)을 파괴한다.";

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
