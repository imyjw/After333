using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;

namespace Project333.Tests.EditMode
{
    // User decisions 2026-11-30: 흡혈 heals for damage dealt to units and masters (own-side ones hit
    // through 환술 included). Damage to buildings gives no healing.
    public sealed class LifeStealTargetTests
    {
        [Test]
        public void AttackingEnemyBuilding_DoesNotHeal()
        {
            var state = State();
            var vampire = Vampire(state);
            var building = new BuildingState("pond", "ManaPond", PlayerId.AI, new TileCoord(0, 0), false, 0, 100);
            state.AIBoard.Place(building.Position, building);

            Attack(state, vampire, building.Position);

            Assert.That(building.CurrentHp, Is.EqualTo(80), "The building still takes the full hit.");
            Assert.That(vampire.CurrentHp, Is.EqualTo(10));
            Assert.That(state.ValuePopupEvents.Any(e => e.Cause == BattleValueChangeCause.LifeSteal), Is.False);
        }

        [Test]
        public void AttackingEnemyUnit_Heals()
        {
            var state = State();
            var vampire = Vampire(state);
            var enemy = new UnitState("enemy", "enemy", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 0, 100,
                true, false, 0);
            state.AIBoard.Place(enemy.Position, enemy);

            Attack(state, vampire, enemy.Position);

            Assert.That(vampire.CurrentHp, Is.EqualTo(30));
        }

        [Test]
        public void AttackingEnemyMaster_Heals()
        {
            var state = State();
            var vampire = Vampire(state);
            Attack(state, vampire, state.AI.Master.Position);

            Assert.That(vampire.CurrentHp, Is.EqualTo(30));
        }

        [Test]
        public void HuanShuRedirectToOwnUnit_Heals()
        {
            // Candidates: own units/master, then enemies. Pick whichever index hits the friendly unit.
            for (var pick = 0; pick < 4; pick++)
            {
                var trial = State();
                var trialVampire = Vampire(trial);
                trialVampire.ApplyHuanShu();
                var trialFriendly = new UnitState("friendly", "friendly", PlayerId.Player, new TileCoord(1, 0),
                    AttackType.Melee, 0, 100, true, false, 0);
                trial.PlayerBoard.Place(trialFriendly.Position, trialFriendly);
                try
                {
                    new AttackService(new TargetingService(), _ => pick)
                        .Attack(trial, PlayerId.Player, trialVampire.Position, trial.AI.Master.Position);
                }
                catch (System.InvalidOperationException)
                {
                    continue;
                }

                if (trialFriendly.CurrentHp == 80)
                {
                    Assert.That(trialVampire.CurrentHp, Is.EqualTo(30), "Hitting an ally via 환술 still heals.");
                    return;
                }
            }

            Assert.Fail("No HuanShu pick redirected the attack to the friendly unit.");
        }

        private static void Attack(BattleState state, UnitState attacker, TileCoord target)
        {
            state.ClearValuePopupEvents();
            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.Player, attacker.Position, target);
        }

        private static UnitState Vampire(BattleState state)
        {
            // Ranged so no counterattack muddies the heal amount: ATK 20, HP 50, damaged to 10.
            var vampire = new UnitState("vampire", "Vampire", PlayerId.Player, new TileCoord(0, 0), AttackType.Ranged, 20, 50,
                true, false, 0, hasLifeSteal: true);
            vampire.CurrentHp = 10;
            vampire.HasSummoningSickness = false;
            vampire.RemainingAttacksThisTurn = 1;
            state.PlayerBoard.Place(vampire.Position, vampire);
            return vampire;
        }

        private static BattleState State()
        {
            var deck = Enumerable.Range(0, 10).Select(i => "deck-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.SetPhase(PhaseType.Main);
            return state;
        }
    }
}
