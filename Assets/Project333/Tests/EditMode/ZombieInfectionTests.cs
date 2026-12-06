using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    // 좀비 감염, user-confirmed 2026-11-22 (see ZombieRules).
    public sealed class ZombieInfectionTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";

        [Test]
        public void ZombieCard_CostsThreeManaWithInfectionTextAndNoLegacy()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            Assert.That(CardDatabaseValidator.Validate(database).Errors, Is.Empty);
            var record = database.Cards.Single(card => card.Id == ZombieRules.CardId);
            Assert.That(record.EffectText, Is.EqualTo(ZombieRules.EffectText));
            Assert.That(record.SpecialEffectText, Is.Empty);
            var shared = (UnitCardDefinition)database.CreateProvider().GetRequired(ZombieRules.CardId);
            Assert.That(shared.Cost.Mana, Is.EqualTo(3));
            Assert.That(shared.HasLegacy, Is.False);
            Assert.That(LegacyRules.HasLegacy(ZombieRules.CardId), Is.False);

            var native = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/Cards/Zombie.asset");
            Assert.That(native, Is.Not.Null);
            Assert.That(native.EffectText, Is.EqualTo(ZombieRules.EffectText));
            Assert.That(native.ToDefinition().Cost.Mana, Is.EqualTo(3));
        }

        [Test]
        public void ZombieAttackKill_InfectsVictimEvenWhenZombieDiesInTheExchange()
        {
            var state = CreateBattleState();
            var zombie = Zombie(state, PlayerId.Player, new TileCoord(0, 0));
            var victim = Unit(state, "Goblin", PlayerId.AI, new TileCoord(0, 0), attack: 10, hp: 20);

            new AttackService().Attack(state, PlayerId.Player, zombie.Position, victim.Position);

            Assert.That(state.AIBoard.GetOccupant(new TileCoord(0, 0)), Is.Null, "victim left the enemy board");
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(0, 0)), Is.Null, "the attacking Zombie died to the counter");
            // (0,0) was still held by the dying Zombie at the moment of infection.
            AssertInfectedZombie(state, PlayerId.Player, new TileCoord(0, 1), victim.RuntimeId);
        }

        [Test]
        public void ZombieCounterattackKill_InfectsTheAttacker()
        {
            var state = CreateBattleState();
            var zombie = Zombie(state, PlayerId.Player, new TileCoord(1, 0));
            var attacker = Unit(state, "Goblin", PlayerId.AI, new TileCoord(1, 0), attack: 5, hp: 20);
            state.RestoreRuntimeState(state.TurnNumber + 1, PlayerId.AI, PhaseType.Main);

            new AttackService().Attack(state, PlayerId.AI, attacker.Position, zombie.Position);

            Assert.That(state.AIBoard.GetOccupant(new TileCoord(1, 0)), Is.Null);
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(1, 0)), Is.Null, "the defending Zombie died too");
            AssertInfectedZombie(state, PlayerId.Player, new TileCoord(0, 0), attacker.RuntimeId);
        }

        [Test]
        public void InfectedVictim_DoesNotReviveWithReviveOrPhoenix()
        {
            var state = CreateBattleState();
            var zombie = Zombie(state, PlayerId.Player, new TileCoord(0, 0));
            var skeleton = Unit(state, "Skeleton", PlayerId.AI, new TileCoord(0, 0), attack: 0, hp: 10);
            new AttackService().Attack(state, PlayerId.Player, zombie.Position, skeleton.Position);
            Assert.That(skeleton.ReviveUsed, Is.False);
            Assert.That(state.AIBoard.GetOccupant(new TileCoord(0, 0)), Is.Null, "소생 must not trigger");
            AssertInfectedZombie(state, PlayerId.Player, new TileCoord(0, 1), skeleton.RuntimeId);

            var second = CreateBattleState();
            var zombieTwo = Zombie(second, PlayerId.Player, new TileCoord(0, 0));
            var phoenix = new UnitState("phoenix", PhoenixRules.CardId, PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 30, 20, true, false, 0, damageType: DamageType.Magic, hasFlying: true);
            phoenix.CurrentHp = 5;
            second.AIBoard.Place(phoenix.Position, phoenix);
            new AttackService().Attack(second, PlayerId.Player, zombieTwo.Position, phoenix.Position);
            Assert.That(phoenix.LastPhoenixRevivalTurnNumber, Is.EqualTo(-1));
            Assert.That(second.AIBoard.GetOccupant(new TileCoord(0, 0)), Is.Null, "Phoenix must not revive");
            AssertInfectedZombie(second, PlayerId.Player, new TileCoord(0, 1), phoenix.RuntimeId);
        }

        [Test]
        public void FullBoard_FizzlesAndVictimDiesNormally()
        {
            var state = CreateBattleState();
            var zombie = Zombie(state, PlayerId.Player, new TileCoord(0, 0));
            foreach (var coord in ZombieRules.InfectionSpawnOrder)
            {
                if (state.PlayerBoard.GetOccupant(coord) == null)
                    Unit(state, "Goblin", PlayerId.Player, coord, attack: 1, hp: 50);
            }
            var skeleton = Unit(state, "Skeleton", PlayerId.AI, new TileCoord(0, 0), attack: 0, hp: 10);

            new AttackService().Attack(state, PlayerId.Player, zombie.Position, skeleton.Position);

            Assert.That(skeleton.ReviveUsed, Is.True, "a normal death still uses 소생");
            Assert.That(state.AIBoard.GetOccupant(new TileCoord(0, 0)), Is.SameAs(skeleton));
            Assert.That(state.PlayerBoard.EnumerateOccupants().Count(o => o.CardId == ZombieRules.CardId), Is.EqualTo(1));
        }

        [Test]
        public void InfectedZombie_UsesFirstEmptyTileInTileOrder()
        {
            var state = CreateBattleState();
            Unit(state, "Goblin", PlayerId.Player, new TileCoord(0, 0), attack: 1, hp: 50);
            Unit(state, "Goblin", PlayerId.Player, new TileCoord(0, 1), attack: 1, hp: 50);
            var zombie = Zombie(state, PlayerId.Player, new TileCoord(3, 0));
            var victim = Unit(state, "Goblin", PlayerId.AI, new TileCoord(3, 0), attack: 0, hp: 20);

            new AttackService().Attack(state, PlayerId.Player, zombie.Position, victim.Position);

            Assert.That(zombie.IsAlive, Is.True, "no counter damage");
            AssertInfectedZombie(state, PlayerId.Player, new TileCoord(1, 0), victim.RuntimeId);
        }

        [Test]
        public void SuppressedZombie_MastersAndBuildings_AreNotInfected()
        {
            var state = CreateBattleState();
            var drained = Zombie(state, PlayerId.Player, new TileCoord(0, 0));
            drained.ApplyErasure(); // 망각 suppresses the infection like other card effects.
            var victim = Unit(state, "Goblin", PlayerId.AI, new TileCoord(0, 0), attack: 0, hp: 10);
            new AttackService().Attack(state, PlayerId.Player, drained.Position, victim.Position);
            Assert.That(state.PlayerBoard.EnumerateOccupants().Count(o => o.CardId == ZombieRules.CardId), Is.EqualTo(1));

            var building = new BuildingState("wall", "Goblin", PlayerId.AI, new TileCoord(4, 0), false, 0, 10);
            state.AIBoard.Place(building.Position, building);
            Assert.That(ZombieInfectionService.TryInfect(state, PlayerId.Player, building), Is.False);
            state.AI.Master.CurrentHp = 0;
            Assert.That(ZombieInfectionService.TryInfect(state, PlayerId.Player, state.AI.Master), Is.False);
        }

        private static void AssertInfectedZombie(BattleState state, PlayerId owner, TileCoord coord, string victimRuntimeId)
        {
            var infected = state.GetBoard(owner).GetOccupant(coord);
            Assert.That(infected, Is.Not.Null, "infected Zombie at " + coord);
            Assert.That(infected.CardId, Is.EqualTo(ZombieRules.CardId));
            Assert.That(infected.Kind, Is.EqualTo(OccupantKind.Unit));
            Assert.That(infected.OwnerId, Is.EqualTo(owner));
            Assert.That(infected.Attack, Is.EqualTo(20));
            Assert.That(infected.MaxHp, Is.EqualTo(1));
            Assert.That(infected.CurrentHp, Is.EqualTo(1));
            Assert.That(infected.HasSummoningSickness, Is.True, "cannot attack on the turn it appears");
            Assert.That(infected.CanMove, Is.True);
            Assert.That(infected.RuntimeId, Is.Not.EqualTo(victimRuntimeId));
            Assert.That(ZombieRules.CanInfect(infected), Is.True, "an infected Zombie also infects");
            Assert.That(UnitRaceCollection.Contains(((UnitState)infected).Races, UnitRace.Undead), Is.True);
        }

        private static UnitState Zombie(BattleState state, PlayerId owner, TileCoord coord) =>
            Unit(state, ZombieRules.CardId, owner, coord, attack: 20, hp: 1);

        private static UnitState Unit(BattleState state, string cardId, PlayerId owner, TileCoord coord, int attack, int hp)
        {
            var unit = new UnitState(cardId + "-" + owner + "-" + coord.Column + coord.Row, cardId, owner, coord,
                AttackType.Melee, attack, hp, true, false, 0);
            unit.HasSummoningSickness = false;
            state.GetBoard(owner).Place(coord, unit);
            return unit;
        }

        private static BattleState CreateBattleState()
        {
            var deck = new List<string>();
            for (var index = 0; index < 10; index++) deck.Add("deck-" + index);
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.SetPhase(PhaseType.Main);
            return state;
        }
    }
}
