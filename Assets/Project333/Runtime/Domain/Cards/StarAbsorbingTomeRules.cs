using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Domain.Cards
{
    // 비급:흡성대법, user-confirmed 2026-11-23: Murim Rare spell, no upgrade, draft On, rewards Off.
    // Grants 흡혈 (Life Steal) to one own or enemy Unit or Master that has none, until it dies.
    // Costs Qi 4 on a Unit and Qi 8 on a Master (shortfall paid with battle Gold 1:1). Non-stacking.
    public static class StarAbsorbingTomeRules
    {
        public const string CardId = "StarAbsorbingTome";
        public const string DisplayName = "비급:흡성대법";
        public const string EffectId = "star_absorbing_tome";
        public const int UnitQiCost = 4;
        public const int MasterQiCost = 8;
        public const string EffectDescription = "선택한 유닛에게 흡혈을 부여한다. 마스터에게 사용할 경우 기8을 소모한다.";

        public static ResourceSet GetCost(OccupantState target) =>
            new ResourceSet(0, target != null && target.Kind == OccupantKind.Master ? MasterQiCost : UnitQiCost, 0, 0);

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
                   (target.Kind == OccupantKind.Unit || target.Kind == OccupantKind.Master) &&
                   !target.HasLifeSteal &&
                   !target.IsSealbound &&
                   (casterId == targetOwnerId || !target.IsHiding) &&
                   state.GetPlayer(casterId).Resources.CanAfford(GetCost(target));
        }
    }
}
