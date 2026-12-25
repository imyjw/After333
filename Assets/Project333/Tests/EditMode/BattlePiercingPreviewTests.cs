using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Presentation.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class BattlePiercingPreviewTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
                _root = null;
            }
        }

        [Test]
        public void MeleePiercing_HighlightsRearOccupantWhenHoveringFrontRow_AndNeverFrontRowWhenHoveringRearRow()
        {
            var state = CreateBattleState();
            var meleePiercer = CreateUnit("huashan-elder", "HuashanElder", PlayerId.Player, new TileCoord(2, 0), AttackType.Melee, hasPiercing: true);
            var enemyFront = CreateUnit("enemy-front", "Goblin", PlayerId.AI, new TileCoord(2, 0), AttackType.Melee);
            // Enemy Master is already placed at (2, 1) by BattleSetupService.
            var enemyRearCoord = new TileCoord(2, 1);
            state.PlayerBoard.Place(meleePiercer.Position, meleePiercer);
            state.AIBoard.Place(enemyFront.Position, enemyFront);

            // Front row target -> pierces backward into rear row Master (left -> right).
            Assert.That(
                BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, meleePiercer, enemyFront.Position, out var rearCoord, out var pointsRight),
                Is.True);
            Assert.That(rearCoord, Is.EqualTo(enemyRearCoord));
            Assert.That(pointsRight, Is.True);

            // Rear row target -> melee piercing NEVER pierces forward into front row (AG-20261220-09).
            Assert.That(
                BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, meleePiercer, enemyRearCoord, out _, out _),
                Is.False);
        }

        [Test]
        public void RangedPiercing_HighlightsOppositeRowInBothDirections()
        {
            var state = CreateBattleState();
            var rangedPiercer = CreateUnit("elf-elder", "ElfElder", PlayerId.Player, new TileCoord(1, 1), AttackType.Ranged, hasPiercing: true);
            var enemyFront = CreateUnit("enemy-front", "Goblin", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee);
            var enemyRear = CreateUnit("enemy-rear", "Goblin", PlayerId.AI, new TileCoord(1, 1), AttackType.Melee);
            state.PlayerBoard.Place(rangedPiercer.Position, rangedPiercer);
            state.AIBoard.Place(enemyFront.Position, enemyFront);
            state.AIBoard.Place(enemyRear.Position, enemyRear);

            // Front -> rear (points right).
            Assert.That(
                BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, rangedPiercer, enemyFront.Position, out var rearCoord, out var frontToRearRight),
                Is.True);
            Assert.That(rearCoord, Is.EqualTo(new TileCoord(1, 1)));
            Assert.That(frontToRearRight, Is.True);

            // Rear -> front (ranged shot still flies left -> right through front row into rear row, so "»").
            Assert.That(
                BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, rangedPiercer, enemyRear.Position, out var frontCoord, out var rearToFrontRight),
                Is.True);
            Assert.That(frontCoord, Is.EqualTo(new TileCoord(1, 0)));
            Assert.That(rearToFrontRight, Is.True);
        }

        [Test]
        public void PiercingPreview_RespectsSilenceEmptySealboundAndHidingRules()
        {
            var state = CreateBattleState();
            var piercer = CreateUnit("unicorn", "Unicorn", PlayerId.Player, new TileCoord(0, 0), AttackType.Melee, hasPiercing: true);
            var nonPiercer = CreateUnit("goblin", "Goblin", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, hasPiercing: false);
            var enemyFront = CreateUnit("enemy-front", "Goblin", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee);
            state.PlayerBoard.Place(piercer.Position, piercer);
            state.PlayerBoard.Place(nonPiercer.Position, nonPiercer);
            state.AIBoard.Place(enemyFront.Position, enemyFront);

            // Empty rear tile -> no piercing target.
            Assert.That(BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, piercer, enemyFront.Position, out _, out _), Is.False);

            // Hiding rear unit -> STILL hit by piercing, so preview MUST show.
            var hidingRear = CreateUnit("enemy-hiding", "Assassin", PlayerId.AI, new TileCoord(0, 1), AttackType.Melee, hasHiding: true);
            state.AIBoard.Place(hidingRear.Position, hidingRear);
            Assert.That(BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, piercer, enemyFront.Position, out var hidingCoord, out _), Is.True);
            Assert.That(hidingCoord, Is.EqualTo(hidingRear.Position));

            // Non-piercing attacker -> never shows.
            Assert.That(BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, nonPiercer, enemyFront.Position, out _, out _), Is.False);

            // Sealbound rear unit -> cannot be affected by piercing, so preview hides.
            hidingRear.EnterSealbound(1);
            Assert.That(BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, piercer, enemyFront.Position, out _, out _), Is.False);

            // Clear sealbound, then Silence attacker -> HasActivePiercing false, so preview hides.
            hidingRear.ResolveSealboundOwnerTurnStart();
            Assert.That(BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, piercer, enemyFront.Position, out _, out _), Is.True);
            piercer.ApplyErasure();
            Assert.That(BattlePiercingPreviewResolver.TryResolveSecondaryTarget(state, piercer, enemyFront.Position, out _, out _), Is.False);
        }

        [Test]
        public void TilePiercingPreviewOverlay_DisplaysDirectionalChevronAndHidesCleanlyOnClear()
        {
            _root = new GameObject("PiercingOverlayTestCanvas", typeof(RectTransform), typeof(Canvas));
            _root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _root.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);

            var tileGo = new GameObject("Tile_AI_2_1", typeof(RectTransform), typeof(TileView), typeof(TileTextView));
            tileGo.transform.SetParent(_root.transform, false);
            var tileRect = tileGo.GetComponent<RectTransform>();
            tileRect.sizeDelta = new Vector2(188f, 188f);

            var bgGo = new GameObject("TileBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgGo.transform.SetParent(tileGo.transform, false);
            var bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var textGo = new GameObject("TileLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(tileGo.transform, false);

            var tileView = tileGo.GetComponent<TileView>();
            tileView.Configure(PlayerId.AI, 2, 1);
            var tileTextView = tileGo.GetComponent<TileTextView>();
            typeof(TileTextView)
                .GetField("_tileView", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(tileTextView, tileView);
            typeof(TileTextView)
                .GetField("_text", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(tileTextView, textGo.GetComponent<TextMeshProUGUI>());

            var refreshMethod = typeof(TileTextView).GetMethod(
                "RefreshTileBackgroundHighlight",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(refreshMethod, Is.Not.Null);

            tileView.SetHighlight(BattleHighlightState.PiercingSecondaryTarget);
            refreshMethod.Invoke(tileTextView, null);

            var overlay = bgGo.GetComponentInChildren<TilePiercingPreviewOverlay>(true);
            Assert.That(overlay, Is.Not.Null);
            Assert.That(overlay.IsVisible, Is.True);
            Assert.That(overlay.PointsRight, Is.True);
            Assert.That(overlay.FrameImage.enabled, Is.True);
            Assert.That(overlay.FrameImage.raycastTarget, Is.False);
            Assert.That(overlay.FrameImage.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(overlay.ChevronImage.enabled, Is.True);
            Assert.That(overlay.ChevronImage.raycastTarget, Is.False);
            Assert.That(overlay.ChevronImage.rectTransform.localScale.x, Is.GreaterThan(0f));

            // Row 0 on AI board still points right ("»") because attacks travel left -> right into AI's board.
            tileView.Configure(PlayerId.AI, 2, 0);
            tileView.SetHighlight(BattleHighlightState.PiercingSecondaryTarget);
            refreshMethod.Invoke(tileTextView, null);
            Assert.That(overlay.PointsRight, Is.True);
            Assert.That(overlay.ChevronImage.rectTransform.localScale.x, Is.GreaterThan(0f));

            // Player board flips chevron to point left (attacks from AI side travel right -> left).
            tileView.Configure(PlayerId.Player, 2, 0);
            tileView.SetHighlight(BattleHighlightState.PiercingSecondaryTarget);
            refreshMethod.Invoke(tileTextView, null);
            Assert.That(overlay.PointsRight, Is.False);
            Assert.That(overlay.ChevronImage.rectTransform.localScale.x, Is.LessThan(0f));

            // Clearing highlight hides both frame and chevron immediately.
            tileView.SetHighlight(BattleHighlightState.None);
            refreshMethod.Invoke(tileTextView, null);
            Assert.That(overlay.IsVisible, Is.False);
            Assert.That(overlay.FrameImage.enabled, Is.False);
            Assert.That(overlay.ChevronImage.enabled, Is.False);
        }

        [Test]
        public void BattlePlayerInputController_HighlightsPiercingSecondaryTileDuringAttackDragHover()
        {
            _root = new GameObject("PiercingInputFixture", typeof(RectTransform), typeof(Canvas));
            var state = CreateBattleState();
            var meleePiercer = CreateUnit("huashan-elder", "HuashanElder", PlayerId.Player, new TileCoord(2, 0), AttackType.Melee, hasPiercing: true);
            var rangedPiercer = CreateUnit("elf-elder", "ElfElder", PlayerId.Player, new TileCoord(1, 1), AttackType.Ranged, hasPiercing: true);
            var enemyFront2 = CreateUnit("enemy-front-2", "Goblin", PlayerId.AI, new TileCoord(2, 0), AttackType.Melee, hasHiding: false);
            var enemyFront1 = CreateUnit("enemy-front-1", "Goblin", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee);
            var enemyRear1 = CreateUnit("enemy-rear-1", "Goblin", PlayerId.AI, new TileCoord(1, 1), AttackType.Melee);
            state.PlayerBoard.Place(meleePiercer.Position, meleePiercer);
            state.PlayerBoard.Place(rangedPiercer.Position, rangedPiercer);
            state.AIBoard.Place(enemyFront2.Position, enemyFront2);
            state.AIBoard.Place(enemyFront1.Position, enemyFront1);
            state.AIBoard.Place(enemyRear1.Position, enemyRear1);

            var board = _root.AddComponent<BoardPresenter>();
            var playerTiles = new[]
            {
                CreateTileView(_root.transform, PlayerId.Player, 2, 0),
                CreateTileView(_root.transform, PlayerId.Player, 1, 1),
            };
            var aiFront2Tile = CreateTileView(_root.transform, PlayerId.AI, 2, 0);
            var aiRear2Tile = CreateTileView(_root.transform, PlayerId.AI, 2, 1);
            var aiFront1Tile = CreateTileView(_root.transform, PlayerId.AI, 1, 0);
            var aiRear1Tile = CreateTileView(_root.transform, PlayerId.AI, 1, 1);
            var aiTiles = new[] { aiFront2Tile, aiRear2Tile, aiFront1Tile, aiRear1Tile };
            SetPrivateField(board, "_playerTileViews", playerTiles);
            SetPrivateField(board, "_aiTileViews", aiTiles);

            var bootstrapper = _root.AddComponent<BattleBootstrapper>();
            var flow = new BattleFlowController();
            typeof(BattleFlowController)
                .GetProperty("CurrentBattleState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?.SetValue(flow, state);
            SetPrivateField(bootstrapper, "_battleFlowController", flow);
            SetPrivateField(bootstrapper, "_battleGateway", new LocalBattleGateway(flow));

            var controller = _root.AddComponent<BattlePlayerInputController>();
            SetPrivateField(controller, "_battleBootstrapper", bootstrapper);
            SetPrivateField(controller, "_boardPresenter", board);

            // 1. Melee piercing hovering front row -> front = DragHoverTarget, rear = PiercingSecondaryTarget.
            SetPrivateField(controller, "_isDraggingUnitAttack", true);
            SetPrivateField(controller, "_dragAttackSourceCoord", meleePiercer.Position);
            SetPrivateField(controller, "_dragHoveredAttackTileView", aiFront2Tile);
            controller.RefreshHighlights();
            Assert.That(aiFront2Tile.HighlightState, Is.EqualTo(BattleHighlightState.DragHoverTarget));
            Assert.That(aiRear2Tile.HighlightState, Is.EqualTo(BattleHighlightState.PiercingSecondaryTarget));

            // 2. Melee piercing hovering rear row Master (front hiding) -> front MUST NOT be PiercingSecondaryTarget.
            enemyFront2.ReenterHiding();
            SetPrivateField(controller, "_dragHoveredAttackTileView", aiRear2Tile);
            controller.RefreshHighlights();
            Assert.That(aiRear2Tile.HighlightState, Is.EqualTo(BattleHighlightState.DragHoverTarget));
            Assert.That(aiFront2Tile.HighlightState, Is.Not.EqualTo(BattleHighlightState.PiercingSecondaryTarget));

            // 3. Ranged piercing hovering rear row -> rear = DragHoverTarget, front = PiercingSecondaryTarget!
            SetPrivateField(controller, "_dragAttackSourceCoord", rangedPiercer.Position);
            SetPrivateField(controller, "_dragHoveredAttackTileView", aiRear1Tile);
            controller.RefreshHighlights();
            Assert.That(aiRear1Tile.HighlightState, Is.EqualTo(BattleHighlightState.DragHoverTarget));
            Assert.That(aiFront1Tile.HighlightState, Is.EqualTo(BattleHighlightState.PiercingSecondaryTarget));
        }

        private static TileView CreateTileView(Transform parent, PlayerId ownerId, int column, int row)
        {
            var go = new GameObject($"Tile_{ownerId}_{column}_{row}", typeof(RectTransform), typeof(TileView));
            go.transform.SetParent(parent, false);
            var tv = go.GetComponent<TileView>();
            tv.Configure(ownerId, column, row);
            return tv;
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Field '{name}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static BattleState CreateBattleState()
        {
            var battleState = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(CreateDeck("P"), CreateDeck("A"), PlayerId.Player));
            new MulliganService().PassMulligan(battleState, PlayerId.Player);
            battleState.SetPhase(PhaseType.Main);
            return battleState;
        }

        private static IReadOnlyList<string> CreateDeck(string prefix)
        {
            var cards = new List<string>();
            for (var index = 0; index < 10; index++)
            {
                cards.Add($"{prefix}-{index:00}");
            }

            return cards;
        }

        private static UnitState CreateUnit(
            string runtimeId,
            string cardId,
            PlayerId ownerId,
            TileCoord coord,
            AttackType attackType,
            bool hasPiercing = false,
            bool hasHiding = false)
        {
            var unit = new UnitState(
                runtimeId,
                cardId,
                ownerId,
                coord,
                attackType,
                attack: 20,
                maxHp: 30,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0,
                hasHiding: hasHiding,
                hasPiercing: hasPiercing);
            unit.HasSummoningSickness = false;
            unit.RemainingAttacksThisTurn = 1;
            return unit;
        }
    }
}
