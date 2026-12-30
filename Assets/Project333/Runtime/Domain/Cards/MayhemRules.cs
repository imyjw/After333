using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// Shared rules for 아수라장 (Mayhem, 2026-12-28):
    /// Neutral Rare targetless ScriptedSpell, Gold 4, non-upgradeable, Draft On, Rewards Off.
    /// Every eligible Unit and Master on both boards attacks a random summon (Unit, Master, or Building)
    /// once in a randomized order. Ignores summoning sickness, remaining attacks, and attack resource costs;
    /// skips CannotAttack (Stun/Freeze/Drained/Sealbound/ClosedDoorTraining) and ATK <= 0; excludes self,
    /// Sealbound, and opponent Hiding (friendly Hiding is eligible, and revealing Hiding during an earlier
    /// Mayhem attack immediately makes that unit eligible for subsequent Mayhem attackers). Attack traps do not trigger.
    /// </summary>
    public static class MayhemRules
    {
        public const string CardId = "Mayhem";
        public const string DisplayName = "아수라장";
        public const string EffectId = "mayhem";
        public const string EffectDescription = "전장의 모든 유닛들이 무작위 소환물을 공격한다.";
        public const int GoldCost = 4;

        public static bool CanParticipateAsAttacker(OccupantState occupant)
        {
            return occupant != null &&
                   occupant.IsAlive &&
                   (occupant.Kind == OccupantKind.Unit || occupant.Kind == OccupantKind.Master) &&
                   !occupant.CannotAttack &&
                   occupant.Attack > 0;
        }

        public static bool CanBeRandomTarget(OccupantState attacker, OccupantState candidate)
        {
            if (attacker == null ||
                candidate == null ||
                ReferenceEquals(attacker, candidate) ||
                !candidate.IsAlive ||
                !candidate.CanBeAffected)
            {
                return false;
            }

            if (candidate.OwnerId != attacker.OwnerId && candidate.IsHiding)
            {
                return false;
            }

            return true;
        }

        public static void CollectRandomTargets(
            BattleState battleState,
            OccupantState attacker,
            List<OccupantState> results)
        {
            if (battleState == null || attacker == null || results == null)
            {
                return;
            }

            CollectBoardTargets(battleState.PlayerBoard, attacker, results);
            CollectBoardTargets(battleState.AIBoard, attacker, results);
        }

        public static bool CanCast(BattleState battleState)
        {
            if (battleState == null || battleState.IsEnded)
            {
                return false;
            }

            var targets = new List<OccupantState>();
            foreach (var board in new[] { battleState.PlayerBoard, battleState.AIBoard })
            {
                if (board == null) continue;
                foreach (var occupant in board.EnumerateOccupants())
                {
                    if (!CanParticipateAsAttacker(occupant)) continue;
                    targets.Clear();
                    CollectRandomTargets(battleState, occupant, targets);
                    if (targets.Count > 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void CollectBoardTargets(
            BoardState board,
            OccupantState attacker,
            List<OccupantState> results)
        {
            if (board == null)
            {
                return;
            }

            foreach (var candidate in board.EnumerateOccupants())
            {
                if (CanBeRandomTarget(attacker, candidate))
                {
                    results.Add(candidate);
                }
            }
        }
    }
}
