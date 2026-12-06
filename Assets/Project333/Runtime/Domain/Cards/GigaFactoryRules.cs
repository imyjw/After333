using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Domain.Cards
{
    public static class GigaFactoryRules
    {
        public const string CardId = "GigaFactory";
        public const string DisplayName = "기가 팩토리";
        public const int PlayPowerCost = 3;
        public const int BaseHealth = 20;
        public const int ActivePowerCost = 1;
        public const string SpecialEffectText = "액티브: 1턴에 1번, 내 전장의 기계족 유닛을 선택한다. 전력 1을 소모하고, 선택한 유닛 카드를 얻는다.";
        public const string MissingRobotFailureMessage = "내 전장에 선택할 기계 종족 유닛이 없습니다.";
        public const string InvalidTargetMessage = "내 전장의 기계 종족 유닛을 선택해야 합니다.";

        public static ResourceSet ActiveCost => new ResourceSet(0, 0, ActivePowerCost, 0);

        public static bool IsGigaFactory(OccupantState occupant) =>
            occupant != null &&
            occupant.Kind == OccupantKind.Building &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);

        public static bool IsEligibleCopyTarget(OccupantState candidate) =>
            candidate is UnitState unit &&
            unit.IsAlive &&
            unit.CanBeAffected &&
            unit.HasRace(UnitRace.Robot);

        public static bool HasEligibleCopyTarget(BattleState state, PlayerId ownerId)
        {
            if (state == null)
            {
                return false;
            }

            var board = state.GetBoard(ownerId);
            foreach (var occupant in board.EnumerateOccupants())
            {
                if (IsEligibleCopyTarget(occupant))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
