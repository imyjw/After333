using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Application.Services
{
    public sealed class ScienceUpkeepService
    {
        private static readonly TileCoord[] PaymentOrder =
        {
            new TileCoord(0, 0),
            new TileCoord(0, 1),
            new TileCoord(1, 0),
            new TileCoord(1, 1),
            new TileCoord(2, 0),
            new TileCoord(2, 1),
            new TileCoord(3, 0),
            new TileCoord(3, 1),
            new TileCoord(4, 0),
            new TileCoord(4, 1),
        };

        public void ResolveUpkeep(BattleState battleState)
        {
            var activePlayer = battleState.GetPlayer(battleState.ActivePlayerId);
            var activeBoard = battleState.GetBoard(battleState.ActivePlayerId);

            foreach (var tileCoord in PaymentOrder)
            {
                var occupant = activeBoard.GetOccupant(tileCoord);
                if (occupant == null || !occupant.IsAlive || occupant.IsSealbound)
                {
                    continue;
                }

                // Master equipped weapon Power Upkeep (user decision 2026-12-21):
                // Evaluated even if Master is silenced (Silence does not remove equipped weapons);
                // exempt when adjacent to PowerSatellite; unpaid breaks the weapon without draining Master.
                if (occupant.Kind == OccupantKind.Master &&
                    occupant.HasEquippedWeapon &&
                    occupant.EquippedWeaponSciencePowerUpkeep > 0)
                {
                    if (!PowerSatelliteRules.IsUpkeepExempt(activeBoard, occupant))
                    {
                        var weaponUpkeep = new ResourceSet(mana: 0, qi: 0, power: occupant.EquippedWeaponSciencePowerUpkeep, gold: 0);
                        if (activePlayer.Resources.CanAfford(weaponUpkeep))
                        {
                            var resourcesBeforeWeaponPayment = activePlayer.Resources.Clone();
                            activePlayer.Resources.Spend(weaponUpkeep);
                            battleState.RecordResourceChange(new BattleResourceChangeEvent(
                                activePlayer.Id,
                                occupant.EquippedWeaponCardId,
                                gained: new ResourceSet(),
                                spent: new ResourceSet(
                                    resourcesBeforeWeaponPayment.Mana - activePlayer.Resources.Mana,
                                    resourcesBeforeWeaponPayment.Qi - activePlayer.Resources.Qi,
                                    resourcesBeforeWeaponPayment.Power - activePlayer.Resources.Power,
                                    resourcesBeforeWeaponPayment.Gold - activePlayer.Resources.Gold)));
                        }
                        else
                        {
                            var brokenWeapon = occupant.BreakEquippedWeapon();
                            if (brokenWeapon != null)
                            {
                                battleState.RecordWeaponEvent(new BattleWeaponEvent(
                                    BattleWeaponEventKind.Broken,
                                    activePlayer.Id,
                                    brokenWeapon.CardId,
                                    occupant.Position,
                                    brokenWeapon.AttackBonus,
                                    0,
                                    brokenWeapon.MaxDurability,
                                    brokenWeapon.AttackType,
                                    brokenWeapon.DamageType,
                                    wasReplaced: false));
                            }
                        }
                    }

                    continue;
                }

                if (occupant.IsErasure)
                {
                    continue;
                }

                var upkeep = occupant switch
                {
                    UnitState unit => unit.SciencePowerUpkeep,
                    BuildingState building => building.SciencePowerUpkeep,
                    _ => 0,
                };
                if (upkeep <= 0)
                {
                    continue;
                }

                if (PowerSatelliteRules.IsUpkeepExempt(activeBoard, occupant))
                {
                    SetUpkeepState(occupant, isUnpaid: false);
                    continue;
                }

                var upkeepCost = new ResourceSet(mana: 0, qi: 0, power: upkeep, gold: 0);
                if (activePlayer.Resources.CanAfford(upkeepCost))
                {
                    var resourcesBeforePayment = activePlayer.Resources.Clone();
                    activePlayer.Resources.Spend(upkeepCost);
                    battleState.RecordResourceChange(new BattleResourceChangeEvent(
                        activePlayer.Id,
                        occupant.CardId,
                        gained: new ResourceSet(),
                        spent: new ResourceSet(
                            resourcesBeforePayment.Mana - activePlayer.Resources.Mana,
                            resourcesBeforePayment.Qi - activePlayer.Resources.Qi,
                            resourcesBeforePayment.Power - activePlayer.Resources.Power,
                            resourcesBeforePayment.Gold - activePlayer.Resources.Gold)));
                    SetUpkeepState(occupant, isUnpaid: false);
                }
                else
                {
                    SetUpkeepState(occupant, isUnpaid: true);
                }
            }
        }

        private static void SetUpkeepState(OccupantState occupant, bool isUnpaid)
        {
            occupant.IsDrained = isUnpaid;
        }
    }
}
