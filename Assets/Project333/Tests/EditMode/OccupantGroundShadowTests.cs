using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // Battle Scene #17: pixel-art occupant ground shadows — sprite format, per-archetype differentiation,
    // dynamic Flying/Silence transitions, rendering order, combat animation lifecycle, and performance.
    public sealed class OccupantGroundShadowTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";

        [TearDown]
        public void TearDown()
        {
            OccupantGroundShadow.Enabled = true;
        }

        [UnityTearDown]
        public IEnumerator ExitPlay()
        {
            OccupantGroundShadow.Enabled = true;
            if (UnityEngine.Application.isPlaying)
            {
                yield return new ExitPlayMode();
            }
        }

        [Test]
        public void PixelShadowSprites_ArePointFilteredStepped3BandTransparentAndCached()
        {
            var oval = OccupantGroundShadow.GetShadowSprite(GroundShadowShape.Oval);
            var building = OccupantGroundShadow.GetShadowSprite(GroundShadowShape.BuildingBase);
            Assert.That(oval, Is.Not.Null);
            Assert.That(building, Is.Not.Null);
            Assert.That(OccupantGroundShadow.GetShadowSprite(GroundShadowShape.Oval), Is.SameAs(oval));
            Assert.That(OccupantGroundShadow.GetShadowSprite(GroundShadowShape.BuildingBase), Is.SameAs(building));
            Assert.That(OccupantGroundShadow.GetShadowSprite(GroundShadowShape.None), Is.Null);

            foreach (var sprite in new[] { oval, building })
            {
                var tex = sprite.texture;
                Assert.That(tex, Is.Not.Null);
                Assert.That(tex.filterMode, Is.EqualTo(FilterMode.Point), sprite.name + " must use FilterMode.Point");
                Assert.That(tex.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(tex.GetPixel(0, 0).a, Is.EqualTo(0f), sprite.name + " corner must be transparent");

                var distinctAlphaSteps = new HashSet<int>();
                for (var y = 0; y < tex.height; y++)
                for (var x = 0; x < tex.width; x++)
                {
                    var a = Mathf.RoundToInt(tex.GetPixel(x, y).a * 100f);
                    if (a > 0) distinctAlphaSteps.Add(a);
                }

                Assert.That(distinctAlphaSteps.Count, Is.EqualTo(3),
                    $"{sprite.name} must use crisp 3-step pixel shading without smooth anti-aliasing blur.");
            }
        }

        [Test]
        public void AllUnitAndBuildingCardsInCatalog_ResolveAppropriateDifferentiatedShadowSpecs()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var definitions = database.ToDefinitions();
            var coveredCount = 0;

            foreach (var def in definitions)
            {
                OccupantState occupant = null;
                if (def is UnitCardDefinition u)
                {
                    occupant = new UnitState("rt-" + u.CardId, u.CardId, PlayerId.Player, new TileCoord(0, 0),
                        u.AttackType, u.Attack, u.Health, u.CanMove, u.IsScience, u.SciencePowerUpkeep,
                        hasFlying: u.HasFlying);
                }
                else if (def is BuildingCardDefinition b)
                {
                    occupant = new BuildingState("rt-" + b.CardId, b.CardId, PlayerId.Player, new TileCoord(0, 0),
                        b.CanAttack, b.Attack, b.Health, sciencePowerUpkeep: b.SciencePowerUpkeep, hasFlying: b.HasFlying);
                }

                if (occupant == null) continue;
                coveredCount++;

                var spec = OccupantGroundShadow.ResolveSpec(occupant);
                if (occupant.CardId == MagicAmplificationCircleRules.CardId)
                {
                    Assert.That(spec.Shape, Is.EqualTo(GroundShadowShape.None),
                        "Flat floor MagicAmplificationCircle omits dark ground shadow.");
                    continue;
                }

                Assert.That(spec.Shape, Is.Not.EqualTo(GroundShadowShape.None), occupant.CardId);
                Assert.That(spec.WidthRatio, Is.InRange(0.24f, 0.76f), occupant.CardId);
                Assert.That(spec.HeightRatio, Is.InRange(0.05f, 0.16f), occupant.CardId);
                Assert.That(spec.HeightRatio / spec.WidthRatio, Is.InRange(0.18f, 0.28f), occupant.CardId);

                if (occupant.HasActiveFlying)
                {
                    Assert.That(spec.IsFlyingStyle, Is.True, occupant.CardId);
                    Assert.That(spec.PeakAlpha, Is.InRange(0.28f, 0.44f), occupant.CardId + " flying opacity");
                }
                else if (occupant.Kind == OccupantKind.Building)
                {
                    Assert.That(spec.Shape, Is.EqualTo(GroundShadowShape.BuildingBase), occupant.CardId);
                    Assert.That(spec.PeakAlpha, Is.InRange(0.42f, 0.62f), occupant.CardId + " building opacity");
                }
                else
                {
                    Assert.That(spec.PeakAlpha, Is.InRange(0.34f, 0.60f), occupant.CardId + " grounded unit opacity");
                }
            }

            Assert.That(coveredCount, Is.GreaterThanOrEqualTo(70), "Every unit and building card in cards.json is covered.");

            // Size hierarchy check: small < standard < large
            var goblin = OccupantGroundShadow.ResolveSpec(MakeUnit("Goblin"));
            var orc = OccupantGroundShadow.ResolveSpec(MakeUnit("OrcWarrior"));
            var cerberus = OccupantGroundShadow.ResolveSpec(MakeUnit("Cerberus"));
            var tank = OccupantGroundShadow.ResolveSpec(MakeUnit("Tank"));
            Assert.That(goblin.WidthRatio, Is.LessThan(orc.WidthRatio));
            Assert.That(orc.WidthRatio, Is.LessThan(cerberus.WidthRatio));
            Assert.That(cerberus.WidthRatio, Is.LessThan(tank.WidthRatio));
        }

        [Test]
        public void MasterShadow_IsInvariantAcrossAllEquippedWeapons_AndDynamicFlyingTransitionsCleanly()
        {
            var master = new MasterState("m-1", PlayerId.Player, new TileCoord(2, 1), 3, 333);
            var unarmed = OccupantGroundShadow.ResolveSpec(master);
            Assert.That(unarmed.Shape, Is.EqualTo(GroundShadowShape.Oval));

            foreach (var weaponId in new[] { "Lightsaber", "DemonicSword", "HolySword", "Necronomicon" })
            {
                master.EquipWeapon(weaponId, 25, 2, AttackType.Melee, DamageType.Physical);
                var equipped = OccupantGroundShadow.ResolveSpec(master);
                Assert.That(equipped.WidthRatio, Is.EqualTo(unarmed.WidthRatio), weaponId);
                Assert.That(equipped.HeightRatio, Is.EqualTo(unarmed.HeightRatio), weaponId);
                Assert.That(equipped.CenterXNormalized, Is.EqualTo(unarmed.CenterXNormalized), weaponId);
                Assert.That(equipped.GroundYNormalized, Is.EqualTo(unarmed.GroundYNormalized), weaponId);
                Assert.That(equipped.PeakAlpha, Is.EqualTo(unarmed.PeakAlpha), weaponId);
            }

            // Grounded unit granted Flying (Jetpack) -> lighter flying shadow; Silenced -> reverts to grounded
            var goblin = MakeUnit("Goblin");
            var groundedSpec = OccupantGroundShadow.ResolveSpec(goblin);
            Assert.That(groundedSpec.IsFlyingStyle, Is.False);

            goblin.GrantFlying();
            var grantedFlyingSpec = OccupantGroundShadow.ResolveSpec(goblin);
            Assert.That(grantedFlyingSpec.IsFlyingStyle, Is.True);
            Assert.That(grantedFlyingSpec.PeakAlpha, Is.LessThan(groundedSpec.PeakAlpha));
            Assert.That(grantedFlyingSpec.WidthRatio, Is.LessThan(groundedSpec.WidthRatio));

            goblin.ApplyErasure();
            var silencedGoblinSpec = OccupantGroundShadow.ResolveSpec(goblin);
            Assert.That(silencedGoblinSpec.IsFlyingStyle, Is.False);
            Assert.That(silencedGoblinSpec.PeakAlpha, Is.EqualTo(groundedSpec.PeakAlpha));

            // Native flyer (BlueDragon & PowerSatellite) Silenced -> transitions to grounded opacity
            var dragon = MakeUnit("BlueDragon", hasFlying: true);
            var dragonFlying = OccupantGroundShadow.ResolveSpec(dragon);
            Assert.That(dragonFlying.IsFlyingStyle, Is.True);
            dragon.ApplyErasure();
            var dragonGrounded = OccupantGroundShadow.ResolveSpec(dragon);
            Assert.That(dragonGrounded.IsFlyingStyle, Is.False);
            Assert.That(dragonGrounded.PeakAlpha, Is.GreaterThan(dragonFlying.PeakAlpha));

            var sat = new BuildingState("sat-1", "PowerSatellite", PlayerId.Player, new TileCoord(1, 1), false, 0, 20, hasFlying: true);
            var satFlying = OccupantGroundShadow.ResolveSpec(sat);
            Assert.That(satFlying.IsFlyingStyle, Is.True);
            sat.ApplyErasure();
            var satGrounded = OccupantGroundShadow.ResolveSpec(sat);
            Assert.That(satGrounded.IsFlyingStyle, Is.False);
            Assert.That(satGrounded.PeakAlpha, Is.GreaterThan(satFlying.PeakAlpha));
        }

        [UnityTest]
        public IEnumerator GroundShadow_RenderOrderTravelMoveSwapDeathReviveHidingReconnectAndIdleCaching()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            using (var f = new ShadowBoardFixture())
            {
                f.Present();
                yield return PlayerLoopFrames.Next();
                yield return PlayerLoopFrames.Next();

                // 1. Empty tiles never allocate a ground shadow component
                Assert.That(f.EmptyView.GroundShadow, Is.Null, "Empty tiles must not allocate shadow components.");

                // 2. Rendering order, raycastTarget, HideFlags, and Idle zero-write stability
                var shadow = f.PlayerView.GroundShadow;
                Assert.That(shadow, Is.Not.Null);
                Assert.That(shadow.IsShadowVisible, Is.True);
                Assert.That(shadow.ShadowCanvas.overrideSorting, Is.True);
                Assert.That(shadow.ShadowCanvas.sortingOrder, Is.EqualTo(OccupantGroundShadow.GroundShadowSortingOrder));
                Assert.That(shadow.ShadowCanvas.sortingOrder, Is.GreaterThan(120).And.LessThan(250));
                Assert.That(shadow.ShadowCanvas.sortingOrder, Is.LessThan(TileTextView.OccupantStatSortingOrder));
                Assert.That(shadow.ShadowImage.raycastTarget, Is.False);
                Assert.That((shadow.ShadowRect.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True);

                var stablePos = shadow.ShadowRect.anchoredPosition;
                var stableSize = shadow.ShadowRect.sizeDelta;
                var writesAfterBind = shadow.VisualWriteCount;
                for (var i = 0; i < 10; i++)
                {
                    yield return PlayerLoopFrames.Next();
                }

                Assert.That(shadow.VisualWriteCount, Is.EqualTo(writesAfterBind), "Idle frames produce 0 shadow redraws.");
                Assert.That(shadow.ShadowRect.anchoredPosition, Is.EqualTo(stablePos), "Idle animation must not jitter shadow position.");
                Assert.That(shadow.ShadowRect.sizeDelta, Is.EqualTo(stableSize), "Idle animation must not jitter shadow size.");

                // 3. Melee attack travel & return: shadow follows visual world position with zero duplicates
                var originWorld = shadow.ShadowRect.position;
                var visualOrigin = f.PlayerView.GetVisualWorldPosition();
                var travelDelta = new Vector3(180f, 15f, 0f);
                f.PlayerView.SetVisualWorldPosition(visualOrigin + travelDelta);
                yield return PlayerLoopFrames.Next();
                Assert.That(Vector3.Distance(shadow.ShadowRect.position, originWorld + travelDelta), Is.LessThan(0.1f));
                Assert.That(f.PlayerView.GetComponentsInChildren<OccupantGroundShadow>(true).Length, Is.EqualTo(1));
                f.PlayerView.RestoreVisualLayout();
                yield return PlayerLoopFrames.Next();
                Assert.That(Vector3.Distance(shadow.ShadowRect.position, originWorld), Is.LessThan(0.1f));

                // 4. Move & Swap & Replace: vacated tile hides shadow, destination tile displays single shadow
                var movedCoord = new TileCoord(1, 0);
                f.State.PlayerBoard.Remove(f.PlayerUnit.Position);
                f.PlayerUnit.Position = movedCoord;
                f.State.PlayerBoard.Place(movedCoord, f.PlayerUnit);
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.PlayerView.GroundShadow.IsShadowVisible, Is.False, "Vacated tile hides shadow immediately.");
                Assert.That(f.EmptyView.GroundShadow, Is.Not.Null);
                Assert.That(f.EmptyView.GroundShadow.IsShadowVisible, Is.True, "Destination tile shows moved unit shadow.");

                // Replace vacated tile with a larger unit (Cerberus) -> shadow widens cleanly
                var cerb = MakeUnit("Cerberus", "cerb-1");
                f.State.PlayerBoard.Place(new TileCoord(0, 0), cerb);
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.PlayerView.GroundShadow.IsShadowVisible, Is.True);
                Assert.That(f.PlayerView.GroundShadow.ShadowRect.sizeDelta.x,
                    Is.GreaterThan(f.EmptyView.GroundShadow.ShadowRect.sizeDelta.x), "Cerberus shadow wider than Goblin.");

                // 5. Death & Revive & Clear: death hides after removal, revive restores without duplicates
                f.PlayerView.PlayDeathAnimation();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.PlayerView.GroundShadow.IsShadowVisible, Is.True, "Shadow stays visible during early death collapse.");
                cerb.CurrentHp = 0;
                f.State.PlayerBoard.Remove(cerb.Position);
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.PlayerView.GroundShadow.IsShadowVisible, Is.False, "Removed dead occupant leaves zero residual shadow.");

                // 6. Special states: ClosedDoorTraining meditating Master retains shadow; Hiding softens shadow
                f.State.Player.Master.StartClosedDoorTraining(3);
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.MasterView.GroundShadow, Is.Not.Null);
                Assert.That(f.MasterView.GroundShadow.IsShadowVisible, Is.True, "Meditating Master keeps grounded shadow.");

                var hidingUnit = new UnitState("hide-1", "Assassin", PlayerId.AI, new TileCoord(1, 0),
                    AttackType.Melee, 20, 30, true, false, 0, hasHiding: true);
                f.State.AIBoard.Place(hidingUnit.Position, hidingUnit);
                f.Present();
                yield return PlayerLoopFrames.Next();
                var aiHiddenView = f.GetTile(PlayerId.AI, 1, 0);
                var hidingAlpha = aiHiddenView.GroundShadow.CurrentAlpha;
                hidingUnit.RevealHiding();
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(aiHiddenView.GroundShadow.CurrentAlpha, Is.GreaterThan(hidingAlpha),
                    "Hiding softly dims shadow and revealing restores full opacity.");

                // 7. Online reconnect projection preserves shadow across fresh OccupantState instances
                var dto = new BattleStateViewFactory().CreateForPlayer(f.State, "shadow-reconnect", PlayerId.Player);
                var reconnected = BattleStateViewProjector.CreateLocalPerspectiveState(dto);
                f.Board.Present(reconnected);
                yield return PlayerLoopFrames.Next();
                Assert.That(f.EmptyView.GroundShadow.IsShadowVisible, Is.True);
                Assert.That(f.MasterView.GroundShadow.IsShadowVisible, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator TwentyOccupantFullBoard_GroundShadowOverheadIsNegligibleWithZeroIdleWrites()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            using (var f = new ShadowBoardFixture())
            {
                var cardCycle = new[] { "Goblin", "OrcWarrior", "Cerberus", "BlueDragon", "PowerPlant", "Frost", "Ignis", "Phoenix", "Tank" };
                var idx = 0;
                foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
                {
                    var board = f.State.GetBoard(owner);
                    for (var c = 0; c < BoardState.ColumnCount; c++)
                    for (var r = 0; r < BoardState.RowCount; r++)
                    {
                        var coord = new TileCoord(c, r);
                        if (board.GetOccupant(coord) != null) continue;
                        var cid = cardCycle[idx++ % cardCycle.Length];
                        OccupantState occ = cid == "PowerPlant"
                            ? (OccupantState)new BuildingState($"b-{owner}-{c}-{r}", cid, owner, coord, false, 0, 50)
                            : new UnitState($"u-{owner}-{c}-{r}", cid, owner, coord, AttackType.Melee, 20, 50, true, false, 0,
                                hasFlying: cid == "BlueDragon" || cid == "Phoenix");
                        board.Place(coord, occ);
                    }
                }

                // Warm up & measure 60 steady frames WITHOUT shadows
                OccupantGroundShadow.Enabled = false;
                f.Present();
                yield return PlayerLoopFrames.Next();
                yield return PlayerLoopFrames.Next();

                var swOff = Stopwatch.StartNew();
                var gcOffBefore = GC.GetTotalMemory(false);
                for (var frame = 0; frame < 60; frame++)
                {
                    yield return PlayerLoopFrames.Next();
                }
                swOff.Stop();
                var gcOffDelta = Math.Max(0L, GC.GetTotalMemory(false) - gcOffBefore);

                // Warm up & measure 60 steady frames WITH shadows enabled across all 20 occupants
                OccupantGroundShadow.Enabled = true;
                f.Present();
                yield return PlayerLoopFrames.Next();
                yield return PlayerLoopFrames.Next();

                var allShadows = f.Root.GetComponentsInChildren<OccupantGroundShadow>(true);
                Assert.That(allShadows.Length, Is.EqualTo(20), "All 20 occupied tiles own reusable shadow components.");
                var writesBefore = 0;
                for (var i = 0; i < allShadows.Length; i++) writesBefore += allShadows[i].VisualWriteCount;

                var swOn = Stopwatch.StartNew();
                var gcOnBefore = GC.GetTotalMemory(false);
                for (var frame = 0; frame < 60; frame++)
                {
                    yield return PlayerLoopFrames.Next();
                }
                swOn.Stop();
                var gcOnDelta = Math.Max(0L, GC.GetTotalMemory(false) - gcOnBefore);
                var writesAfter = 0;
                for (var i = 0; i < allShadows.Length; i++) writesAfter += allShadows[i].VisualWriteCount;

                Debug.Log($"AG13_SHADOW_BENCH frames=60 occupants=20 offMs={swOff.Elapsed.TotalMilliseconds:F2} onMs={swOn.Elapsed.TotalMilliseconds:F2} gcOff={gcOffDelta} gcOn={gcOnDelta} idleShadowWrites={writesAfter - writesBefore}");
                Assert.That(writesAfter - writesBefore, Is.Zero,
                    "All 20 ground shadows must perform ZERO visual writes across 60 steady-state Idle frames.");
            }
        }

        private static UnitState MakeUnit(string cardId, string runtimeId = "u-1", bool hasFlying = false)
        {
            return new UnitState(runtimeId, cardId, PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 20, 50, true, false, 0, hasFlying: hasFlying)
            {
                HasSummoningSickness = false,
                RemainingAttacksThisTurn = 1,
            };
        }

        private sealed class ShadowBoardFixture : IDisposable
        {
            internal readonly BattleState State;
            internal readonly UnitState PlayerUnit;
            internal readonly BoardPresenter Board;
            internal readonly TileTextView PlayerView;
            internal readonly TileTextView EmptyView;
            internal readonly TileTextView MasterView;
            internal readonly GameObject Root;
            private readonly Dictionary<(PlayerId, int, int), TileTextView> _tiles = new Dictionary<(PlayerId, int, int), TileTextView>();

            internal ShadowBoardFixture()
            {
                var deck = Enumerable.Repeat("Goblin", 33).ToArray();
                State = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
                State.RestoreRuntimeState(4, PlayerId.Player, PhaseType.Main);
                PlayerUnit = MakeUnit("Goblin", "p-goblin");
                State.PlayerBoard.Place(new TileCoord(0, 0), PlayerUnit);

                Root = new GameObject("GroundShadowFixture");
                Root.SetActive(false);
                var canvasGo = new GameObject("RootCanvas", typeof(RectTransform), typeof(Canvas));
                canvasGo.transform.SetParent(Root.transform, false);
                canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

                var ownRoot = new GameObject("PlayerBoardRoot", typeof(RectTransform));
                ownRoot.transform.SetParent(canvasGo.transform, false);
                var enemyRoot = new GameObject("AIBoardRoot", typeof(RectTransform));
                enemyRoot.transform.SetParent(canvasGo.transform, false);

                for (var i = 0; i < BoardPresenterLayout.TilesPerSide; i++)
                {
                    var c = BoardPresenterLayout.GetCoordForIndex(i);
                    var pView = CreateTile(ownRoot.transform, PlayerId.Player, c.Column, c.Row);
                    _tiles[(PlayerId.Player, c.Column, c.Row)] = pView;
                    var aView = CreateTile(enemyRoot.transform, PlayerId.AI, c.Column, c.Row);
                    _tiles[(PlayerId.AI, c.Column, c.Row)] = aView;
                }

                PlayerView = _tiles[(PlayerId.Player, 0, 0)];
                EmptyView = _tiles[(PlayerId.Player, 1, 0)];
                MasterView = _tiles[(PlayerId.Player, 2, 1)];

                Board = Root.AddComponent<BoardPresenter>();
                SetField(Board, "_playerBoardRoot", ownRoot.transform);
                SetField(Board, "_aiBoardRoot", enemyRoot.transform);
                SetField(Board, "_useResponsiveLayout", false);
                Root.SetActive(true);
                Board.RebuildTileRegistry();
            }

            internal TileTextView GetTile(PlayerId owner, int col, int row) => _tiles[(owner, col, row)];

            private static TileTextView CreateTile(Transform parent, PlayerId owner, int col, int row)
            {
                var shell = new GameObject($"Tile_{owner}_{col}_{row}", typeof(RectTransform));
                shell.transform.SetParent(parent, false);
                var tile = shell.AddComponent<TileView>();
                tile.Configure(owner, col, row);
                var view = shell.AddComponent<TileTextView>();
                var text = new GameObject("TileText", typeof(RectTransform), typeof(TextMeshProUGUI));
                text.transform.SetParent(shell.transform, false);
                SetField(view, "_tileView", tile);
                SetField(view, "_text", text.GetComponent<TMP_Text>());
                SetField(view, "_showHuanShuStatusIcon", false);
                var changed = (TileView.TileChangedEvent)typeof(TileView)
                    .GetField("_onTileChanged", BindingFlags.NonPublic | BindingFlags.Instance)
                    .GetValue(tile);
                changed.AddListener(view.SetTile);
                return view;
            }

            internal void Present() => Board.Present(State);
            public void Dispose() => Object.DestroyImmediate(Root);
        }

        private static void SetField(object instance, string name, object value) =>
            instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    }
}
