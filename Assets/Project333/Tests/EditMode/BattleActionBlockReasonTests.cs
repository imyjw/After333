using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261218-04: refused battle actions show why instead of failing silently.
    public sealed class BattleActionBlockReasonTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _created) if (item != null) Object.DestroyImmediate(item);
            _created.Clear();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
        }

        [Test]
        public void OccupantReason_NamesTheBlockingStateFirst()
        {
            var frozen = Unit(canMove: true);
            frozen.ApplyFreeze(2);
            frozen.ApplyStun(2);
            Assert.That(BattleActionBlockReasons.DescribeOccupant(frozen), Is.EqualTo("빙결 상태라 행동할 수 없습니다."));

            var drained = Unit(canMove: true);
            drained.IsDrained = true;
            Assert.That(BattleActionBlockReasons.DescribeOccupant(drained), Is.EqualTo("방전 상태라 행동할 수 없습니다."));

            var sealedUnit = Unit(canMove: true);
            sealedUnit.EnterSealbound(2);
            Assert.That(BattleActionBlockReasons.DescribeOccupant(sealedUnit), Is.EqualTo("봉인 상태라 행동할 수 없습니다."));

            var master = new UnitState("m", "master", PlayerId.Player, new TileCoord(2, 1), AttackType.Melee, 3, 333,
                true, false, 0, kind: OccupantKind.Master);
            master.StartClosedDoorTraining(3);
            Assert.That(BattleActionBlockReasons.DescribeOccupant(master), Is.EqualTo("폐관수련 중이라 행동할 수 없습니다."));
        }

        [Test]
        public void OccupantReason_ExplainsAnAttackerThatCannotAttackNow()
        {
            var stunnedGun = Building(canAttack: true);
            stunnedGun.ApplyStun(1);
            Assert.That(BattleActionBlockReasons.DescribeOccupant(stunnedGun), Is.EqualTo("스턴 상태라 행동할 수 없습니다."));

            var stunnedUnit = Unit(canMove: true);
            stunnedUnit.ApplyStun(1);
            Assert.That(BattleActionBlockReasons.DescribeOccupant(stunnedUnit), Is.EqualTo("스턴 상태라 행동할 수 없습니다."));

            var newGun = Building(canAttack: true);
            newGun.HasSummoningSickness = true;
            Assert.That(BattleActionBlockReasons.DescribeOccupant(newGun), Is.EqualTo("소환한 턴에는 공격할 수 없습니다."));

            var usedGun = Building(canAttack: true);
            usedGun.RemainingAttacksThisTurn = 0;
            Assert.That(BattleActionBlockReasons.DescribeOccupant(usedGun), Is.EqualTo("이 유닛은 이미 공격했습니다."));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(BattleActionBlockReasons.DescribeOccupant(usedGun), Is.EqualTo("This unit has already attacked."));
            Assert.That(BattleActionBlockReasons.DescribeOccupant(stunnedGun), Is.EqualTo("It is Stunned and cannot act."));
        }

        [Test]
        public void OccupantReason_StaysQuietWhenThereIsNothingToExplain()
        {
            Assert.That(BattleActionBlockReasons.DescribeOccupant(Building(canAttack: false)), Is.Null,
                "A building that never attacks has nothing to explain.");
            Assert.That(BattleActionBlockReasons.DescribeOccupant(Building(canAttack: true)), Is.Null, "It can act.");
            Assert.That(BattleActionBlockReasons.DescribeOccupant(null), Is.Null);
        }

        [Test]
        public void TappingAnOwnOccupantThatCannotAct_ShowsTheReasonOnce()
        {
            var f = Fixture();
            var gun = Building(canAttack: true);
            gun.HasSummoningSickness = true;
            f.State.PlayerBoard.Place(new TileCoord(0, 0), gun);
            var tile = Tile(PlayerId.Player, 0, 0);

            Tap(f.Input, tile);
            Assert.That(f.Bootstrapper.LastInteractionStatus, Is.EqualTo("소환한 턴에는 공격할 수 없습니다."));

            f.Bootstrapper.ShowCommandErrorToast("다른 안내");
            Tap(f.Input, tile);
            Assert.That(f.Bootstrapper.LastInteractionStatus, Is.EqualTo("다른 안내"),
                "The same reason is not shown again right away.");
        }

        [Test]
        public void TappingWhileInputIsLocked_SaysWhy()
        {
            var f = Fixture();
            f.State.PlayerBoard.Place(new TileCoord(0, 0), Unit(canMove: true));
            var tile = Tile(PlayerId.Player, 0, 0);
            Set(f.Bootstrapper, "_isBusy", true);

            Tap(f.Input, tile);
            Assert.That(f.Bootstrapper.LastInteractionStatus, Is.EqualTo("연출이 끝난 뒤 행동할 수 있습니다."));

            f.State.SetActivePlayer(PlayerId.AI);
            Tap(f.Input, tile);
            Assert.That(f.Bootstrapper.LastInteractionStatus, Is.EqualTo("자신의 턴에만 행동할 수 있습니다."));

            f.Bootstrapper.ShowCommandErrorToast("다른 안내");
            Tap(f.Input, Tile(PlayerId.Player, 1, 0));
            Assert.That(f.Bootstrapper.LastInteractionStatus, Is.EqualTo("다른 안내"), "An empty tile is no action attempt.");
        }

        [Test]
        public void TutorialBattle_ShowsNoNewNotices()
        {
            var f = Fixture();
            Set(f.Bootstrapper, "_tutorialBattleEntry", true);
            Set(f.Bootstrapper, "_isBusy", true);
            f.State.PlayerBoard.Place(new TileCoord(0, 0), Unit(canMove: true));
            f.Bootstrapper.ShowCommandErrorToast("다른 안내");
            Tap(f.Input, Tile(PlayerId.Player, 0, 0));
            Assert.That(f.Bootstrapper.LastInteractionStatus, Is.EqualTo("다른 안내"));
            Assert.That(f.Bootstrapper.DescribeBlockedInput(), Is.Null);
        }

        private sealed class TestFixture
        {
            public BattleState State;
            public BattleBootstrapper Bootstrapper;
            public BattlePlayerInputController Input;
        }

        private TestFixture Fixture()
        {
            var deck = new[] { "Goblin", "Goblin", "Goblin", "Goblin", "Goblin", "Goblin" };
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.SetPhase(PhaseType.Main);
            state.SetActivePlayer(PlayerId.Player);

            var owner = Track(new GameObject("BlockReasonBootstrapper"));
            owner.SetActive(false);
            var bootstrapper = owner.AddComponent<BattleBootstrapper>();
            bootstrapper.enabled = false;
            Set(bootstrapper, "_battleGateway", new StubGateway(state));
            Set(bootstrapper, "_startOnAwake", false);
            Set(bootstrapper, "_autoRunAiTurns", false);
            Set(bootstrapper, "_sendPlayerActionsToOnlineGateway", false);

            var input = owner.AddComponent<BattlePlayerInputController>();
            input.enabled = false;
            Set(input, "_battleBootstrapper", bootstrapper);
            return new TestFixture { State = state, Bootstrapper = bootstrapper, Input = input };
        }

        private TileView Tile(PlayerId owner, int column, int row)
        {
            var tile = Track(new GameObject("Tile")).AddComponent<TileView>();
            Set(tile, "_ownerId", owner);
            Set(tile, "_column", column);
            Set(tile, "_row", row);
            return tile;
        }

        private static void Tap(BattlePlayerInputController input, TileView tile) =>
            typeof(BattlePlayerInputController).GetMethod("HandleTileClicked", Hidden).Invoke(input, new object[] { tile });

        private static UnitState Unit(bool canMove) =>
            new UnitState(Guid.NewGuid().ToString("N"), "Goblin", PlayerId.Player, new TileCoord(0, 0), AttackType.Melee,
                10, 10, canMove, false, 0);

        // Ready to act: not just summoned, attack left.
        private static BuildingState Building(bool canAttack)
        {
            var building = new BuildingState(Guid.NewGuid().ToString("N"), "AntiAircraftGun", PlayerId.Player,
                new TileCoord(0, 0), canAttack, canAttack ? 10 : 0, 30);
            building.HasSummoningSickness = false;
            building.RemainingAttacksThisTurn = building.MaxAttacksPerTurn;
            return building;
        }

        private T Track<T>(T item) where T : Object
        {
            _created.Add(item);
            return item;
        }

        private static void Set(object owner, string name, object value)
        {
            var field = owner.GetType().GetField(name, Hidden);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(owner, value);
        }

        private sealed class StubGateway : IBattleGateway
        {
            public StubGateway(BattleState state) => CurrentBattleState = state;
            public BattleState CurrentBattleState { get; }
            public BattleState StartBattle(BattleSetupRequest request) => throw new InvalidOperationException();
            public void ApplyMulligan(PlayerId playerId, IEnumerable<string> cards, IDeckShuffler shuffler) => throw new InvalidOperationException();
            public void PassMulligan(PlayerId playerId) => throw new InvalidOperationException();
            public void ResolveTurnStart() => throw new InvalidOperationException();
            public void ExecuteCommand(PlayerId actor, IBattleCommand command) => throw new InvalidOperationException();
            public void EndTurn() => throw new InvalidOperationException();
        }
    }
}
