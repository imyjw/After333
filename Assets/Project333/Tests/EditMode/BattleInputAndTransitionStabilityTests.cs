using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // AG-20261226-05 (#33): regression tests for all 8 critical battle input and screen-transition stability scenarios.
    public sealed class BattleInputAndTransitionStabilityTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();
        private GameLanguage _savedLanguage;

        [SetUp]
        public void SetUp()
        {
            _savedLanguage = After333Localization.CurrentLanguage;
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            DeckCardPreviewOverlay.HideAll();
            TileTextView.HideAnyActiveCardPreview();
        }

        [TearDown]
        public void TearDown()
        {
            DeckCardPreviewOverlay.HideAll();
            TileTextView.HideAnyActiveCardPreview();
            foreach (var obj in _created)
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            _created.Clear();
            After333Localization.SetLanguage(_savedLanguage, persist: false);
        }

        [Test]
        public void Scenario1_CardDragDuringTurnTimeout_CancelsDragClearsSelectionAndNeverSubmitsDrop()
        {
            var rig = CreateRig(handCardIds: new[] { "Goblin" });
            rig.Hand.SetExpanded(true);
            var cardView = rig.Hand.HandCardViews[0];

            Invoke(rig.Input, "HandleHandCardDragStarted", cardView, new Vector2(960f, 120f));
            Assert.That(GetField<bool>(rig.Input, "_isDraggingCard"), Is.True);
            Assert.That(rig.Hand.IsExpanded, Is.False);

            // Turn timer expires -> server transitions active player to AI mid-drag.
            rig.State.RestoreRuntimeState(rig.State.TurnNumber + 1, PlayerId.AI, PhaseType.Main);
            Invoke(rig.Input, "RefreshHighlightsIfDirty");

            Assert.That(GetField<bool>(rig.Input, "_isDraggingCard"), Is.False,
                "Turn timeout must immediately cancel any in-flight card drag.");
            Assert.That(rig.Input.SelectedCardId, Is.Empty,
                "Dragged card selection must clear when turn times out.");
            Assert.That(rig.Hand.IsExpanded, Is.False,
                "Cancelled drag on opponent turn must not unexpectedly re-expand the player hand.");

            // Finger release arriving after timeout must be a clean no-op with zero commands.
            Invoke(rig.Input, "HandleHandCardDragEnded", cardView, new Vector2(500f, 540f));
            Assert.That(rig.Gateway.ExecutedCommands.Count, Is.Zero);
            Assert.That(rig.Gateway.EndTurnCalls, Is.Zero);
        }

        [Test]
        public void Scenario2_EndTurnDuringDeployTargetSelection_ClearsDeployModeAndHidesBanner()
        {
            var rig = CreateRig(handCardIds: new[] { AssassinRules.CardId });
            rig.State.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            var enemy = new UnitState("enemy-goblin", "Goblin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 10, true, false, 0, races: new[] { UnitRace.Goblin });
            rig.State.AIBoard.Place(enemy.Position, enemy);
            rig.Board.Present(rig.State);

            var card = rig.State.Player.Hand.Cards[0];
            var entered = (bool)Invoke(rig.Input, "TryBeginDeployTargetSelection",
                rig.State, card.CardId, card.RuntimeId, 0, PlayerId.Player, new TileCoord(1, 0));
            Assert.That(entered, Is.True);
            Assert.That(rig.Input.IsDeployTargetSelectionMode, Is.True);
            var banner = GetField<BattleTargetSelectionBannerView>(rig.Input, "_targetSelectionBanner");
            Assert.That(banner, Is.Not.Null);
            Assert.That(banner.IsVisible, Is.True);

            // Clicking End Turn while Deploy target selection is active.
            rig.Bootstrapper.EndTurn();

            Assert.That(rig.Input.IsDeployTargetSelectionMode, Is.False,
                "Ending turn must immediately exit Deploy target selection.");
            Assert.That(banner.IsVisible, Is.False,
                "Deploy target selection banner must hide when turn ends.");
            Assert.That(rig.Gateway.EndTurnCalls, Is.EqualTo(1));

            // Late click on former target tile must never submit a stale Deploy summon.
            var aiTile = rig.Board.AITileViews.Single(t => t.Coord == enemy.Position);
            Invoke(rig.Input, "HandleTileClicked", aiTile);
            Assert.That(rig.Gateway.ExecutedCommands.Count, Is.Zero);
        }

        [Test]
        public void Scenario3_RapidTapsDuringAttackAnimation_RejectsAllCommandsAndPreservesBattleTruth()
        {
            var rig = CreateRig(handCardIds: new[] { "Goblin" });
            var friendly = new UnitState("p-goblin", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin })
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var enemy = new UnitState("ai-goblin", "Goblin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            rig.State.PlayerBoard.Place(friendly.Position, friendly);
            rig.State.AIBoard.Place(enemy.Position, enemy);
            rig.Board.Present(rig.State);

            // Simulate attack presentation in progress.
            SetField(rig.Bootstrapper, "_isBusy", true);
            Assert.That(rig.Bootstrapper.IsBusy, Is.True);
            Assert.That(rig.Bootstrapper.CanPlayerEndTurn, Is.False);

            var playerTile = rig.Board.PlayerTileViews.Single(t => t.Coord == friendly.Position);
            var enemyTile = rig.Board.AITileViews.Single(t => t.Coord == enemy.Position);
            var handCard = rig.Hand.HandCardViews[0];

            for (var i = 0; i < 6; i++)
            {
                Invoke(rig.Input, "HandleTileClicked", playerTile);
                Invoke(rig.Input, "HandleTileClicked", enemyTile);
                Invoke(rig.Input, "HandleTileDragStarted", playerTile, new Vector2(400f, 500f));
                Invoke(rig.Input, "HandleHandCardDragStarted", handCard, new Vector2(960f, 120f));
                rig.Bootstrapper.EndTurn();
                Assert.That(rig.Bootstrapper.TryAttackWithPlayerOccupant(friendly.Position, enemy.Position, out _), Is.False);
                Assert.That(rig.Bootstrapper.TryMovePlayerOccupant(friendly.Position, new TileCoord(1, 0), out _), Is.False);
                Assert.That(rig.Bootstrapper.TryUsePlayerCardOnTile("Goblin", PlayerId.Player, new TileCoord(1, 0), out _), Is.False);
            }

            Assert.That(rig.Gateway.ExecutedCommands.Count, Is.Zero,
                "No gameplay command may execute while attack animation is busy.");
            Assert.That(rig.Gateway.EndTurnCalls, Is.Zero);
            Assert.That(GetField<bool>(rig.Input, "_isDraggingCard"), Is.False);
            Assert.That(GetField<bool>(rig.Input, "_isDraggingUnitAttack"), Is.False);

            // Once animation completes, input recovers normally.
            SetField(rig.Bootstrapper, "_isBusy", false);
            Assert.That(rig.Bootstrapper.CanPlayerEndTurn, Is.True);
            Assert.That(rig.Bootstrapper.TryMovePlayerOccupant(friendly.Position, new TileCoord(1, 0), out _), Is.True);
            Assert.That(rig.Gateway.ExecutedCommands.Count, Is.EqualTo(1));
        }

        [Test]
        public void Scenario4_BattleEndDuringCardDetailPreview_DismissesBothDeckAndTilePreviews()
        {
            var rig = CreateRig(handCardIds: new[] { "Goblin" });
            var friendly = new UnitState("p-goblin", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            rig.State.PlayerBoard.Place(friendly.Position, friendly);
            rig.Board.Present(rig.State);

            // Open DeckCardPreviewOverlay (hand card hold preview at sortingOrder 31000).
            var previewOwner = rig.Hand.HandCardViews[0];
            DeckCardPreviewOverlay.ShowFor(previewOwner, "Goblin", null, NoticeTheme.Font,
                definition: rig.Provider.GetRequired("Goblin"), handCard: previewOwner);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(previewOwner), Is.True);
            Assert.That(DeckCardPreviewOverlay.IsAnyVisible, Is.True);

            // Open TileTextView card preview (board occupant hold preview).
            var tileText = rig.Board.PlayerTileViews.Single(t => t.Coord == friendly.Position).GetComponent<TileTextView>();
            SetField(tileText, "_battleBootstrapper", rig.Bootstrapper);
            Assert.That(tileText.TryShowCurrentCardPreview(), Is.True);
            Assert.That(TileTextView.IsAnyCardPreviewVisible, Is.True);

            // Battle ends and outcome banner appears -> both previews must immediately dismiss.
            var bannerHost = Track(new GameObject("OutcomeBannerHost", typeof(RectTransform)));
            var banner = bannerHost.AddComponent<BattleOutcomeBannerView>();
            banner.Show("Victory");

            Assert.That(DeckCardPreviewOverlay.IsAnyVisible, Is.False,
                "Hand/deck card preview (sortingOrder 31000) must dismiss when battle ends so it never obscures the outcome banner.");
            Assert.That(TileTextView.IsAnyCardPreviewVisible, Is.False,
                "Tile card preview must dismiss when battle ends.");

            // Entering combat log review still allows opening DeckCardPreviewOverlay cleanly for log inspection.
            banner.ToggleCombatLogReview();
            DeckCardPreviewOverlay.ShowFor(previewOwner, "Goblin", null, NoticeTheme.Font,
                definition: rig.Provider.GetRequired("Goblin"));
            Assert.That(DeckCardPreviewOverlay.IsAnyVisible, Is.True);
            banner.Hide();
        }

        [Test]
        public void Scenario5_NetworkReconnect_ClearsSelectionDragDeployBannerAndBlocksCommandsUntilRecovered()
        {
            var rig = CreateRig(handCardIds: new[] { AssassinRules.CardId });
            rig.State.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            var friendly = new UnitState("p-goblin", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin })
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var enemy = new UnitState("ai-goblin", "Goblin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 10, true, false, 0, races: new[] { UnitRace.Goblin });
            rig.State.PlayerBoard.Place(friendly.Position, friendly);
            rig.State.AIBoard.Place(enemy.Position, enemy);
            rig.Board.Present(rig.State);

            var card = rig.State.Player.Hand.Cards[0];
            Assert.That((bool)Invoke(rig.Input, "TryBeginDeployTargetSelection",
                rig.State, card.CardId, card.RuntimeId, 0, PlayerId.Player, new TileCoord(1, 0)), Is.True);
            var banner = GetField<BattleTargetSelectionBannerView>(rig.Input, "_targetSelectionBanner");
            Assert.That(banner.IsVisible, Is.True);

            var previewOwner = rig.Hand.HandCardViews[0];
            DeckCardPreviewOverlay.ShowFor(previewOwner, AssassinRules.CardId, null, NoticeTheme.Font,
                definition: rig.Provider.GetRequired(AssassinRules.CardId));
            Assert.That(DeckCardPreviewOverlay.IsAnyVisible, Is.True);

            // Local connection drops -> automatic reconnect banner appears.
            rig.Bootstrapper.ShowLocalConnectionRecoveryStatus("서버에 다시 연결하는 중...");

            Assert.That(rig.Bootstrapper.IsLocalConnectionRecovering, Is.True);
            Assert.That(rig.Input.IsDeployTargetSelectionMode, Is.False, "Reconnect must reset Deploy target selection.");
            Assert.That(rig.Input.SelectedCardId, Is.Empty, "Reconnect must reset card selection.");
            Assert.That(rig.Input.HasSelectedUnit, Is.False, "Reconnect must reset unit selection.");
            Assert.That(banner.IsVisible, Is.False, "Reconnect must hide target selection banner.");
            Assert.That(DeckCardPreviewOverlay.IsAnyVisible, Is.False, "Reconnect must dismiss card previews.");
            Assert.That(rig.Bootstrapper.CanPlayerEndTurn, Is.False, "End Turn must be disabled while reconnecting.");

            // All player command entrypoints are cleanly blocked while reconnecting.
            Assert.That(rig.Bootstrapper.TryAttackWithPlayerOccupant(friendly.Position, enemy.Position, out _), Is.False);
            Assert.That(rig.Bootstrapper.TryMovePlayerOccupant(friendly.Position, new TileCoord(1, 0), out _), Is.False);
            Assert.That(rig.Bootstrapper.TryUsePlayerCardOnTile(AssassinRules.CardId, PlayerId.Player, new TileCoord(1, 0), out _), Is.False);
            Assert.That(rig.Bootstrapper.TryCastPlayerPersistentSpell("ManaCrystalPack", out _), Is.False);
            Assert.That(rig.Bootstrapper.TryActivatePlayerEffect(friendly.Position, friendly.RuntimeId, out _), Is.False);
            rig.Bootstrapper.EndTurn();
            Assert.That(rig.Gateway.ExecutedCommands.Count, Is.Zero);
            Assert.That(rig.Gateway.EndTurnCalls, Is.Zero);

            // Connection recovers -> selection stays clean and commands work again.
            rig.Bootstrapper.HideLocalConnectionRecoveryStatus();
            Assert.That(rig.Bootstrapper.IsLocalConnectionRecovering, Is.False);
            Assert.That(rig.Bootstrapper.CanPlayerEndTurn, Is.True);
            Assert.That(rig.Bootstrapper.TryMovePlayerOccupant(friendly.Position, new TileCoord(1, 0), out _), Is.True);
            Assert.That(rig.Gateway.ExecutedCommands.Count, Is.EqualTo(1));
        }

        [Test]
        public void Scenario6_DuplicateCommandsAtBattleEnd_RejectedCleanlyWithZeroExtraGatewayCalls()
        {
            var rig = CreateRig(handCardIds: new[] { "Goblin" });
            var friendly = new UnitState("p-goblin", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin })
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var enemy = new UnitState("ai-goblin", "Goblin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            rig.State.PlayerBoard.Place(friendly.Position, friendly);
            rig.State.AIBoard.Place(enemy.Position, enemy);
            rig.Board.Present(rig.State);

            // Battle ends.
            rig.State.EndBattle(PlayerId.Player);
            Assert.That(rig.State.IsEnded, Is.True);
            Assert.That(rig.Bootstrapper.CanPlayerEndTurn, Is.False);
            Assert.That(rig.Bootstrapper.CanPlayerSurrender, Is.False);

            // Duplicate commands right after battle end must all fail cleanly without touching the gateway.
            Assert.That(rig.Bootstrapper.TryAttackWithPlayerOccupant(friendly.Position, enemy.Position, out _), Is.False);
            Assert.That(rig.Bootstrapper.TryMovePlayerOccupant(friendly.Position, new TileCoord(1, 0), out _), Is.False);
            Assert.That(rig.Bootstrapper.TryUsePlayerCardOnTile("Goblin", PlayerId.Player, new TileCoord(1, 0), out _), Is.False);
            Assert.That(rig.Bootstrapper.TryCastPlayerPersistentSpell("ManaCrystalPack", out _), Is.False);
            Assert.That(rig.Bootstrapper.TryActivatePlayerEffect(friendly.Position, friendly.RuntimeId, out _), Is.False);
            Assert.That(rig.Bootstrapper.TrySurrenderPlayer(out _), Is.False);
            rig.Bootstrapper.EndTurn();

            Assert.That(rig.Gateway.ExecutedCommands.Count, Is.Zero,
                "Ended battle must never dispatch duplicate gameplay commands.");
            Assert.That(rig.Gateway.EndTurnCalls, Is.Zero);

            // RefreshHighlights also clears any lingering drag/selection state on ended battle.
            Invoke(rig.Input, "RefreshHighlightsIfDirty");
            Assert.That(rig.Input.SelectedCardId, Is.Empty);
            Assert.That(rig.Input.HasSelectedUnit, Is.False);
        }

        [Test]
        public void Scenario7_ScreenResizeDuringCardDrag_UpdatesReturnBoundsAndDoesNotStickDragState()
        {
            var rig = CreateRig(handCardIds: new[] { "Goblin", "ManaPond" });
            rig.Hand.SetExpanded(true);
            var cardView = rig.Hand.HandCardViews[0];

            var initialScreenPos = new Vector2(960f, 120f);
            Invoke(rig.Input, "HandleHandCardDragStarted", cardView, initialScreenPos);
            Assert.That(GetField<bool>(rig.Input, "_isDraggingCard"), Is.True);
            SetField(rig.Input, "_dragScreenSize", new Vector2Int(1920, 1080));

            // Simulate resolution / aspect ratio change mid-drag (1920x1080 -> 1440x1080).
            Invoke(rig.Input, "HandleScreenSizeChangedDuringDrag", 1440, 1080);

            var scaledStart = GetField<Vector2>(rig.Input, "_dragStartScreenPosition");
            Assert.That(scaledStart.x, Is.EqualTo(720f).Within(1f),
                "Drag start X must scale proportionally when screen width changes mid-drag.");
            Assert.That(scaledStart.y, Is.EqualTo(120f).Within(1f));
            Assert.That(GetField<Vector2Int>(rig.Input, "_dragScreenSize"), Is.EqualTo(new Vector2Int(1440, 1080)));
            Assert.That(GetField<bool>(rig.Input, "_isDraggingCard"), Is.True);

            // Cancelling the drag after screen resize cleans up completely without sticking.
            Invoke(rig.Input, "HandleHandCardDragCancelled", cardView);
            Assert.That(GetField<bool>(rig.Input, "_isDraggingCard"), Is.False);
            Assert.That(rig.Input.SelectedCardId, Is.Empty);
        }

        [Test]
        public void Scenario8_CombatLogReviewDuringAutoReturn_PausesCountdownAndResumesCleanly()
        {
            var bannerHost = Track(new GameObject("AutoReturnReviewHost", typeof(RectTransform)));
            var banner = bannerHost.AddComponent<BattleOutcomeBannerView>();
            banner.Show("Victory");

            var wait = new BattleOutcomeReturnWait(BattleOutcomeBannerView.AutoReturnDelaySeconds);
            Assert.That(wait.keepWaiting, Is.True);
            Assert.That(banner.DismissScreenButton.gameObject.activeSelf, Is.True);
            Assert.That(banner.TapToContinueHintText.gameObject.activeSelf, Is.True);

            // Enter combat log review mode.
            banner.ReviewCombatLogButton.onClick.Invoke();
            Assert.That(banner.IsReviewingCombatLog, Is.True);
            Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.True);
            Assert.That(banner.DismissScreenButton.gameObject.activeSelf, Is.False,
                "Full-screen dismiss must be disabled while reviewing combat log.");
            Assert.That(banner.TapToContinueHintText.gameObject.activeSelf, Is.False);

            // Simulate >120 seconds passing while reviewing -> elapsed MUST NOT advance and wait MUST keep waiting.
            SetField(wait, "_lastRealtime", Time.realtimeSinceStartup - 120f);
            Assert.That(wait.keepWaiting, Is.True,
                "Auto-return must stay paused indefinitely while player reviews the combat log.");
            Assert.That(GetField<float>(wait, "_elapsed"), Is.EqualTo(0f).Within(0.01f),
                "Elapsed auto-return timer must not accumulate during combat log review.");

            // Tapping Continue exits review and immediately completes the wait.
            banner.ReviewCombatLogButton.onClick.Invoke();
            Assert.That(banner.IsReviewingCombatLog, Is.False);
            Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.False);
            Assert.That(BattleOutcomeBannerView.HasAnyRequestedContinue, Is.True);
            Assert.That(wait.keepWaiting, Is.False,
                "Tapping Continue after review must immediately allow transition back to Draft.");

            // Edge case: disabling the banner mid-review clears global review flag so auto-return never deadlocks.
            banner.Hide();
            banner.Show("Defeat");
            var wait2 = new BattleOutcomeReturnWait(BattleOutcomeBannerView.AutoReturnDelaySeconds);
            banner.ReviewCombatLogButton.onClick.Invoke();
            Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.True);
            bannerHost.SetActive(false);
            Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.False,
                "Disabling the banner mid-review must release the global pause lock.");
            SetField(wait2, "_lastRealtime", Time.realtimeSinceStartup - 120f);
            Assert.That(wait2.keepWaiting, Is.False,
                "Once the reviewing banner is disabled, auto-return must resume instead of deadlocking.");
        }

        private sealed class StabilityRig
        {
            public GameObject Root;
            public BattleState State;
            public ICardDefinitionProvider Provider;
            public RecordingBattleGateway Gateway;
            public BattleBootstrapper Bootstrapper;
            public BoardPresenter Board;
            public HandPresenter Hand;
            public BattlePlayerInputController Input;
        }

        private StabilityRig CreateRig(string[] handCardIds)
        {
            var root = Track(new GameObject("BattleStabilityRig", typeof(RectTransform), typeof(Canvas)));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var provider = JsonCardDefinitionDatabase.FromJson(
                Resources.Load<TextAsset>("Project333/Data/cards").text).CreateProvider();
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(3, PlayerId.Player, PhaseType.Main);
            foreach (var existing in state.Player.Hand.Cards.ToArray())
                state.Player.Hand.Remove(existing.CardId, existing.RuntimeId);
            foreach (var cardId in handCardIds)
                state.Player.Hand.Add(cardId);
            state.Player.Resources.Add(new ResourceSet(5, 5, 5, 10));

            var gateway = new RecordingBattleGateway(state);
            var bootstrapper = root.AddComponent<BattleBootstrapper>();
            bootstrapper.enabled = false;
            SetField(bootstrapper, "_battleGateway", gateway);
            SetField(bootstrapper, "_cardDefinitionProvider", provider);
            SetField(bootstrapper, "_sendPlayerActionsToOnlineGateway", false);
            SetField(bootstrapper, "_autoRunAiTurns", false);
            SetField(bootstrapper, "_startOnAwake", false);

            var playerBoardRoot = new GameObject("PlayerBoardRoot", typeof(RectTransform));
            playerBoardRoot.transform.SetParent(root.transform, false);
            var aiBoardRoot = new GameObject("AIBoardRoot", typeof(RectTransform));
            aiBoardRoot.transform.SetParent(root.transform, false);
            CreateBoardTiles(playerBoardRoot.transform, PlayerId.Player);
            CreateBoardTiles(aiBoardRoot.transform, PlayerId.AI);

            var board = root.AddComponent<BoardPresenter>();
            SetField(board, "_playerBoardRoot", playerBoardRoot.transform);
            SetField(board, "_aiBoardRoot", aiBoardRoot.transform);
            SetField(board, "_useResponsiveLayout", false);
            board.RebuildTileRegistry();
            board.Present(state);

            var handRoot = new GameObject("HandRoot", typeof(RectTransform));
            handRoot.transform.SetParent(root.transform, false);
            var hand = root.AddComponent<HandPresenter>();
            SetField(hand, "_handRoot", handRoot.transform);
            hand.RebuildCardRegistry();
            hand.Present(state.Player.Hand, spellPower: 0);

            var input = root.AddComponent<BattlePlayerInputController>();
            SetField(input, "_battleBootstrapper", bootstrapper);
            SetField(input, "_boardPresenter", board);
            SetField(input, "_handPresenter", hand);
            input.RebindViews();

            return new StabilityRig
            {
                Root = root,
                State = state,
                Provider = provider,
                Gateway = gateway,
                Bootstrapper = bootstrapper,
                Board = board,
                Hand = hand,
                Input = input,
            };
        }

        private static void CreateBoardTiles(Transform parent, PlayerId owner)
        {
            for (var col = 0; col < BoardState.ColumnCount; col++)
            {
                for (var row = 0; row < BoardState.RowCount; row++)
                {
                    var tileObj = new GameObject($"{owner}_{col}_{row}", typeof(RectTransform));
                    tileObj.transform.SetParent(parent, false);
                    ((RectTransform)tileObj.transform).sizeDelta = new Vector2(120f, 120f);
                    var tileView = tileObj.AddComponent<TileView>();
                    tileView.Configure(owner, col, row);
                    var tileText = tileObj.AddComponent<TileTextView>();
                    var bgObj = new GameObject("TileBackground", typeof(RectTransform), typeof(Image));
                    bgObj.transform.SetParent(tileObj.transform, false);
                    var tmpObj = new GameObject("TileText", typeof(RectTransform), typeof(TextMeshProUGUI));
                    tmpObj.transform.SetParent(tileObj.transform, false);
                    SetField(tileText, "_tileView", tileView);
                    SetField(tileText, "_text", tmpObj.GetComponent<TMP_Text>());
                    SetField(tileText, "_showHuanShuStatusIcon", false);
                    GetField<TileView.TileChangedEvent>(tileView, "_onTileChanged").AddListener(tileText.SetTile);
                }
            }
        }

        private T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }

        private static object Invoke(object target, string method, params object[] args)
        {
            var info = target.GetType().GetMethod(method, Hidden | BindingFlags.Public);
            Assert.That(info, Is.Not.Null, $"Method {method} not found on {target.GetType().Name}.");
            return info.Invoke(target, args);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            var info = target.GetType().GetField(fieldName, Hidden | BindingFlags.Public);
            Assert.That(info, Is.Not.Null, $"Field {fieldName} not found on {target.GetType().Name}.");
            return (T)info.GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var info = target.GetType().GetField(fieldName, Hidden | BindingFlags.Public);
            Assert.That(info, Is.Not.Null, $"Field {fieldName} not found on {target.GetType().Name}.");
            info.SetValue(target, value);
        }

        private sealed class RecordingBattleGateway : IBattleGateway
        {
            public BattleState CurrentBattleState { get; }
            public readonly List<IBattleCommand> ExecutedCommands = new List<IBattleCommand>();
            public int EndTurnCalls { get; private set; }

            public RecordingBattleGateway(BattleState state) => CurrentBattleState = state;
            public BattleState StartBattle(BattleSetupRequest request) => CurrentBattleState;
            public void ApplyMulligan(PlayerId playerId, IEnumerable<string> cardIdsToReplace, IDeckShuffler deckShuffler) { }
            public void PassMulligan(PlayerId playerId) { }
            public void ResolveTurnStart() { }

            public void ExecuteCommand(PlayerId actor, IBattleCommand command)
            {
                ExecutedCommands.Add(command);
            }

            public void EndTurn()
            {
                EndTurnCalls++;
                CurrentBattleState.RestoreRuntimeState(CurrentBattleState.TurnNumber + 1, PlayerId.AI, PhaseType.Main);
            }
        }
    }
}
