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
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261218-15 (replaces the CC-20261218-06 strip): defence that currently applies shows as shield icons
    // inside the stat bar, just left of the heart. Icons only; Drained hides them.
    public sealed class OccupantDefenseIconTests
    {
        [UnityTest]
        public IEnumerator AttackIcons_ShowRangeAndDamageTypeOnTheStatBar()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var red = new Color(.96f, .22f, .18f);
            var blue = new Color(.22f, .62f, 1f);
            var yellow = new Color(1f, .84f, .16f);
            var cases = new[]
            {
                (AttackType.Melee, DamageType.Physical, "TileSwordIcon", red),
                (AttackType.Melee, DamageType.Magic, "TileSwordIcon", blue),
                (AttackType.Melee, DamageType.Fixed, "TileSwordIcon", yellow),
                (AttackType.Ranged, DamageType.Physical, "TileBowIcon", red),
                (AttackType.Ranged, DamageType.Magic, "TileMagicStaffIcon", blue),
                (AttackType.Ranged, DamageType.Fixed, "TileBowIcon", yellow),
            };
            foreach (var (range, damage, sprite, color) in cases)
            {
                using (var f = new Fixture(0, 0, 0, range: range, damage: damage))
                {
                    f.Present();
                    yield return PlayerLoopFrames.Next();
                    var icon = Get<Image>(f.View, "_occupantStatAttackTypeImage");
                    Assert.That(icon.sprite.name, Is.EqualTo(sprite), $"{range} {damage}");
                    Assert.That(icon.color, Is.EqualTo(color), $"{range} {damage}");
                    Assert.That(icon.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                }
            }
        }

        [UnityTearDown]
        public IEnumerator ExitPlay()
        {
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator Icons_SitLeftOfTheHeart_OnlyForDefenseAboveZero_AndHideWhileDrained()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            using (var f = new Fixture(physical: 10, magic: 0, enemyPhysical: 0))
            {
                f.Present(); yield return PlayerLoopFrames.Next();
                var bar = Bar(f.View);
                var authoredWidth = Get<Vector2>(f.View, "_occupantStatBarSize").x;
                Assert.That(bar.Find("OccupantDefenseStrip"), Is.Null, "The strip above the bar is gone.");
                Assert.That(f.View.IsPhysicalDefenseIconVisible, Is.True);
                Assert.That(f.View.IsMagicDefenseIconVisible, Is.False, "Only defence above 0 shows.");
                var physical = f.View.PhysicalDefenseIconRect;
                Assert.That(physical.parent, Is.SameAs(bar), "Inside the stat bar, not above it.");
                Assert.That((physical.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True);
                Assert.That(physical.GetComponentsInChildren<TMP_Text>(true), Is.Empty, "Icons only, no numbers.");
                Assert.That(physical.GetComponent<Image>().raycastTarget, Is.False);
                AssertOrderedWithoutOverlap(f.View);

                f.Unit.IncreaseMagicDefense(5);
                f.Present(); yield return PlayerLoopFrames.Next();
                Assert.That(f.View.IsPhysicalDefenseIconVisible && f.View.IsMagicDefenseIconVisible, Is.True);
                var magic = f.View.MagicDefenseIconRect;
                Assert.That(magic.anchoredPosition.x, Is.GreaterThan(physical.anchoredPosition.x));
                Assert.That(magic.anchoredPosition.x - physical.anchoredPosition.x,
                    Is.LessThan(physical.sizeDelta.x * physical.localScale.x), "The two shields overlap to save width.");
                Assert.That(magic.GetSiblingIndex(), Is.GreaterThan(physical.GetSiblingIndex()), "Magic draws on top.");
                AssertOrderedWithoutOverlap(f.View);

                f.Unit.IsDrained = true;
                f.Present(); yield return PlayerLoopFrames.Next();
                Assert.That(f.View.IsPhysicalDefenseIconVisible || f.View.IsMagicDefenseIconVisible, Is.False,
                    "Drained: defence is 0, the shields hide (user decision).");
                Assert.That(bar.sizeDelta.x, Is.EqualTo(authoredWidth), "Without shields the bar keeps its authored width.");

                f.Unit.IsDrained = false;
                f.Present(); yield return PlayerLoopFrames.Next();
                Assert.That(f.View.IsPhysicalDefenseIconVisible && f.View.IsMagicDefenseIconVisible, Is.True);
                Assert.That(f.EnemyView.IsPhysicalDefenseIconVisible || f.EnemyView.IsMagicDefenseIconVisible, Is.False,
                    "No defence, no shield.");
                Assert.That(Bar(f.EnemyView).sizeDelta.x, Is.EqualTo(authoredWidth));
            }
        }

        [UnityTest]
        public IEnumerator Bar_GrowsALittleForTheShields_AndTheOpponentShowsThemToo()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            using (var f = new Fixture(physical: 20, magic: 20, enemyPhysical: 10, attack: 30, health: 120))
            {
                f.Present(); yield return PlayerLoopFrames.Next();
                var authoredWidth = Get<Vector2>(f.View, "_occupantStatBarSize").x;
                var growth = Get<float>(f.View, "_defenseIconMaxBarGrowth");
                var width = Bar(f.View).sizeDelta.x;
                Assert.That(width, Is.GreaterThan(authoredWidth), "Wide numbers plus two shields need a wider bar.");
                Assert.That(width, Is.LessThanOrEqualTo(authoredWidth + growth + .01f), "Growth is capped.");
                AssertOrderedWithoutOverlap(f.View);

                Assert.That(f.EnemyView.IsPhysicalDefenseIconVisible, Is.True);
                Assert.That(f.EnemyView.IsMagicDefenseIconVisible, Is.False);
                AssertOrderedWithoutOverlap(f.EnemyView);
            }
        }

        // ATK icon, ATK value, shields, heart, HP value: left to right, none covering the next, all inside the bar.
        private static void AssertOrderedWithoutOverlap(TileTextView view)
        {
            var bar = Bar(view);
            var parts = new[]
                {
                    (RectTransform)Get<Image>(view, "_occupantStatAttackTypeImage").transform,
                    Get<TMP_Text>(view, "_occupantStatAttackText").rectTransform,
                    view.IsPhysicalDefenseIconVisible ? view.PhysicalDefenseIconRect : null,
                    view.IsMagicDefenseIconVisible ? view.MagicDefenseIconRect : null,
                    (RectTransform)Get<Image>(view, "_occupantStatHeartImage").transform,
                    Get<TMP_Text>(view, "_occupantStatHpText").rectTransform,
                }
                .Where(rect => rect != null)
                .ToArray();
            var shields = parts.Where(p => p == view.PhysicalDefenseIconRect || p == view.MagicDefenseIconRect).ToArray();
            for (var i = 0; i < parts.Length; i++)
            {
                Assert.That(Left(parts[i]), Is.GreaterThanOrEqualTo(-bar.sizeDelta.x * .5f - .01f), parts[i].name + " inside the bar");
                Assert.That(Right(parts[i]), Is.LessThanOrEqualTo(bar.sizeDelta.x * .5f + .01f), parts[i].name + " inside the bar");
                if (i == 0) continue;
                // The two shields overlap on purpose; every other neighbour must not.
                if (shields.Contains(parts[i]) && shields.Contains(parts[i - 1])) continue;
                Assert.That(Left(parts[i]), Is.GreaterThanOrEqualTo(Right(parts[i - 1]) - .01f),
                    parts[i - 1].name + " must not cover " + parts[i].name);
            }
        }

        private static float Left(RectTransform rect) => rect.anchoredPosition.x - rect.sizeDelta.x * rect.localScale.x * .5f;
        private static float Right(RectTransform rect) => rect.anchoredPosition.x + rect.sizeDelta.x * rect.localScale.x * .5f;
        private static RectTransform Bar(TileTextView view) => Get<RectTransform>(view, "_occupantStatRoot");

        private sealed class Fixture : IDisposable
        {
            internal readonly BattleState State;
            internal readonly UnitState Unit;
            internal readonly BoardPresenter Board;
            internal readonly TileTextView View, EnemyView;
            private readonly GameObject _root;

            internal Fixture(int physical, int magic, int enemyPhysical, int attack = 3, int health = 50,
                AttackType range = AttackType.Melee, DamageType damage = DamageType.Physical)
            {
                var cards = Enumerable.Range(0, 33).Select(i => "test-" + i).ToArray();
                State = new BattleSetupService().CreateInitialState(new BattleSetupRequest(cards, cards, PlayerId.Player));
                State.RestoreRuntimeState(5, PlayerId.Player, PhaseType.Main);
                Unit = new UnitState("guard", "Archer", PlayerId.Player, new TileCoord(0, 0), range, attack, health,
                    true, false, 0, damageType: damage, physicalDefense: physical, magicDefense: magic) { HasSummoningSickness = false };
                State.PlayerBoard.Place(Unit.Position, Unit);
                var enemy = new UnitState("enemy", "Archer", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 3, 50,
                    true, false, 0, physicalDefense: enemyPhysical) { HasSummoningSickness = false };
                State.AIBoard.Place(enemy.Position, enemy);
                _root = new GameObject("DefenseIconFixture"); _root.SetActive(false);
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

        private static T Get<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance);

        private static void Set(object instance, string name, object value) =>
            instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    }
}
