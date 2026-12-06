using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Application.Services
{
    // 좀비 감염 (see ZombieRules). Runs after the attack exchange's damage and before the shared
    // defeated-occupant resolver, so an infected victim never reaches revival or death effects.
    public static class ZombieInfectionService
    {
        private static readonly UnitRace[] ZombieRaces = { UnitRace.Undead };

        public static void ResolveAttackInfections(
            BattleState battleState,
            OccupantState attacker,
            IEnumerable<OccupantState> affectedDefenders,
            OccupantState counterattacker)
        {
            if (battleState == null || attacker == null) return;

            // Read each Zombie's ability before any infection changes the boards.
            var attackerInfects = ZombieRules.CanInfect(attacker);
            var counterattackerInfects = counterattacker != null && ZombieRules.CanInfect(counterattacker);

            if (attackerInfects && affectedDefenders != null)
            {
                var victims = new List<OccupantState>(affectedDefenders);
                // Deterministic order when one attack kills several units (Shielder/Piercing).
                victims.Sort((left, right) => SpawnOrderIndex(left.Position).CompareTo(SpawnOrderIndex(right.Position)));
                foreach (var victim in victims)
                {
                    TryInfect(battleState, attacker.OwnerId, victim);
                }
            }

            if (counterattackerInfects)
            {
                TryInfect(battleState, counterattacker.OwnerId, attacker);
            }
        }

        /// <summary>Turns a defeated enemy unit into the infector's 20/1 Zombie. False when it fizzles.</summary>
        public static bool TryInfect(BattleState battleState, PlayerId infectorOwnerId, OccupantState victim)
        {
            if (battleState == null || victim == null ||
                victim.Kind != OccupantKind.Unit ||
                victim.OwnerId == infectorOwnerId ||
                victim.CurrentHp > 0)
            {
                return false;
            }

            var victimBoard = battleState.GetBoard(victim.OwnerId);
            if (!ReferenceEquals(victimBoard.GetOccupant(victim.Position), victim))
            {
                return false;
            }

            var infectorBoard = battleState.GetBoard(infectorOwnerId);
            TileCoord? spawnCoord = null;
            foreach (var coord in ZombieRules.InfectionSpawnOrder)
            {
                if (infectorBoard.GetOccupant(coord) == null)
                {
                    spawnCoord = coord;
                    break;
                }
            }

            // A full board fizzles the infection; the victim then dies through the normal resolver.
            if (!spawnCoord.HasValue) return false;

            // Removal is not destruction: no 유산, 소생, 불사조 or 마왕 revival for the victim.
            victimBoard.Remove(victim.Position);

            var zombie = new UnitState(
                runtimeId: $"{infectorOwnerId}-{ZombieRules.CardId}-{Guid.NewGuid():N}",
                cardId: ZombieRules.CardId,
                ownerId: infectorOwnerId,
                position: spawnCoord.Value,
                attackType: AttackType.Melee,
                attack: ZombieRules.InfectedAttack,
                maxHp: ZombieRules.InfectedHealth,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0,
                damageType: DamageType.Physical,
                races: ZombieRaces);
            new SummonService().Summon(battleState, infectorOwnerId, zombie, spawnCoord.Value);
            return true;
        }

        private static int SpawnOrderIndex(TileCoord coord)
        {
            var order = ZombieRules.InfectionSpawnOrder;
            for (var index = 0; index < order.Length; index++)
            {
                if (order[index] == coord) return index;
            }

            return order.Length;
        }
    }
}
