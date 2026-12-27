using System;
using System.IO;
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
using Project333.Runtime.Presentation.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class WeaponBreakVfxTests
    {
        [Test]
        public void SpriteSheetLoadsEightOrderedPointFilteredCells()
        {
            var frames = WeaponBreakVfx.LoadFramesForTests();
            Assert.That(frames.Length, Is.EqualTo(WeaponBreakVfx.FrameCount));
            for (var i = 0; i < frames.Length; i++)
            {
                Assert.That(frames[i], Is.Not.Null);
                Assert.That(frames[i].name, Is.EqualTo("WeaponBreak_" + i));
                Assert.That(frames[i].rect.size, Is.EqualTo(new Vector2(512f, 512f)));
                Assert.That(frames[i].texture.filterMode, Is.EqualTo(FilterMode.Point));
            }

            Assert.That(
                WeaponBreakVfx.DurationSeconds,
                Is.EqualTo(WeaponBreakVfx.FrameCount / WeaponBreakVfx.FramesPerSecond + WeaponBreakVfx.FadeDurationSeconds)
                    .Within(1e-5f));
        }

        [Test]
        public void InitialBaselineAndSuppressedReconnectDoNotTriggerVfx()
        {
            using var f = new Fixture();
            var playerMaster = f.State.Player.Master;
            var aiMaster = f.State.AI.Master;
            f.EquipHolySword(playerMaster);
            f.EquipLightsaber(aiMaster);
            f.PresentBoard();

            // First observation only establishes baseline.
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.False);
            Assert.That(f.Vfx.IsPlaying, Is.False);

            // SuppressNextState models reconnect/state restore: break must not flash.
            f.Vfx.SuppressNextState();
            playerMaster.BreakEquippedWeapon();
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.False);
            Assert.That(f.Vfx.IsPlaying, Is.False);

            // Next real break after suppression clears MUST trigger.
            aiMaster.BreakEquippedWeapon();
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.True);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.AI), Is.True);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.Player), Is.False);
        }

        [Test]
        public void TriggersOnUnarmedBreakFromDisarmAndCompletesCleanly()
        {
            using var f = new Fixture();
            var aiMaster = f.State.AI.Master;
            f.EquipHolySword(aiMaster);
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.False);

            // Cast real Disarm spell against opponent Master.
            var disarmCard = f.State.Player.Hand.Add(DisarmRules.CardId);
            f.State.Player.Resources.Add(new ResourceSet(gold: 10, mana: 0, qi: 0, power: 0));
            f.Processor.Execute(
                f.State,
                PlayerId.Player,
                new CastScriptedSpellCommand(
                    DisarmRules.CardId,
                    PlayerId.AI,
                    aiMaster.Position,
                    disarmCard.RuntimeId));
            Assert.That(aiMaster.HasEquippedWeapon, Is.False);

            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.True);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.AI), Is.True);

            var overlayCanvas = f.Vfx.GetOverlayCanvas(PlayerId.AI);
            var overlayImage = f.Vfx.GetOverlayImage(PlayerId.AI);
            Assert.That(overlayCanvas, Is.Not.Null);
            Assert.That(overlayImage, Is.Not.Null);
            Assert.That(overlayCanvas.sortingOrder, Is.EqualTo(WeaponBreakVfx.OverlaySortingOrder));
            Assert.That(overlayCanvas.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            Assert.That(overlayImage.raycastTarget, Is.False);
            Assert.That(overlayImage.rectTransform.localScale.x, Is.EqualTo(-1f));

            // Re-observing the exact same BattleState must be idempotent (no restart/retrigger).
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.False);

            // Sample mid-shatter, fade phase, and past completion.
            f.Vfx.Sample(PlayerId.AI, 0.18f);
            Assert.That(overlayImage.sprite.name, Is.EqualTo("WeaponBreak_2"));
            Assert.That(overlayImage.color.a, Is.EqualTo(1f).Within(1e-4f));

            f.Vfx.Sample(PlayerId.AI, WeaponBreakVfx.AnimationDurationSeconds + WeaponBreakVfx.FadeDurationSeconds * 0.5f);
            Assert.That(overlayImage.sprite.name, Is.EqualTo("WeaponBreak_7"));
            Assert.That(overlayImage.color.a, Is.InRange(0.3f, 0.7f));

            f.Vfx.Sample(PlayerId.AI, WeaponBreakVfx.DurationSeconds + 0.02f);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.AI), Is.False);
            Assert.That(overlayCanvas.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void TriggersWhenReplacedByDifferentWeaponOrSameWeaponCard()
        {
            using var f = new Fixture();
            var playerMaster = f.State.Player.Master;
            f.EquipLightsaber(playerMaster);
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.False);

            // Replace with a different weapon.
            f.EquipHolySword(playerMaster);
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.True);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.Player), Is.True);
            Assert.That(f.Vfx.GetOverlayImage(PlayerId.Player).rectTransform.localScale.x, Is.EqualTo(1f));

            // Lose 1 durability without breaking: must NOT trigger VFX.
            playerMaster.TryConsumeWeaponDurability(out _);
            f.Vfx.Cancel(PlayerId.Player);
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.False);
            Assert.That(f.Vfx.IsPlaying, Is.False);

            // Re-equip same weapon card (durability jumps 2 -> 3): MUST trigger VFX.
            f.EquipHolySword(playerMaster);
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.True);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.Player), Is.True);

            // Equip 1-durability DemonicSword and replace with another 1-durability DemonicSword (local Broken event).
            f.EquipDemonicSword(playerMaster);
            f.PresentBoard();
            f.Vfx.Observe(f.State, f.Board);
            f.Vfx.Cancel(PlayerId.Player);

            f.State.ClearWeaponEvents();
            f.State.RecordWeaponEvent(new BattleWeaponEvent(
                BattleWeaponEventKind.Broken,
                PlayerId.Player,
                DemonicSwordRules.CardId,
                playerMaster.Position,
                44,
                1,
                1,
                AttackType.Melee,
                DamageType.Physical,
                wasReplaced: true));
            f.EquipDemonicSword(playerMaster);
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.True);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.Player), Is.True);

            // Re-observing the same BattleState with the same Broken event must NOT re-trigger.
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.False);
        }

        [Test]
        public void SimultaneousBreaksPlayIndependentlyAndCleanUpOnDisable()
        {
            using var f = new Fixture();
            var playerMaster = f.State.Player.Master;
            var aiMaster = f.State.AI.Master;
            f.EquipLightsaber(playerMaster);
            f.EquipDemonicSword(aiMaster);
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.False);

            playerMaster.BreakEquippedWeapon();
            aiMaster.BreakEquippedWeapon();
            f.PresentBoard();
            Assert.That(f.Vfx.Observe(f.State, f.Board), Is.True);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.Player), Is.True);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.AI), Is.True);

            var playerCanvas = f.Vfx.GetOverlayCanvas(PlayerId.Player);
            var aiCanvas = f.Vfx.GetOverlayCanvas(PlayerId.AI);
            Assert.That(f.Vfx.GetOverlayImage(PlayerId.Player).rectTransform.localScale.x, Is.EqualTo(1f));
            Assert.That(f.Vfx.GetOverlayImage(PlayerId.AI).rectTransform.localScale.x, Is.EqualTo(-1f));

            f.Vfx.Cancel(PlayerId.Player);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.Player), Is.False);
            Assert.That(f.Vfx.IsPlayingFor(PlayerId.AI), Is.True);

            f.Vfx.gameObject.SetActive(false);
            // Unity does not dispatch OnDisable to non-ExecuteAlways MonoBehaviours in EditMode; invoke explicitly.
            typeof(WeaponBreakVfx)
                .GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(f.Vfx, null);
            Assert.That(f.Vfx.IsPlaying, Is.False);
            Assert.That(playerCanvas.gameObject.activeSelf, Is.False);
            Assert.That(aiCanvas.gameObject.activeSelf, Is.False);
        }

        private sealed class Fixture : IDisposable
        {
            internal readonly GameObject Root = new GameObject("WeaponBreakVfxFixture");
            internal readonly BoardPresenter Board;
            internal readonly WeaponBreakVfx Vfx;
            internal readonly BattleBootstrapper Bootstrapper;
            internal readonly LocalBattleGateway Gateway;
            internal readonly BattleCommandProcessor Processor;
            private readonly RectTransform _canvasRect;

            internal BattleState State => Gateway.CurrentBattleState;

            internal Fixture()
            {
                var canvas = new GameObject("BattleCanvas", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
                canvas.transform.SetParent(Root.transform, false);
                canvas.renderMode = RenderMode.WorldSpace;
                _canvasRect = (RectTransform)canvas.transform;
                _canvasRect.localScale = Vector3.one * 0.01f;
                _canvasRect.sizeDelta = new Vector2(1920f, 1080f);

                var host = new GameObject("Coordinator");
                host.SetActive(false);
                host.transform.SetParent(Root.transform, false);
                Bootstrapper = host.AddComponent<BattleBootstrapper>();
                Vfx = host.AddComponent<WeaponBreakVfx>();
                Set(Bootstrapper, "_startOnAwake", false);
                Set(Bootstrapper, "_autoRunAiTurns", false);
                Set(Bootstrapper, "_returnToDraftSceneWhenRunSessionActive", false);
                Set(Bootstrapper, "_cardCatalogAsset", BoardAnimationControllerTestUtility.CatalogWithBoardVisualsLoaded());

                var boardHost = new GameObject("Board");
                boardHost.SetActive(false);
                boardHost.transform.SetParent(Root.transform, false);
                Board = boardHost.AddComponent<BoardPresenter>();
                Set(Board, "_useResponsiveLayout", false);
                boardHost.SetActive(true);
                Set(Board, "_playerTileViews", MakeTiles(PlayerId.Player));
                Set(Board, "_aiTileViews", MakeTiles(PlayerId.AI));

                var provider = JsonCardDefinitionDatabase
                    .FromJson(File.ReadAllText("Assets/Project333/Resources/Project333/Data/cards.json"))
                    .CreateProvider();
                Processor = new BattleCommandProcessor(
                    new PlayCardService(provider),
                    new SpellService(provider),
                    new MoveService(),
                    new AttackService(new TargetingService()),
                    new EndTurnService());
                var flow = new BattleFlowController(
                    new BattleSetupService(),
                    new MulliganService(),
                    new TurnStartService(),
                    Processor);
                Gateway = new LocalBattleGateway(flow);
                var deck = Enumerable.Repeat("Goblin", 33).ToArray();
                Gateway.StartBattle(new BattleSetupRequest(deck, deck, PlayerId.Player));
                State.SetPhase(PhaseType.Main);
                Set(Bootstrapper, "_battleGateway", Gateway);
                Set(Bootstrapper, "_cardDefinitionProvider", provider);
                host.SetActive(true);
                Canvas.ForceUpdateCanvases();
            }

            internal void PresentBoard()
            {
                Board.Present(State);
                foreach (var tile in Board.PlayerTileViews.Concat(Board.AITileViews))
                {
                    var view = tile.GetComponent<TileTextView>();
                    if (tile.CurrentOccupant != null)
                    {
                        view.SetTile(tile.Title, tile.Content, true);
                        view.PlayIdleAnimation();
                    }

                    Invoke(view, "LateUpdate");
                }
                Canvas.ForceUpdateCanvases();
            }

            internal void EquipHolySword(MasterState master) =>
                master.EquipWeapon(HolySwordRules.CardId, 33, 3, AttackType.Melee, DamageType.Fixed, grantsPurify: true);

            internal void EquipLightsaber(MasterState master) =>
                master.EquipWeapon(LightsaberRules.CardId, 25, 2, AttackType.Melee, DamageType.Physical, sciencePowerUpkeep: 1);

            internal void EquipDemonicSword(MasterState master) =>
                master.EquipWeapon(DemonicSwordRules.CardId, 44, 1, AttackType.Melee, DamageType.Physical, grantsLifeSteal: true);

            private TileView[] MakeTiles(PlayerId owner)
            {
                var tiles = new TileView[10];
                var xBase = owner == PlayerId.Player ? -700f : 120f;
                for (var i = 0; i < tiles.Length; i++)
                {
                    var tile = new GameObject(owner + "Tile" + i, typeof(RectTransform), typeof(Image), typeof(TileView))
                        .GetComponent<TileView>();
                    tile.gameObject.SetActive(false);
                    tile.transform.SetParent(_canvasRect, false);
                    var rect = (RectTransform)tile.transform;
                    rect.anchorMin = Vector2.one * 0.5f;
                    rect.anchorMax = Vector2.one * 0.5f;
                    rect.sizeDelta = new Vector2(120f, 120f);
                    rect.anchoredPosition = new Vector2(xBase + (i % 5) * 130f, -65f + (i / 5) * 130f);
                    tile.Configure(owner, i % 5, i / 5);

                    var label = new GameObject("TileLabel", typeof(RectTransform), typeof(TextMeshProUGUI))
                        .GetComponent<TextMeshProUGUI>();
                    label.transform.SetParent(tile.transform, false);
                    label.rectTransform.sizeDelta = rect.sizeDelta;

                    var visualNode = new GameObject("OccupantVisual", typeof(RectTransform), typeof(Image), typeof(Animator));
                    visualNode.transform.SetParent(tile.transform, false);
                    var visualRect = visualNode.GetComponent<RectTransform>();
                    visualRect.anchorMin = Vector2.one * 0.5f;
                    visualRect.anchorMax = Vector2.one * 0.5f;
                    visualRect.sizeDelta = new Vector2(180f, 180f);

                    var view = tile.gameObject.AddComponent<TileTextView>();
                    Set(view, "_tileView", tile);
                    ((TileView.TileChangedEvent)Get(tile, "_onTileChanged")).AddListener(view.SetTile);
                    Set(view, "_text", label);
                    Set(view, "_battleBootstrapper", Bootstrapper);
                    Set(view, "_occupantVisualRoot", visualRect);
                    Set(view, "_occupantVisualImage", visualNode.GetComponent<Image>());
                    Set(view, "_occupantVisualAnimator", visualNode.GetComponent<Animator>());
                    tile.gameObject.SetActive(true);
                    tiles[i] = tile;
                }

                return tiles;
            }

            private static object Get(object target, string fieldName)
            {
                var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(field, Is.Not.Null, "Missing field " + fieldName);
                return field.GetValue(target);
            }

            private static void Set(object target, string fieldName, object value)
            {
                var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(field, Is.Not.Null, "Missing field " + fieldName);
                field.SetValue(target, value);
            }

            private static void Invoke(object target, string methodName)
            {
                var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null, "Missing method " + methodName);
                method.Invoke(target, null);
            }

            public void Dispose()
            {
                Object.DestroyImmediate(Root);
            }
        }
    }
}
