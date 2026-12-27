using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    // 무장 해제 (Disarm, user spec 2026-12-27): Neutral Common ScriptedSpell, Gold 2,
    // immediately destroys the opponent Master's equipped weapon. Non-upgradeable, draft On, rewards Off.
    public static class DisarmRules
    {
        public const string CardId = "Disarm";
        public const string DisplayName = "무장 해제";
        public const string EffectId = "disarm";
        public const int GoldCost = 2;
        public const string EffectDescription = "상대방의 무기를 파괴한다.";

        public static bool IsLegalTarget(
            BattleState state,
            PlayerId casterId,
            PlayerId targetOwnerId,
            TileCoord targetCoord)
        {
            if (state == null ||
                (casterId != PlayerId.Player && casterId != PlayerId.AI) ||
                (targetOwnerId != PlayerId.Player && targetOwnerId != PlayerId.AI) ||
                targetOwnerId == casterId)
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
                   target.Kind == OccupantKind.Master &&
                   target.CanBeAffected &&
                   !target.IsHiding &&
                   target.HasEquippedWeapon;
        }
    }
}
