using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // CC-20261211-05 (user decisions): the golden locate ring lasts 2 s and blinks twice; it is shared by a combat
    // log tap and the summon marker. A summon marker goes to every newly summoned non-master occupant (the
    // opponent's, the player's and effect-created ones), never for the first state, a restore, masters or moves.
    public sealed class SummonLocatePulseTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _created) if (item != null) Object.DestroyImmediate(item);
            _created.Clear();
        }

        [Test]
        public void LocatePulse_LastsTwoSecondsAndBlinksExactlyTwice()
        {
            Assert.That(TileTextView.LocatePulseDurationSeconds, Is.EqualTo(2f));
            Assert.That(TileTextView.EvaluateLocatePulseBrightness(0f), Is.EqualTo(0f).Within(.001f), "starts dark");
            Assert.That(TileTextView.EvaluateLocatePulseBrightness(.25f), Is.EqualTo(1f).Within(.001f));
            Assert.That(TileTextView.EvaluateLocatePulseBrightness(.5f), Is.EqualTo(0f).Within(.001f));
            Assert.That(TileTextView.EvaluateLocatePulseBrightness(.75f), Is.EqualTo(1f).Within(.001f));
            Assert.That(TileTextView.EvaluateLocatePulseBrightness(1f), Is.EqualTo(0f).Within(.001f), "ends dark");

            var samples = Enumerable.Range(0, 201).Select(i => TileTextView.EvaluateLocatePulseBrightness(i / 200f)).ToArray();
            var peaks = 0;
            for (var i = 1; i < samples.Length - 1; i++)
                if (samples[i] > samples[i - 1] && samples[i] >= samples[i + 1] && samples[i] > .5f) peaks++;
            Assert.That(peaks, Is.EqualTo(2));
        }

        [Test]
        public void Observer_MarksOnlyNewlySummonedNonMasterOccupants()
        {
            var deck = Enumerable.Repeat("Goblin", 6).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.AI));
            var board = CreateBoard(out var playerTiles, out var aiTiles);
            var observer = new SummonLocatePulseObserver();

            Sync(state, playerTiles, aiTiles);
            Assert.That(observer.Observe(state, board), Is.Zero, "the first state is a baseline");

            var opponentUnit = Unit("ai-goblin-1", PlayerId.AI, new TileCoord(0, 0));
            state.AIBoard.Place(opponentUnit.Position, opponentUnit);
            Sync(state, playerTiles, aiTiles);
            Assert.That(observer.Observe(state, board), Is.EqualTo(1));
            Assert.That(View(aiTiles, 0, 0).HasPendingSummonPulse, Is.True, "the opponent's summon is marked");
            Assert.That(View(aiTiles, 2, 1).HasPendingSummonPulse, Is.False, "never the master");
            Assert.That(View(playerTiles, 2, 1).HasPendingSummonPulse, Is.False);

            state.AIBoard.Move(new TileCoord(0, 0), new TileCoord(1, 0));
            Sync(state, playerTiles, aiTiles);
            Assert.That(observer.Observe(state, board), Is.Zero, "a move keeps the RuntimeId");
            Assert.That(View(aiTiles, 1, 0).HasPendingSummonPulse, Is.False);

            var mine = Unit("player-goblin-1", PlayerId.Player, new TileCoord(0, 0));
            var created = Unit("player-token-1", PlayerId.Player, new TileCoord(1, 0));
            state.PlayerBoard.Place(mine.Position, mine);
            state.PlayerBoard.Place(created.Position, created);
            Sync(state, playerTiles, aiTiles);
            Assert.That(observer.Observe(state, board), Is.Zero, "the player's own summons never ring");
            Assert.That(View(playerTiles, 0, 0).HasPendingSummonPulse, Is.False);
            Assert.That(View(playerTiles, 1, 0).HasPendingSummonPulse, Is.False);

            var first = Unit("ai-goblin-5", PlayerId.AI, new TileCoord(2, 0));
            var second = Unit("ai-token-5", PlayerId.AI, new TileCoord(0, 0));
            state.AIBoard.Place(first.Position, first);
            state.AIBoard.Place(second.Position, second);
            Sync(state, playerTiles, aiTiles);
            Assert.That(observer.Observe(state, board), Is.EqualTo(2), "several opponent summons ring together");

            observer.SuppressNextState();
            var restored = Unit("ai-goblin-2", PlayerId.AI, new TileCoord(3, 0));
            state.AIBoard.Place(restored.Position, restored);
            Sync(state, playerTiles, aiTiles);
            Assert.That(observer.Observe(state, board), Is.Zero, "a reconnect restore is a baseline");
            Assert.That(View(aiTiles, 3, 0).HasPendingSummonPulse, Is.False);

            var later = Unit("ai-goblin-3", PlayerId.AI, new TileCoord(4, 0));
            state.AIBoard.Place(later.Position, later);
            Sync(state, playerTiles, aiTiles);
            Assert.That(observer.Observe(state, board), Is.EqualTo(1), "summons after the restore ring again");

            observer.Reset();
            var afterReset = Unit("ai-goblin-4", PlayerId.AI, new TileCoord(0, 1));
            state.AIBoard.Place(afterReset.Position, afterReset);
            Sync(state, playerTiles, aiTiles);
            Assert.That(observer.Observe(state, board), Is.Zero, "a practice reset starts a new baseline");
        }

        [Test]
        public void PendingSummonPulse_IsDroppedWhenTheOccupantLeavesBeforeItIsDrawn()
        {
            var root = new GameObject("PendingSummonPulseTile");
            root.SetActive(false);
            _created.Add(root);
            var tile = root.AddComponent<TileView>();
            tile.Configure(PlayerId.AI, 0, 0);
            var view = root.AddComponent<TileTextView>();
            Set(view, "_tileView", tile);
            var unit = Unit("dies-on-arrival", PlayerId.AI, new TileCoord(0, 0));
            tile.Present(unit);

            view.QueueSummonLocatePulse(unit.RuntimeId);
            Assert.That(view.HasPendingSummonPulse, Is.True, "waits until the occupant is drawn");
            Assert.That(view.IsCombatLogLocatePulseActive, Is.False);

            tile.Present(null); // e.g. killed by a trap the moment it arrived
            typeof(TileTextView).GetMethod("TryPlayPendingSummonPulse", Hidden).Invoke(view, null); // what Refresh() runs
            Assert.That(view.HasPendingSummonPulse, Is.False, "an occupant that left before being drawn gets no ring");
            Assert.That(view.IsCombatLogLocatePulseActive, Is.False);
        }

        private BoardPresenter CreateBoard(out TileView[] playerTiles, out TileView[] aiTiles)
        {
            var host = new GameObject("SummonPulseBoard");
            host.SetActive(false);
            _created.Add(host);
            var board = host.AddComponent<BoardPresenter>();
            playerTiles = CreateTiles(host.transform, PlayerId.Player);
            aiTiles = CreateTiles(host.transform, PlayerId.AI);
            Set(board, "_playerTileViews", playerTiles);
            Set(board, "_aiTileViews", aiTiles);
            return board;
        }

        private static TileView[] CreateTiles(Transform parent, PlayerId owner)
        {
            var tiles = new TileView[10];
            for (var index = 0; index < tiles.Length; index++)
            {
                var go = new GameObject($"{owner}Tile{index}");
                go.SetActive(false);
                go.transform.SetParent(parent, false);
                var tile = go.AddComponent<TileView>();
                tile.Configure(owner, index % 5, index / 5);
                var view = go.AddComponent<TileTextView>();
                Set(view, "_tileView", tile);
                tiles[index] = tile;
            }

            return tiles;
        }

        private static void Sync(BattleState state, TileView[] playerTiles, TileView[] aiTiles)
        {
            foreach (var tile in playerTiles) tile.Present(state.PlayerBoard.GetOccupant(tile.Coord));
            foreach (var tile in aiTiles) tile.Present(state.AIBoard.GetOccupant(tile.Coord));
        }

        private static TileTextView View(TileView[] tiles, int column, int row) =>
            tiles.Single(tile => tile.Coord.Equals(new TileCoord(column, row))).GetComponent<TileTextView>();

        private static UnitState Unit(string runtimeId, PlayerId owner, TileCoord coord) =>
            new UnitState(runtimeId, "Goblin", owner, coord, AttackType.Melee, 3, 10, true, false, 0);

        private static void Set(object instance, string name, object value) =>
            instance.GetType().GetField(name, Hidden).SetValue(instance, value);
    }
}
