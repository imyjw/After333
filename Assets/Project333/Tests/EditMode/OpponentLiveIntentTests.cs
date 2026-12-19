using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Online;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261219-11 (opponent intent phase 2): live intent between two people, app side.
    public sealed class OpponentLiveIntentTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        [Test]
        public void JoinDeclaresSupport_AndIntentRoundTripsWithoutTheCardWhenEmpty()
        {
            var join = OnlineBattleMessageSerializer.DeserializeEnvelope(
                OnlineBattleMessageSerializer.SerializeJoinMatch("m1", "t", new List<string>(), false, true));
            Assert.That(join.SupportsOpponentIntent, Is.True, "New apps tell the server they understand intents.");
            Assert.That(OnlineBattleMessageSerializer.DeserializeEnvelope("{\"MessageType\":\"KeepAlive\"}").SupportsOpponentIntent, Is.False,
                "An older server never announces the relay, so the app never sends it intents (CC-20261219-12).");
            Assert.That(OnlineBattleMessageSerializer.DeserializeEnvelope("{\"MessageType\":\"KeepAlive\",\"SupportsOpponentIntent\":true}").SupportsOpponentIntent, Is.True);

            var json = OnlineBattleMessageSerializer.SerializeOpponentIntent("m1", new OpponentIntentDto
            {
                Kind = OpponentIntentKind.HandAim, Revision = 7, ExpectedTurnNumber = 3, HandSlotIndex = 2,
                TargetOwnerId = PlayerId.AI, TargetCoord = new TileCoordDto { Column = 1, Row = 0 }
            });
            StringAssert.Contains("\"MessageType\":\"OpponentIntent\"", json);
            StringAssert.DoesNotContain("HandCardRuntimeId", json);
            var intent = OnlineBattleMessageSerializer.DeserializeEnvelope(json).Intent;
            Assert.That(intent.Kind, Is.EqualTo(OpponentIntentKind.HandAim));
            Assert.That(intent.Revision, Is.EqualTo(7));
            Assert.That(intent.HandSlotIndex, Is.EqualTo(2));
            Assert.That(intent.TargetCoord.Column, Is.EqualTo(1));
        }

        [Test]
        public void GatewaySendsIntentInSeatTerms_WithItsOwnRevisions()
        {
            var sender = new RecordingSender();
            var gateway = new OnlineBattleGateway("m1", "t", PlayerId.AI, sender);
            gateway.ApplyServerView(new BattleStateViewDto { MatchId = "m1", TurnNumber = 4 });
            Assert.That(gateway.TrySendOpponentIntent(OpponentIntentKind.HandAim, "hand-1", null, PlayerId.AI, new TileCoord(3, 1)), Is.True);
            Assert.That(gateway.TrySendOpponentIntent(OpponentIntentKind.UnitAim, null, new TileCoord(0, 0), PlayerId.Player, new TileCoord(2, 0)), Is.True);

            Assert.That(sender.Intents.Count, Is.EqualTo(2));
            var aim = sender.Intents[0];
            Assert.That(aim.HandCardRuntimeId, Is.EqualTo("hand-1"));
            Assert.That(aim.ExpectedTurnNumber, Is.EqualTo(4));
            Assert.That(aim.TargetOwnerId, Is.EqualTo(PlayerId.Player), "This app sits in the AI seat: its opponent's board is the Player seat.");
            Assert.That(sender.Intents[1].TargetOwnerId, Is.EqualTo(PlayerId.AI), "Its own board is the AI seat.");
            Assert.That(sender.Intents[1].SourceCoord.Column, Is.EqualTo(0));
            Assert.That(sender.Intents[1].Revision, Is.GreaterThan(aim.Revision));
            Assert.That(sender.Commands, Is.Empty, "Intents never use the command channel or its sequence.");
        }

        [UnityTest]
        public IEnumerator RelayedIntentShowsLiftArrowAndShadow_ThenClears()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            using (var f = new Fixture())
            {
                yield return PlayerLoopFrames.Next(2);
                var turn = f.Bootstrapper.CurrentBattleState.TurnNumber;

                // The opponent (Player seat; this app sits in the AI seat) selects its third hand card.
                f.Relay(new OpponentIntentDto { Kind = OpponentIntentKind.HandSelect, Revision = 1, ExpectedTurnNumber = turn, HandSlotIndex = 2 });
                Assert.That(f.Hand.LiftedSlot, Is.EqualTo(2), "That card back lifts.");
                Assert.That(f.Bootstrapper.IsLiveOpponentIntentArrowShown, Is.False);

                // It drags a targeted spell over this app's tile (1,0) (the AI seat = this app's own board).
                f.Relay(new OpponentIntentDto
                {
                    Kind = OpponentIntentKind.HandAim, Revision = 2, ExpectedTurnNumber = turn, HandSlotIndex = 2,
                    TargetOwnerId = PlayerId.AI, TargetCoord = new TileCoordDto { Column = 1, Row = 0 }
                });
                Assert.That(f.Hand.LiftedSlot, Is.EqualTo(2));
                Assert.That(f.Bootstrapper.IsLiveOpponentIntentArrowShown, Is.True, "A red arrow from the card back.");
                var arrow = f.Bootstrapper.GetComponentsInChildren<DragAttackArrowView>(true).Single();
                Assert.That(arrow.IsVisible, Is.True);

                // An older relay arriving late changes nothing.
                f.Relay(new OpponentIntentDto { Kind = OpponentIntentKind.None, Revision = 1, ExpectedTurnNumber = turn });
                Assert.That(arrow.IsVisible, Is.True);

                // It reads one of this app's summons: a shadow under it, the lift and arrow go.
                f.SetOccupant(PlayerId.Player, 2, 0, "unit-1");
                f.Relay(new OpponentIntentDto
                {
                    Kind = OpponentIntentKind.Inspect, Revision = 3, ExpectedTurnNumber = turn,
                    TargetOwnerId = PlayerId.AI, TargetCoord = new TileCoordDto { Column = 2, Row = 0 }
                });
                Assert.That(f.Bootstrapper.IsOpponentInspectShadowShown, Is.True, "A shadow under the summon being read.");
                Assert.That(f.Hand.LiftedSlot, Is.EqualTo(-1));
                Assert.That(arrow.IsVisible, Is.False);

                // An opponent action clears it.
                f.Bootstrapper.PlayOnlineBattleEventAnimations(new List<BattleEventDto>
                    { new BattleEventDto { EventType = BattleEventType.TurnEnded, SourceOwnerId = PlayerId.AI } });
                Assert.That(f.Bootstrapper.IsOpponentInspectShadowShown, Is.False);

                // A relay for an earlier turn is never shown.
                f.Relay(new OpponentIntentDto { Kind = OpponentIntentKind.HandSelect, Revision = 9, ExpectedTurnNumber = turn - 1, HandSlotIndex = 1 });
                Assert.That(f.Hand.LiftedSlot, Is.EqualTo(-1));
            }
        }

        [UnityTest]
        public IEnumerator InputStateBecomesTheLocalIntent()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            using (var f = new Fixture())
            {
                // Disabled: only its intent mapping runs here, not its input loop.
                var controllerObject = new GameObject("InputController");
                controllerObject.SetActive(false);
                controllerObject.transform.SetParent(f.Root.transform, false);
                var controller = controllerObject.AddComponent<BattlePlayerInputController>();
                controller.enabled = false;
                controllerObject.SetActive(true);
                Set(controller, "_battleBootstrapper", f.Bootstrapper);
                yield return PlayerLoopFrames.Next();
                Set(f.Connection, "_localPlayerId", PlayerId.Player);
                Assert.That(f.Bootstrapper.CurrentBattleState.ActivePlayerId, Is.EqualTo(PlayerId.Player), "Fixture: this player's turn.");

                Set(controller, "_selectedHandCardRuntimeId", "hand-1");
                Publish(controller);
                Assert.That(f.Bootstrapper.DesiredLocalIntentKind, Is.EqualTo(OpponentIntentKind.HandSelect));

                Set(controller, "_selectedHandCardRuntimeId", string.Empty);
                Set(controller, "_isDraggingUnitAttack", true);
                Set(controller, "_dragAttackSourceCoord", new TileCoord(0, 0));
                Set(controller, "_dragHoveredAttackTileView", f.Tile(PlayerId.AI, 3, 0));
                Publish(controller);
                Assert.That(f.Bootstrapper.DesiredLocalIntentKind, Is.EqualTo(OpponentIntentKind.UnitAim));
                Assert.That(f.Bootstrapper.DesiredLocalIntentTarget, Is.EqualTo(new TileCoord(3, 0)));

                Set(controller, "_isDraggingUnitAttack", false);
                Publish(controller);
                Assert.That(f.Bootstrapper.DesiredLocalIntentKind, Is.EqualTo(OpponentIntentKind.None));
            }
        }

        private static void Publish(BattlePlayerInputController controller) =>
            typeof(BattlePlayerInputController).GetMethod("PublishLiveIntent", Hidden).Invoke(controller, null);

        private static void Set(object target, string field, object value)
        {
            var info = target.GetType().GetField(field, Hidden);
            if (info == null) throw new InvalidOperationException($"{target.GetType().Name}.{field} not found.");
            info.SetValue(target, value);
        }

        private sealed class Fixture : IDisposable
        {
            internal readonly GameObject Root;
            internal readonly BattleBootstrapper Bootstrapper;
            internal readonly OnlineBattleConnectionTester Connection;
            internal readonly OpponentHandPresenter Hand;
            private readonly TileView[] _playerTiles;
            private readonly TileView[] _aiTiles;
            private readonly string _originalToken;

            internal Fixture()
            {
                // A signed-in session keeps the battle scene from bouncing to the start screen.
                _originalToken = AccountSessionState.SessionToken;
                SetSession("live-intent-fixture-no-http");
                Root = new GameObject("LiveIntentFixture", typeof(RectTransform), typeof(Canvas));
                Root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                Root.SetActive(false);
                Bootstrapper = Root.AddComponent<BattleBootstrapper>();
                Bootstrapper.enabled = false;
                Set(Bootstrapper, "_startOnAwake", false);
                Set(Bootstrapper, "_startWithDraftBeforeBattle", false);
                Set(Bootstrapper, "_autoRunAiTurns", false);
                Set(Bootstrapper, "_animateAttackSequences", false);
                Connection = Root.AddComponent<OnlineBattleConnectionTester>();
                Connection.enabled = false;
                Set(Connection, "_connectOnStart", false);
                Set(Connection, "_automaticallyReconnectDuringBattle", false);
                Set(Connection, "_battleBootstrapper", Bootstrapper);
                Set(Connection, "_joinUseServerAiOpponent", false);
                Set(Connection, "_localPlayerId", PlayerId.AI);
                Set(Connection, "_gateway", new OnlineBattleGateway("live-intent", "t", PlayerId.AI, new RecordingSender()));
                Set(Bootstrapper, "_onlineConnectionTester", Connection);
                Set(Bootstrapper, "_sendPlayerActionsToOnlineGateway", true);

                var flow = new BattleFlowController();
                flow.StartBattle(new BattleSetupRequest(Deck("P"), Deck("A"), PlayerId.Player));
                flow.PassMulligan(PlayerId.Player);
                flow.ResolveTurnStart();
                Set(Bootstrapper, "_battleFlowController", flow);
                Set(Bootstrapper, "_battleGateway", new LocalBattleGateway(flow));

                var board = Root.AddComponent<BoardPresenter>();
                board.enabled = false;
                _playerTiles = Tiles(Root.transform, PlayerId.Player);
                _aiTiles = Tiles(Root.transform, PlayerId.AI);
                Set(board, "_playerTileViews", _playerTiles);
                Set(board, "_aiTileViews", _aiTiles);

                var handObject = new GameObject("OpponentHand", typeof(RectTransform));
                handObject.transform.SetParent(Root.transform, false);
                Hand = handObject.AddComponent<OpponentHandPresenter>();
                var screen = Root.AddComponent<BattleScreenPresenter>();
                screen.enabled = false;
                Set(screen, "_boardPresenter", board);
                Set(screen, "_opponentHandPresenter", Hand);
                Set(Bootstrapper, "_battleScreenPresenter", screen);
                Root.SetActive(true);
                // Awake wires local input; set the online wiring afterwards, as a real online battle does.
                Bootstrapper.ConfigureOnlineInput(Connection, true);
                Set(Connection, "_joinUseServerAiOpponent", false);
                Set(Connection, "_localPlayerId", PlayerId.AI);
                Set(Connection, "_gateway", new OnlineBattleGateway("live-intent", "t", PlayerId.AI, new RecordingSender()));
                Set(Connection, "_battleBootstrapper", Bootstrapper);
                Set(board, "_playerTileViews", _playerTiles); // BoardPresenter.Awake collects its own tiles.
                Set(board, "_aiTileViews", _aiTiles);
                Set(screen, "_boardPresenter", board);
                Set(screen, "_opponentHandPresenter", Hand);
                Set(Bootstrapper, "_battleScreenPresenter", screen);
                Hand.PresentCount(5);
            }

            internal void Relay(OpponentIntentDto seatIntent)
            {
                var envelope = new OnlineBattleEnvelope
                {
                    MessageType = OnlineBattleMessageType.OpponentIntent, MatchId = "live-intent", Intent = seatIntent
                };
                typeof(OnlineBattleConnectionTester).GetMethod("HandleOpponentIntentEnvelope", Hidden).Invoke(Connection, new object[] { envelope });
            }

            internal TileView Tile(PlayerId owner, int column, int row) =>
                (owner == PlayerId.Player ? _playerTiles : _aiTiles).Single(tile => tile.Coord == new TileCoord(column, row));

            internal void SetOccupant(PlayerId owner, int column, int row, string runtimeId) =>
                Set(Tile(owner, column, row), "_currentOccupantRuntimeId", runtimeId);

            public void Dispose()
            {
                Object.DestroyImmediate(Root);
                SetSession(_originalToken);
            }

            private static void SetSession(string value) => typeof(AccountSessionState)
                .GetField("<SessionToken>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, value);

            private static TileView[] Tiles(Transform parent, PlayerId owner)
            {
                var tiles = new TileView[10];
                for (var index = 0; index < tiles.Length; index++)
                {
                    var column = index % 5;
                    var row = index / 5;
                    var tileObject = new GameObject($"Tile_{owner}_{column}_{row}", typeof(RectTransform));
                    tileObject.transform.SetParent(parent, false);
                    var rect = (RectTransform)tileObject.transform;
                    rect.sizeDelta = new Vector2(80f, 80f);
                    rect.position = new Vector3(100f + column * 100f, 100f + row * 100f + (owner == PlayerId.Player ? 0f : 400f), 0f);
                    var tileView = tileObject.AddComponent<TileView>();
                    tileView.Configure(owner, column, row);
                    var textView = tileObject.AddComponent<TileTextView>();
                    textView.enabled = false;
                    Set(textView, "_interactionSurfaceRoot", rect);
                    tiles[index] = tileView;
                }

                return tiles;
            }

            private static IReadOnlyList<string> Deck(string prefix) =>
                Enumerable.Range(0, 33).Select(_ => "Goblin").ToList();
        }

        private sealed class RecordingSender : IOnlineBattleMessageSender, IOnlineBattleIntentSender
        {
            internal readonly List<ClientBattleCommandMessage> Commands = new List<ClientBattleCommandMessage>();
            internal readonly List<OpponentIntentDto> Intents = new List<OpponentIntentDto>();
            public void Send(ClientBattleCommandMessage message) => Commands.Add(message);
            public void SendOpponentIntent(string matchId, OpponentIntentDto intent) => Intents.Add(intent);
        }
    }
}
