using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261211-03/04: in Play a battle tile never blocks on a unit's sheets. It loads the unit's BoardVisuals
    // asset in the background and draws nothing meanwhile (user decision: no stand-in card picture), then shows
    // the unit with its Animator.
    public sealed class BattleTileBoardVisualLoadingTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string CardId = "Golem";

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            CardBoardVisualLibrary.ResetForTests();
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator TileShowsCardPictureUntilUnitSheetsLoadThenAnimates()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            yield return RunTileLoad();
        }

        private static IEnumerator RunTileLoad()
        {
            CardBoardVisualLibrary.ResetForTests();
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            var expected = AssetDatabase.LoadAssetAtPath<CardBoardVisualAsset>(CardBoardVisualAsset.AssetPathFor(CardId));
            Assert.That(catalog, Is.Not.Null);
            Assert.That(expected, Is.Not.Null);
            Assert.That(expected.BoardAnimatorController, Is.Not.Null);
            Assert.That(catalog.TryGetCardAsset(CardId, out var card) && !card.HasDirectBoardVisuals, Is.True,
                "the card asset itself carries no sheets");

            var root = new GameObject("BoardVisualLoadingTile");
            root.SetActive(false);
            try
            {
                var tile = root.AddComponent<TileView>();
                tile.Configure(PlayerId.Player, 0, 0);
                tile.Present(new UnitState("golem-load-1", CardId, PlayerId.Player, new TileCoord(0, 0), AttackType.Melee, 3, 10, true, false, 0));
                var view = root.AddComponent<TileTextView>();
                var canvasObject = new GameObject("TileCanvas", typeof(RectTransform), typeof(Canvas));
                canvasObject.transform.SetParent(root.transform, false);
                var label = new GameObject("TileText", typeof(RectTransform), typeof(TextMeshProUGUI));
                label.transform.SetParent(canvasObject.transform, false);
                var text = label.GetComponent<TextMeshProUGUI>();
                text.enabled = false;
                var visual = new GameObject("OccupantVisual", typeof(RectTransform), typeof(Image), typeof(Animator));
                visual.transform.SetParent(canvasObject.transform, false);
                // The coordinator stays inactive: no login redirect, network or battle startup runs.
                var host = new GameObject("DormantBootstrapper");
                host.SetActive(false);
                host.transform.SetParent(root.transform, false);
                var bootstrapper = host.AddComponent<BattleBootstrapper>();
                Set(bootstrapper, "_cardCatalogAsset", catalog);
                Set(view, "_battleBootstrapper", bootstrapper);
                Set(view, "_tileView", tile);
                Set(view, "_text", text);
                Set(view, "_showOccupantStats", false);
                Set(view, "_showHuanShuStatusIcon", false);
                Set(view, "_useTileImageClickSurface", false);
                Set(view, "_occupantVisualRoot", visual.GetComponent<RectTransform>());
                Set(view, "_occupantVisualImage", visual.GetComponent<Image>());
                Set(view, "_occupantVisualAnimator", visual.GetComponent<Animator>());
                Set(view, "_occupantVisualSize", new Vector2(340, 340));

                root.SetActive(true);
                view.SetTile("Player", CardId, true);
                view.QueueSummonLocatePulse("golem-load-1"); // CC-20261211-05: the summon ring waits for the unit
                var animator = visual.GetComponent<Animator>();
                var image = visual.GetComponent<Image>();

                if (view.IsWaitingForBoardVisual)
                {
                    Assert.That(view.IsHiddenUntilBoardVisualLoads, Is.True);
                    Assert.That(view.HasPendingSummonPulse, Is.True);
                    Assert.That(view.IsCombatLogLocatePulseActive, Is.False, "no ring around an empty-looking tile");
                    Assert.That(animator.runtimeAnimatorController, Is.Null, "no Animator before the sheets arrive");
                    Assert.That(visual.activeSelf && image.enabled && image.sprite != null, Is.False,
                        "nothing is drawn meanwhile: no stand-in card picture");
                }
                else
                {
                    Debug.Log("[BoardVisualLoading] the load finished inside the request; no waiting frame to observe.");
                }

                var deadline = Time.realtimeSinceStartup + 10f;
                while (view.IsWaitingForBoardVisual && Time.realtimeSinceStartup < deadline) yield return null;
                yield return null;

                Assert.That(view.IsWaitingForBoardVisual, Is.False, "the background load finished");
                Assert.That(view.IsHiddenUntilBoardVisualLoads, Is.False);
                Assert.That(visual.activeSelf, Is.True, "the unit appears once its sheets are ready");
                Assert.That(view.HasPendingSummonPulse, Is.False);
                Assert.That(view.IsCombatLogLocatePulseActive, Is.True, "the summon ring starts as the unit appears");
                Assert.That(animator.runtimeAnimatorController, Is.SameAs(expected.BoardAnimatorController));
                Assert.That(CardBoardVisualLibrary.TryGetLoaded(CardId, out var loaded) && loaded == expected, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void Set(object instance, string name, object value) =>
            instance.GetType().GetField(name, Hidden).SetValue(instance, value);
    }
}
