using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261218-06: defence that currently applies is shown just above the tile's stat bar; Drained hides it.
    public sealed class OccupantDefenseStripTests
    {
        [UnityTearDown]
        public IEnumerator ExitPlay()
        {
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator Strip_ShowsCurrentDefenseAboveTheBar_AndHidesWhileDrained()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            using (var f = new Fixture(physical: 10, magic: 0, enemyPhysical: 0))
            {
                f.Present(); yield return null;
                Assert.That(f.View.IsDefenseStripVisible, Is.True);
                Assert.That(f.View.DefenseStripPhysicalText, Is.EqualTo("10"));
                Assert.That(f.View.DefenseStripMagicText, Is.Empty, "Only values above 0 appear.");

                var strip = f.View.DefenseStripRect;
                var bar = (RectTransform)strip.parent;
                Assert.That(bar.name, Is.EqualTo("OccupantStatBar"));
                Assert.That(strip.anchoredPosition.y - strip.sizeDelta.y * 0.5f, Is.GreaterThanOrEqualTo(bar.sizeDelta.y * 0.5f),
                    "Sits above the stat bar without covering it.");
                Assert.That((strip.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True);

                f.Unit.IncreaseMagicDefense(5);
                f.Present(); yield return null;
                Assert.That(f.View.DefenseStripPhysicalText, Is.EqualTo("10"));
                Assert.That(f.View.DefenseStripMagicText, Is.EqualTo("5"));

                f.Unit.IsDrained = true;
                f.Present(); yield return null;
                Assert.That(f.View.IsDefenseStripVisible, Is.False, "Drained: defence is 0, the strip hides (user decision).");

                f.Unit.IsDrained = false;
                f.Present(); yield return null;
                Assert.That(f.View.IsDefenseStripVisible, Is.True);
                Assert.That(f.EnemyView.IsDefenseStripVisible, Is.False, "No defence, no strip.");
            }
        }

        [UnityTest]
        public IEnumerator Strip_ShowsForTheOpponentToo_AndStaysClearOfTheHuanShuBadge()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            using (var f = new Fixture(physical: 20, magic: 20, enemyPhysical: 10))
            {
                Set(f.View, "_showHuanShuStatusIcon", true);
                f.Unit.ApplyHuanShu();
                f.Present(); yield return null;
                Assert.That(f.EnemyView.IsDefenseStripVisible, Is.True);
                Assert.That(f.EnemyView.DefenseStripPhysicalText, Is.EqualTo("10"));

                var strip = f.View.DefenseStripRect;
                var badge = (RectTransform)strip.parent.Find("HuanShuStatusIcon");
                Assert.That(badge.gameObject.activeSelf, Is.True);
                Assert.That(strip.anchoredPosition.x + strip.sizeDelta.x * 0.5f,
                    Is.LessThanOrEqualTo(badge.anchoredPosition.x - badge.sizeDelta.x * 0.5f + 0.01f), "No overlap with the badge.");
                foreach (var text in strip.GetComponentsInChildren<TMP_Text>())
                    Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.sizeDelta.x + 0.5f), text.name);
            }
        }

        private sealed class Fixture : IDisposable
        {
            internal readonly BattleState State;
            internal readonly UnitState Unit;
            internal readonly BoardPresenter Board;
            internal readonly TileTextView View, EnemyView;
            private readonly GameObject _root;

            internal Fixture(int physical, int magic, int enemyPhysical)
            {
                var cards = Enumerable.Range(0, 33).Select(i => "test-" + i).ToArray();
                State = new BattleSetupService().CreateInitialState(new BattleSetupRequest(cards, cards, PlayerId.Player));
                State.RestoreRuntimeState(5, PlayerId.Player, PhaseType.Main);
                Unit = new UnitState("guard", "Archer", PlayerId.Player, new TileCoord(0, 0), AttackType.Melee, 3, 50,
                    true, false, 0, physicalDefense: physical, magicDefense: magic) { HasSummoningSickness = false };
                State.PlayerBoard.Place(Unit.Position, Unit);
                var enemy = new UnitState("enemy", "Archer", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 3, 50,
                    true, false, 0, physicalDefense: enemyPhysical) { HasSummoningSickness = false };
                State.AIBoard.Place(enemy.Position, enemy);
                _root = new GameObject("DefenseStripFixture"); _root.SetActive(false);
                var ownRoot = new GameObject("PlayerBoardRoot"); ownRoot.transform.SetParent(_root.transform);
                var enemyRoot = new GameObject("AIBoardRoot"); enemyRoot.transform.SetParent(_root.transform);
                View = CreateTile(ownRoot.transform, PlayerId.Player);
                EnemyView = CreateTile(enemyRoot.transform, PlayerId.AI);
                Board = _root.AddComponent<BoardPresenter>();
                Set(Board, "_playerBoardRoot", ownRoot.transform); Set(Board, "_aiBoardRoot", enemyRoot.transform);
                Set(Board, "_useResponsiveLayout", false);
                _root.SetActive(true);
            }

            private static TileTextView CreateTile(Transform parent, PlayerId owner)
            {
                var shell = new GameObject("Tile"); shell.transform.SetParent(parent);
                var tile = shell.AddComponent<TileView>(); tile.Configure(owner, 0, 0);
                var view = shell.AddComponent<TileTextView>();
                var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                canvas.transform.SetParent(shell.transform, false);
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var text = new GameObject("TileText", typeof(RectTransform), typeof(TextMeshProUGUI));
                text.transform.SetParent(canvas.transform, false);
                Set(view, "_tileView", tile); Set(view, "_text", text.GetComponent<TMP_Text>());
                Set(view, "_showHuanShuStatusIcon", false);
                var changed = (TileView.TileChangedEvent)typeof(TileView).GetField("_onTileChanged", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(tile);
                changed.AddListener(view.SetTile);
                return view;
            }

            internal void Present() => Board.Present(State);
            public void Dispose() => Object.DestroyImmediate(_root);
        }

        private static void Set(object instance, string name, object value) =>
            instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    }
}
