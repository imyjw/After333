using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    public static class PrimordialQiRules
    {
        public const string CardId = "PrimordialQi";
        public const string DisplayName = "선천진기";
        public const string EffectId = "primordial_qi";
        public const int QiCost = 4;
        public const int MinimumTargetCurrentHp = 2;
        public const string EffectDescription = "선택한 내 인간족 유닛의 HP를 1로 만들고, 줄어든 HP만큼 공격력을 높인다.";

        public static bool IsLegalTarget(
            BattleState state,
            PlayerId casterId,
            PlayerId targetOwnerId,
            TileCoord targetCoord)
        {
            if (state == null ||
                (casterId != PlayerId.Player && casterId != PlayerId.AI) ||
                targetOwnerId != casterId)
            {
                return false;
            }

            var board = state.GetBoard(targetOwnerId);
            if (board == null || !board.IsInside(targetCoord))
            {
                return false;
            }

            var target = board.GetOccupant(targetCoord);
            return target is UnitState unit &&
                   unit.Kind == OccupantKind.Unit &&
                   unit.IsAlive &&
                   !unit.IsSealbound &&
                   unit.HasRace(UnitRace.Human) &&
                   unit.CurrentHp >= MinimumTargetCurrentHp;
        }
    }
}
