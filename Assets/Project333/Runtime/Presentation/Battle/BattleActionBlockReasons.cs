using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation.Battle
{
    // Why the player's own occupant can neither move nor attack right now (user 2026-12-18, CC-20261218-04).
    // Display text only: the attack and move services still decide what is legal.
    public static class BattleActionBlockReasons
    {
        // Null when there is nothing to explain: the occupant can act, or it never can (a building without
        // an attack), so tapping it stays quiet.
        public static string DescribeOccupant(OccupantState occupant)
        {
            if (occupant == null || !occupant.IsAlive) return null;
            if (occupant.IsDrained) return After333Localization.T("battle.blocked_drained");
            if (occupant.IsSealbound) return After333Localization.T("battle.blocked_sealed");
            if (occupant.IsFrozen) return After333Localization.T("battle.blocked_frozen");
            if (occupant.IsInClosedDoorTraining) return After333Localization.T("battle.blocked_closed_door");
            if (occupant.IsStunned) return After333Localization.T("battle.blocked_stunned");

            var canEverAttack = occupant.MaxAttacksPerTurn > 0 &&
                (!(occupant is BuildingState building) || building.CanAttackAsBuilding);
            if (!canEverAttack) return null;
            if (occupant.HasSummoningSickness) return After333Localization.T("battle.rule_summoning_sickness");
            if (occupant.RemainingAttacksThisTurn <= 0) return After333Localization.T("battle.rule_already_attacked");
            if (occupant.Attack <= 0) return After333Localization.T("battle.rule_zero_attack");
            return null;
        }
    }
}
