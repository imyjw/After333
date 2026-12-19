using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261218-16: faint embers stay on a Firewall row between its turn-start triggers.
    public sealed class FirewallRowEmberTests
    {
        [UnityTearDown]
        public IEnumerator ExitPlay()
        {
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }

        [Test]
        public void CountAt_MatchesTheTargetFieldAndRow_AndStopsWhenTheFirewallExpires()
        {
            var f = new Fixture(createViews: false);
            Assert.That(FirewallRowEmberVfx.CountAt(f.State, f.Tile(PlayerId.AI, 0, 0)), Is.Zero);
            f.Cast(PlayerId.AI, row: 0);
            Assert.That(FirewallRowEmberVfx.CountAt(f.State, f.Tile(PlayerId.AI, 0, 0)), Is.EqualTo(1));
            Assert.That(FirewallRowEmberVfx.CountAt(f.State, f.Tile(PlayerId.AI, 1, 0)), Is.EqualTo(1), "Every tile of the row.");
            Assert.That(FirewallRowEmberVfx.CountAt(f.State, f.Tile(PlayerId.AI, 0, 1)), Is.Zero, "The other row stays clear.");
            Assert.That(FirewallRowEmberVfx.CountAt(f.State, f.Tile(PlayerId.Player, 0, 0)), Is.Zero, "The other field stays clear.");

            f.Cast(PlayerId.AI, row: 0);
            Assert.That(FirewallRowEmberVfx.CountAt(f.State, f.Tile(PlayerId.AI, 0, 0)), Is.EqualTo(2));
            f.Cast(PlayerId.Player, row: 1);
            Assert.That(FirewallRowEmberVfx.CountAt(f.State, f.Tile(PlayerId.Player, 1, 1)), Is.EqualTo(1), "Own field works too.");

            f.TurnStart(PlayerId.AI);
            Assert.That(FirewallRowEmberVfx.CountAt(f.State, f.Tile(PlayerId.AI, 0, 0)), Is.EqualTo(2), "One trigger left.");
            f.TurnStart(PlayerId.Player);
            Assert.That(FirewallRowEmberVfx.CountAt(f.State, f.Tile(PlayerId.AI, 0, 0)), Is.Zero, "Expired after its second trigger.");
            f.Dispose();
        }

        [UnityTest]
        public IEnumerator Embers_ShowUnderOccupantsOnTheRow_HideDuringTheWall_AndFadeWhenExpired()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            using (var f = new Fixture(createViews: true))
            {
                f.Cast(PlayerId.AI, row: 0);
                f.Present(); yield return PlayerLoopFrames.Next(3);
                var embers = f.Board.GetComponent<FirewallRowEmberVfx>();
                Assert.That(embers, Is.Not.Null);
                Assert.That(embers.IsShowing(f.Tile(PlayerId.AI, 0, 0)) && embers.IsShowing(f.Tile(PlayerId.AI, 1, 0)), Is.True);
                Assert.That(embers.IsShowing(f.Tile(PlayerId.AI, 0, 1)) || embers.IsShowing(f.Tile(PlayerId.Player, 0, 0)), Is.False);

                var patch = Patch(f.Tile(PlayerId.AI, 0, 0));
                var canvas = patch.GetComponent<Canvas>();
                Assert.That(canvas.overrideSorting && canvas.sortingOrder < 250, Is.True, "Under occupants (250).");
                Assert.That(patch.GetComponent<CanvasGroup>().blocksRaycasts, Is.False, "Never blocks touches.");
                var images = patch.GetComponentsInChildren<Image>(true);
                Assert.That(images.Length, Is.EqualTo(FirewallRowEmberVfx.EmbersPerTile));
                Assert.That(images.All(i => !i.raycastTarget && i.sprite != null), Is.True);
                Assert.That(images.Max(i => i.rectTransform.sizeDelta.y),
                    Is.LessThanOrEqualTo(patch.rect.height * FirewallRowEmberVfx.EmberCellHeightRatio + .01f), "Low embers only.");
                var single = images[0].color.a;
                Assert.That(single, Is.InRange(.2f, .45f), "Faint.");

                f.Cast(PlayerId.AI, row: 0);
                f.Present(); yield return PlayerLoopFrames.Next(2);
                Assert.That(images[0].color.a, Is.GreaterThan(single + .01f), "A second Firewall on the row burns a little stronger.");

                var wall = f.Board.gameObject.AddComponent<FirewallVfx>();
                SetPlaying(wall, PlayerId.AI, 0, true);
                yield return PlayerLoopFrames.Next();
                Assert.That(images.All(i => i.color.a <= 0f), Is.True, "Hidden while the full wall plays on the row.");
                SetPlaying(wall, PlayerId.AI, 0, false);
                yield return WaitUntil(() => images[0].color.a > .2f, 2f);
                Assert.That(images[0].color.a, Is.GreaterThan(.2f), "Comes back after the wall.");

                f.TurnStart(PlayerId.AI); f.TurnStart(PlayerId.Player);
                f.Present();
                yield return WaitUntil(() => !patch.gameObject.activeSelf, 2f);
                Assert.That(patch.gameObject.activeSelf, Is.False, "Expired Firewall: the embers fade out.");
                Assert.That(embers.PatchCount, Is.EqualTo(2), "Patches are pooled per tile, not recreated.");
            }
        }

        private static IEnumerator WaitUntil(Func<bool> done, float seconds)
        {
            var deadline = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < deadline) yield return PlayerLoopFrames.Next();
        }

        private static RectTransform Patch(TileView tile) =>
            tile.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "FirewallRowEmbers");

        private static void SetPlaying(FirewallVfx wall, PlayerId owner, int row, bool playing)
        {
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(FirewallVfx).GetField("_owner", hidden).SetValue(wall, owner);
            typeof(FirewallVfx).GetField("_row", hidden).SetValue(wall, row);
            typeof(FirewallVfx).GetField("_playing", hidden).SetValue(wall, playing);
            var registry = (List<FirewallVfx>)typeof(FirewallVfx).GetField("s_playing", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            if (playing) registry.Add(wall); else registry.Remove(wall);
        }

        private sealed class Fixture : IDisposable
        {
            internal readonly BattleState State;
            internal readonly BoardPresenter Board;
            private readonly SpellService _spells;
            private readonly GameObject _root;
            private readonly Dictionary<(PlayerId, int, int), TileView> _tiles = new Dictionary<(PlayerId, int, int), TileView>();

            internal Fixture(bool createViews)
            {
                var cards = Enumerable.Range(0, 33).Select(i => "test-" + i).ToArray();
                State = new BattleSetupService().CreateInitialState(new BattleSetupRequest(cards, cards, PlayerId.Player));
                State.RestoreRuntimeState(5, PlayerId.Player, PhaseType.Main);
                var firewall = new ScriptedSpellCardDefinition(FirewallRules.CardId, FirewallRules.CardId, new ResourceSet(),
                    FirewallRules.EffectId, damage: 10, damageType: DamageType.Magic, triggerCount: 2);
                _spells = new SpellService(new InMemoryCardDefinitionProvider(new CardDefinition[] { firewall }));
                _root = new GameObject("FirewallEmberFixture", typeof(RectTransform), typeof(Canvas));
                _root.SetActive(false);
                _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var ownRoot = new GameObject("PlayerBoardRoot", typeof(RectTransform)); ownRoot.transform.SetParent(_root.transform, false);
                var aiRoot = new GameObject("AIBoardRoot", typeof(RectTransform)); aiRoot.transform.SetParent(_root.transform, false);
                foreach (var (owner, parent) in new[] { (PlayerId.Player, ownRoot.transform), (PlayerId.AI, aiRoot.transform) })
                for (var index = 0; index < 4; index++)
                {
                    var column = index / BoardState.RowCount; var row = index % BoardState.RowCount;
                    var shell = new GameObject($"Tile_{column}_{row}", typeof(RectTransform));
                    shell.transform.SetParent(parent, false);
                    var tile = shell.AddComponent<TileView>(); tile.Configure(owner, column, row);
                    _tiles[(owner, column, row)] = tile;
                    if (!createViews) continue;
                    var view = shell.AddComponent<TileTextView>();
                    var text = new GameObject("TileText", typeof(RectTransform), typeof(TextMeshProUGUI));
                    text.transform.SetParent(shell.transform, false);
                    ((RectTransform)text.transform).sizeDelta = new Vector2(120f, 120f);
                    Set(view, "_tileView", tile); Set(view, "_text", text.GetComponent<TMP_Text>());
                }
                Board = _root.AddComponent<BoardPresenter>();
                Set(Board, "_playerBoardRoot", ownRoot.transform); Set(Board, "_aiBoardRoot", aiRoot.transform);
                Set(Board, "_useResponsiveLayout", false);
                _root.SetActive(true);
            }

            internal TileView Tile(PlayerId owner, int column, int row) => _tiles[(owner, column, row)];

            internal void Cast(PlayerId targetField, int row)
            {
                State.SetActivePlayer(PlayerId.Player);
                State.SetPhase(PhaseType.Main);
                State.Player.Hand.Add(FirewallRules.CardId);
                _spells.CastScriptedSpell(State, PlayerId.Player, FirewallRules.CardId, targetField, new TileCoord(0, row));
            }

            internal void TurnStart(PlayerId player)
            {
                State.StartNextTurn(player);
                new TurnStartService().ResolveTurnStart(State);
            }

            internal void Present() => Board.Present(State);
            public void Dispose() => Object.DestroyImmediate(_root);
        }

        private static void Set(object instance, string name, object value) =>
            instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    }
}
