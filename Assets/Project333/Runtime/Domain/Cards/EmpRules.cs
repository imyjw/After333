using Project333.Runtime.Domain.Battle;

namespace Project333.Runtime.Domain.Cards
{
    public static class EmpRules
    {
        public const string CardId = "EMP";
        public const string DisplayName = "EMP";
        public const string EffectId = "emp";
        public const int PowerCost = 1;
        public const string EffectDescription = "상대 전장의 전력을 소모하는 모든 소환물들을 방전시킨다.";

        public static bool IsAffectedTarget(OccupantState occupant)
        {
            if (occupant == null ||
                !occupant.IsAlive ||
                occupant.Kind == OccupantKind.Master ||
                occupant.IsSealbound ||
                occupant.IsErasure)
            {
                return false;
            }

            return occupant switch
            {
                UnitState unit => unit.SciencePowerUpkeep > 0,
                BuildingState building => building.SciencePowerUpkeep > 0,
                _ => false,
            };
        }
    }
}
