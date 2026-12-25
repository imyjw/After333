using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Resolves the secondary tile that will actually take Piercing damage when hovering a primary attack target.
    /// Mirrors AttackService.ApplyPiercingDamageWithoutHitEffects 1:1 (including AG-20261220-09 melee vs ranged rules,
    /// Silence suppression, Hiding vulnerability, and Sealbound immunity) without leaking hidden opponent traps.
    /// </summary>
    public static class BattlePiercingPreviewResolver
    {
        public static bool TryResolveSecondaryTarget(
            BattleState battleState,
            OccupantState attacker,
            TileCoord primaryTargetCoord,
            out TileCoord secondaryCoord,
            out bool pointsRight)
        {
            secondaryCoord = default;
            pointsRight = true;

            if (battleState == null ||
                attacker == null ||
                !AttackService.CanPierceFromTargetRow(attacker, primaryTargetCoord.Row))
            {
                return false;
            }

            var defenderOwner = attacker.OwnerId == PlayerId.Player ? PlayerId.AI : PlayerId.Player;
            var defenderBoard = battleState.GetBoard(defenderOwner);
            if (defenderBoard == null)
            {
                return false;
            }

            var oppositeRow = primaryTargetCoord.Row == 0 ? 1 : 0;
            var candidateCoord = new TileCoord(primaryTargetCoord.Column, oppositeRow);
            var secondaryOccupant = defenderBoard.GetOccupant(candidateCoord);
            if (secondaryOccupant == null || !secondaryOccupant.IsAlive || secondaryOccupant.IsSealbound)
            {
                return false;
            }

            secondaryCoord = candidateCoord;
            pointsRight = ResolvePointsRight(defenderOwner, oppositeRow);
            return true;
        }

        public static bool ResolvePointsRight(PlayerId tileOwnerId, int secondaryTileRow)
        {
            // User rule 2026-12-25: attacks always travel from the attacker's side into the defender's board
            // (left -> right "»" on AI's board, even when ranged Piercing targets the rear row and passes through
            // the front row first).
            return tileOwnerId == PlayerId.AI;
        }
    }
}
