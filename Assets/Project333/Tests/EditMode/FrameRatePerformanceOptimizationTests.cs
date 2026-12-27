using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Settings;
using Project333.Runtime.Presentation.Startup;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // AG-20261220-01: regression tests for 60 fps per-frame caching, zero-alloc mesh reuse,
    // TileTextView stat-bar color stability, and Play-Mode VSync override.
    public sealed class FrameRatePerformanceOptimizationTests
    {
        private GameObject _root;
        private int _savedFrameRate;
        private int _savedTargetFrameRate;

        [SetUp]
        public void SetUp()
        {
            _savedFrameRate = After333DisplaySettings.FrameRate;
            _savedTargetFrameRate = UnityEngine.Application.targetFrameRate;
            After333Localization.ResetForTests(GameLanguage.Korean);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
                _root = null;
            }

            After333Localization.ResetForTests(GameLanguage.Korean);
            After333DisplaySettings.SetFrameRate(_savedFrameRate);
            UnityEngine.Application.targetFrameRate = _savedTargetFrameRate;
            if (UnityEngine.Application.isPlaying)
            {
                yield return new ExitPlayMode();
            }
        }

        [Test]
        public void CardLocalizedFaceOverlay_Apply_SkipsRedundantTextRebuilds_AndUpdatesOnCardOrLanguageChange()
        {
            _root = new GameObject("OverlayPerfRoot", typeof(RectTransform), typeof(Canvas));
            var cardObj = new GameObject("CardArtwork", typeof(RectTransform), typeof(Image));
            cardObj.transform.SetParent(_root.transform, false);
            var rect = (RectTransform)cardObj.transform;
            rect.sizeDelta = new Vector2(180f, 240f);
            var image = cardObj.GetComponent<Image>();

            CardLocalizedFaceOverlay.Apply(image, "Hero", null);
            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();
            Assert.That(overlay, Is.Not.Null);
            Assert.That(overlay.IsActivePilot, Is.True);
            Assert.That(GetIntProperty(overlay, "TextApplyCount"), Is.EqualTo(1));

            for (var i = 0; i < 10; i++)
            {
                CardLocalizedFaceOverlay.Apply(image, "Hero", null);
            }

            Assert.That(GetIntProperty(overlay, "TextApplyCount"), Is.EqualTo(1),
                "Repeated Apply for the same card and language must reuse active text layer without re-running TMP rebuild.");

            After333Localization.ResetForTests(GameLanguage.English);
            CardLocalizedFaceOverlay.Apply(image, "Hero", null);
            Assert.That(GetIntProperty(overlay, "TextApplyCount"), Is.GreaterThanOrEqualTo(2),
                "Language change must refresh card text immediately.");
            var afterLanguageCount = GetIntProperty(overlay, "TextApplyCount");

            CardLocalizedFaceOverlay.Apply(image, "Cerberus", null);
            Assert.That(overlay.ActiveCardId, Is.EqualTo("Cerberus"));
            Assert.That(GetIntProperty(overlay, "TextApplyCount"), Is.EqualTo(afterLanguageCount + 1),
                "Switching to another card must rebuild text once.");

            CardLocalizedFaceOverlay.Clear(image);
            CardLocalizedFaceOverlay.Clear(image);
            Assert.That(overlay.IsActivePilot, Is.False);
        }

        [Test]
        public void ArrowRibbonGraphic_SetCurveAndStyle_SkipDirtyWhenUnchanged_AndPopulateCleanly()
        {
            _root = new GameObject("RibbonPerfRoot", typeof(RectTransform), typeof(Canvas));
            var go = new GameObject("Band", typeof(RectTransform), typeof(CanvasRenderer), typeof(ArrowRibbonGraphic));
            go.transform.SetParent(_root.transform, false);
            var ribbon = go.GetComponent<ArrowRibbonGraphic>();

            var start = new Vector2(0f, 0f);
            var control = new Vector2(100f, 140f);
            var end = new Vector2(220f, 40f);
            ribbon.SetCurve(start, control, end, 0f, 0.95f);
            ribbon.SetStyle(10f, 18f, Color.yellow, Color.red, 64f, 0f);
            Assert.That(GetIntProperty(ribbon, "VerticesDirtyCount"), Is.EqualTo(2));

            for (var i = 0; i < 10; i++)
            {
                ribbon.SetCurve(start, control, end, 0f, 0.95f);
                ribbon.SetStyle(10f, 18f, Color.yellow, Color.red, 64f, 0f);
            }

            Assert.That(GetIntProperty(ribbon, "VerticesDirtyCount"), Is.EqualTo(2),
                "Unchanged curve and style must not mark vertices dirty every frame.");

            ribbon.SetStyle(10f, 18f, Color.yellow, Color.red, 64f, 0.25f);
            Assert.That(GetIntProperty(ribbon, "VerticesDirtyCount"), Is.EqualTo(3),
                "UV offset scroll must mark vertices dirty.");

            var populate = typeof(ArrowRibbonGraphic).GetMethod(
                "OnPopulateMesh",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(VertexHelper) },
                null);
            using (var vh = new VertexHelper())
            {
                populate.Invoke(ribbon, new object[] { vh });
                Assert.That(vh.currentVertCount, Is.EqualTo(ArrowRibbonGraphic.SampleCount * 2));
                populate.Invoke(ribbon, new object[] { vh });
                Assert.That(vh.currentVertCount, Is.EqualTo(ArrowRibbonGraphic.SampleCount * 2));
            }
        }

        [Test]
        public void BattlePlayerInputTextView_Refresh_SkipsFormattingWhenInputsUnchanged_AndUpdatesOnLanguageChange()
        {
            _root = new GameObject("InputViewPerfRoot", typeof(RectTransform), typeof(Canvas));
            var view = _root.AddComponent<BattlePlayerInputTextView>();
            var cardText = CreateTmp("SelectedCardText", _root.transform);
            var unitText = CreateTmp("SelectedUnitText", _root.transform);
            var statusText = CreateTmp("InteractionStatusText", _root.transform);
            SetField(view, "_selectedCardText", cardText);
            SetField(view, "_selectedOccupantText", unitText);
            SetField(view, "_interactionStatusText", statusText);

            view.Refresh();
            Assert.That(GetIntProperty(view, "FormatCount"), Is.EqualTo(1));

            for (var i = 0; i < 8; i++)
            {
                view.Refresh();
            }

            Assert.That(GetIntProperty(view, "FormatCount"), Is.EqualTo(1),
                "Idle LateUpdate Refresh must skip redundant BattlePlayerInputFormatter calls.");

            After333Localization.ResetForTests(GameLanguage.English);
            view.Refresh();
            Assert.That(GetIntProperty(view, "FormatCount"), Is.EqualTo(2),
                "Language change must immediately reformat player input labels.");
        }

        [UnityTest]
        public IEnumerator TileTextView_CachesStatBarAndInteractionSurface_AndFixesSuppressedColorFlip()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var cards = Enumerable.Range(0, 33).Select(i => "test-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(cards, cards, PlayerId.Player));
            state.RestoreRuntimeState(5, PlayerId.Player, PhaseType.Main);
            var unit = new UnitState("perf-unit", "Archer", PlayerId.Player, new TileCoord(0, 0), AttackType.Melee, 4, 25,
                true, false, 0, physicalDefense: 5, magicDefense: 0) { HasSummoningSickness = false };
            state.PlayerBoard.Place(unit.Position, unit);

            _root = new GameObject("TilePerfRoot");
            _root.SetActive(false);
            var boardRoot = new GameObject("PlayerBoardRoot");
            boardRoot.transform.SetParent(_root.transform, false);
            var tileObj = new GameObject("Tile");
            tileObj.transform.SetParent(boardRoot.transform, false);
            var tileView = tileObj.AddComponent<TileView>();
            tileView.Configure(PlayerId.Player, 0, 0);
            var tileTextView = tileObj.AddComponent<TileTextView>();
            var canvasObj = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            canvasObj.transform.SetParent(tileObj.transform, false);
            canvasObj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var bgObj = new GameObject("TileBackground", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(canvasObj.transform, false);
            ((RectTransform)bgObj.transform).sizeDelta = new Vector2(140f, 140f);
            var tileText = CreateTmp("TileText", canvasObj.transform);
            SetField(tileTextView, "_tileView", tileView);
            SetField(tileTextView, "_text", tileText);
            SetField(tileTextView, "_showHuanShuStatusIcon", false);
            var onTileChanged = GetField<TileView.TileChangedEvent>(tileView, "_onTileChanged");
            onTileChanged.AddListener(tileTextView.SetTile);

            var board = _root.AddComponent<BoardPresenter>();
            SetField(board, "_playerBoardRoot", boardRoot.transform);
            SetField(board, "_useResponsiveLayout", false);
            _root.SetActive(true);

            board.Present(state);
            yield return PlayerLoopFrames.Next(2);

            var initialLayoutCount = GetIntProperty(tileTextView, "StatBarLayoutCount");
            var initialSurfaceCount = GetIntProperty(tileTextView, "InteractionSurfaceLayoutCount");
            Assert.That(initialLayoutCount, Is.GreaterThanOrEqualTo(1));

            for (var i = 0; i < 6; i++)
            {
                tileTextView.Refresh();
            }

            yield return PlayerLoopFrames.Next(3);
            Assert.That(GetIntProperty(tileTextView, "StatBarLayoutCount"), Is.EqualTo(initialLayoutCount),
                "Unchanged occupant stats must not re-run ApplyStatBarLayout every frame.");
            Assert.That(GetIntProperty(tileTextView, "InteractionSurfaceLayoutCount"), Is.EqualTo(initialSurfaceCount),
                "Unchanged tile layout must not mutate InteractionSurface or reorder siblings every frame.");

            unit.CurrentHp = 20;
            board.Present(state);
            yield return PlayerLoopFrames.Next();
            var afterDamageCount = GetIntProperty(tileTextView, "StatBarLayoutCount");
            Assert.That(afterDamageCount, Is.EqualTo(initialLayoutCount + 1),
                "HP change must immediately trigger stat bar update.");
            Assert.That(GetField<TMP_Text>(tileTextView, "_occupantStatHpText").text, Is.EqualTo("20"));

            unit.IsDrained = true;
            board.Present(state);
            yield return PlayerLoopFrames.Next(2);
            var suppressedBgColor = GetField<Color>(tileTextView, "_occupantStatErasureBarColor");
            var bgImage = GetField<Image>(tileTextView, "_occupantStatBackgroundImage");
            Assert.That(bgImage.color, Is.EqualTo(suppressedBgColor),
                "Drained stat bar must keep suppressed bar color without flipping back to normal color.");
            var afterDrainedCount = GetIntProperty(tileTextView, "StatBarLayoutCount");
            yield return PlayerLoopFrames.Next(3);
            Assert.That(GetIntProperty(tileTextView, "StatBarLayoutCount"), Is.EqualTo(afterDrainedCount),
                "Steady-state Drained occupant must not re-layout or flip bar color on subsequent frames.");
            Assert.That(bgImage.color, Is.EqualTo(suppressedBgColor));
        }

        [UnityTest]
        public IEnumerator FirewallRowEmberVfx_SkipsRedundantWritesWithinSameSixFpsFrame()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var cards = Enumerable.Range(0, 33).Select(i => "test-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(cards, cards, PlayerId.Player));
            state.RestoreRuntimeState(3, PlayerId.Player, PhaseType.Main);
            var firewall = new ScriptedSpellCardDefinition(FirewallRules.CardId, FirewallRules.CardId, new ResourceSet(),
                FirewallRules.EffectId, damage: 10, damageType: DamageType.Magic, triggerCount: 2);
            var spells = new SpellService(new InMemoryCardDefinitionProvider(new CardDefinition[] { firewall }));
            state.Player.Hand.Add(FirewallRules.CardId);
            spells.CastScriptedSpell(state, PlayerId.Player, FirewallRules.CardId, PlayerId.AI, new TileCoord(0, 0));

            _root = new GameObject("EmberPerfRoot", typeof(RectTransform), typeof(Canvas));
            var tileObj = new GameObject("EnemyTile", typeof(RectTransform));
            tileObj.transform.SetParent(_root.transform, false);
            ((RectTransform)tileObj.transform).sizeDelta = new Vector2(140f, 140f);
            var tile = tileObj.AddComponent<TileView>();
            tile.Configure(PlayerId.AI, 0, 0);

            var vfx = _root.AddComponent<FirewallRowEmberVfx>();
            vfx.enabled = false; // Drive Animate deterministically.
            vfx.Present(state, Array.Empty<TileView>(), new[] { tile });

            var animate = typeof(FirewallRowEmberVfx).GetMethod("Animate", BindingFlags.Instance | BindingFlags.NonPublic);
            animate.Invoke(vfx, new object[] { 1.00f, 1.0f }); // Reach full visibility at frame 6.
            var countAfterFullFade = GetIntProperty(vfx, "EmberVisualWriteCount");
            Assert.That(countAfterFullFade, Is.EqualTo(1));

            // Two more 60 fps ticks inside the exact same 6 fps frame (1.00..1.166s).
            animate.Invoke(vfx, new object[] { 1.016f, 0.016f });
            animate.Invoke(vfx, new object[] { 1.032f, 0.016f });
            Assert.That(GetIntProperty(vfx, "EmberVisualWriteCount"), Is.EqualTo(countAfterFullFade),
                "Unchanged 6 fps animation frame at full visibility must not rewrite ember UI every 60 fps tick.");

            // Advance into the next 6 fps frame (floor(1.20 * 6) = 7).
            animate.Invoke(vfx, new object[] { 1.20f, 0.016f });
            Assert.That(GetIntProperty(vfx, "EmberVisualWriteCount"), Is.EqualTo(countAfterFullFade + 1),
                "Advancing to the next 6 fps frame must update ember sprites.");
        }

        [UnityTest]
        public IEnumerator After333DisplaySettings_Apply_PreservesEditModeVSync_AndDisablesVSyncInPlayMode()
        {
            var editModeVSyncBefore = QualitySettings.vSyncCount;
            After333DisplaySettings.Apply();
            Assert.That(QualitySettings.vSyncCount, Is.EqualTo(editModeVSyncBefore),
                "EditMode Apply must never mutate QualitySettings.vSyncCount (prevents dirtying QualitySettings.asset).");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            After333DisplaySettings.SetFrameRate(After333DisplaySettings.LowFrameRate);
            Assert.That(QualitySettings.vSyncCount, Is.Zero,
                "Play Mode Apply must set vSyncCount = 0 so Windows/high-refresh displays honor 30/60 targetFrameRate.");
            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(30));

            After333DisplaySettings.SetFrameRate(After333DisplaySettings.HighFrameRate);
            Assert.That(QualitySettings.vSyncCount, Is.Zero);
            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(60));

            // Simulate OS/SDK resetting display frame rate after Android background/ad resume.
            After333DisplaySettings.SetFrameRate(After333DisplaySettings.LowFrameRate);
            UnityEngine.Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;
            typeof(After333DisplaySettings)
                .GetMethod("NotifyApplicationResumed", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, null);
            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(30),
                "Resume handler must restore the configured targetFrameRate.");
            Assert.That(QualitySettings.vSyncCount, Is.Zero,
                "Resume handler must re-disable vSyncCount in Play/built runtime.");
        }

        [UnityTest]
        public IEnumerator HandPresenter_CachesTextViews_AndReusesSiblingLayoutBuffers()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            _root = new GameObject("HandPerfRoot", typeof(RectTransform));
            var handRoot = new GameObject("HandRoot", typeof(RectTransform));
            handRoot.transform.SetParent(_root.transform, false);
            var presenter = _root.AddComponent<HandPresenter>();
            SetField(presenter, "_handRoot", handRoot.transform);
            presenter.RebuildCardRegistry();

            var handState = new HandState();
            handState.Add("Goblin");
            handState.Add("Archer");
            handState.Add("Hero");
            handState.Add("Cerberus");
            handState.Add("ManaPond");
            presenter.Present(handState);

            yield return PlayerLoopFrames.Next(2);
            var lookupsAfterWarmup = GetIntProperty(presenter, "TextViewLookupCount");
            Assert.That(lookupsAfterWarmup, Is.GreaterThan(0));

            yield return PlayerLoopFrames.Next(5);
            Assert.That(GetIntProperty(presenter, "TextViewLookupCount"), Is.EqualTo(lookupsAfterWarmup),
                "Steady-state HandPresenter LateUpdate must not call GetComponent<HandCardTextView>() every frame.");
        }

        [UnityTest]
        public IEnumerator OpponentHandPresenter_DoesNotMutateLayoutAtRest_OrPingPongDuringLift()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            _root = new GameObject("OppHandPerfRoot", typeof(RectTransform));
            var presenter = _root.AddComponent<OpponentHandPresenter>();
            presenter.PresentCount(5);

            yield return PlayerLoopFrames.Next(2);
            var mutationsAtRest = GetIntProperty(presenter, "LayoutMutationCount");
            Assert.That(mutationsAtRest, Is.GreaterThan(0));

            yield return PlayerLoopFrames.Next(4);
            Assert.That(GetIntProperty(presenter, "LayoutMutationCount"), Is.EqualTo(mutationsAtRest),
                "Idle opponent hand must not rewrite card back RectTransforms or sibling indices every frame.");

            presenter.BeginIntentLift(2);
            var deadline = Time.realtimeSinceStartup + 1f;
            while (presenter.LiftProgress < 0.999f && Time.realtimeSinceStartup < deadline)
            {
                yield return PlayerLoopFrames.Next();
            }

            Assert.That(presenter.LiftProgress, Is.EqualTo(1f).Within(0.001f));
            yield return PlayerLoopFrames.Next();
            var mutationsAtFullLift = GetIntProperty(presenter, "LayoutMutationCount");

            yield return PlayerLoopFrames.Next(4);
            Assert.That(GetIntProperty(presenter, "LayoutMutationCount"), Is.EqualTo(mutationsAtFullLift),
                "Fully lifted opponent card must not ping-pong sibling order or transforms every frame.");
        }

        [UnityTest]
        public IEnumerator WhitePhosphorusTileFlameVfx_SkipsRedundantWritesWithinSameAnimationFrame()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var cards = Enumerable.Range(0, 33).Select(i => "test-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(cards, cards, PlayerId.Player));
            state.RestoreRuntimeState(3, PlayerId.Player, PhaseType.Main);
            var wp = new ScriptedSpellCardDefinition(WhitePhosphorusGrenadeRules.CardId, WhitePhosphorusGrenadeRules.CardId,
                new ResourceSet(), WhitePhosphorusGrenadeRules.EffectId, damage: 10, damageType: DamageType.Magic, triggerCount: 2);
            var spells = new SpellService(new InMemoryCardDefinitionProvider(new CardDefinition[] { wp }));
            var card = state.Player.Hand.Add(WhitePhosphorusGrenadeRules.CardId);
            spells.CastScriptedSpell(state, PlayerId.Player, WhitePhosphorusGrenadeRules.CardId, PlayerId.AI, new TileCoord(0, 0), card.RuntimeId);

            _root = new GameObject("WpPerfRoot", typeof(RectTransform), typeof(Canvas));
            var tileObj = new GameObject("EnemyTile", typeof(RectTransform));
            tileObj.transform.SetParent(_root.transform, false);
            ((RectTransform)tileObj.transform).sizeDelta = new Vector2(140f, 140f);
            var tile = tileObj.AddComponent<TileView>();
            tile.Configure(PlayerId.AI, 0, 0);

            var vfx = _root.AddComponent<WhitePhosphorusTileFlameVfx>();
            vfx.enabled = false;
            vfx.Present(state, Array.Empty<TileView>(), new[] { tile });

            var animate = typeof(WhitePhosphorusTileFlameVfx).GetMethod("Animate", BindingFlags.Instance | BindingFlags.NonPublic);
            animate.Invoke(vfx, new object[] { 1.00f, 1.0f });
            var countAfterFullFade = GetIntProperty(vfx, "VisualWriteCount");
            Assert.That(countAfterFullFade, Is.EqualTo(1));

            animate.Invoke(vfx, new object[] { 1.016f, 0.016f });
            animate.Invoke(vfx, new object[] { 1.032f, 0.016f });
            Assert.That(GetIntProperty(vfx, "VisualWriteCount"), Is.EqualTo(countAfterFullFade),
                "Unchanged 10 fps flame frame at full visibility must not rewrite Image sprite/color on every 60 fps tick.");

            animate.Invoke(vfx, new object[] { 1.15f, 0.016f });
            Assert.That(GetIntProperty(vfx, "VisualWriteCount"), Is.EqualTo(countAfterFullFade + 1),
                "Advancing to next 10 fps flame frame must update sprite.");
        }

        [Test]
        public void BattleOutcomeTextView_SkipsFormattingWhileBattleIsNotEnded()
        {
            _root = new GameObject("OutcomePerfRoot", typeof(RectTransform), typeof(Canvas));
            var text = CreateTmp("OutcomeText", _root.transform);
            text.text = "stale";
            var view = _root.AddComponent<BattleOutcomeTextView>();
            SetField(view, "_text", text);

            for (var i = 0; i < 6; i++)
            {
                view.Refresh();
            }

            Assert.That(text.text, Is.EqualTo(string.Empty));
            Assert.That(GetIntProperty(view, "FormatCount"), Is.Zero,
                "Outcome formatter must not run every frame while battle is active/unended.");
        }

        [Test]
        public void StartIconButtonAnimator_SnapsScaleAndGlowAtRest()
        {
            _root = new GameObject("StartBtnPerfRoot", typeof(RectTransform), typeof(Canvas));
            var btnObj = new GameObject("MenuBtn", typeof(RectTransform), typeof(Button));
            btnObj.transform.SetParent(_root.transform, false);
            var iconObj = new GameObject("IconArt", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(btnObj.transform, false);
            var glowObj = new GameObject("Glow", typeof(RectTransform), typeof(Image));
            glowObj.transform.SetParent(btnObj.transform, false);

            var animator = btnObj.AddComponent<StartIconButtonAnimator>();
            var iconImage = iconObj.GetComponent<Image>();
            var glowImage = glowObj.GetComponent<Image>();
            SetField(animator, "_button", btnObj.GetComponent<Button>());
            SetField(animator, "_iconRect", iconImage.rectTransform);
            SetField(animator, "_iconImage", iconImage);
            SetField(animator, "_glowImage", glowImage);
            SetField(animator, "_currentScale", 1.0002f);
            SetField(animator, "_currentGlowAlpha", 0.1402f);
            glowImage.rectTransform.localScale = new Vector3(0.9802f, 0.9802f, 1f);

            typeof(StartIconButtonAnimator)
                .GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(animator, null);

            Assert.That(iconImage.rectTransform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(glowImage.rectTransform.localScale, Is.EqualTo(new Vector3(0.98f, 0.98f, 1f)));
            Assert.That(glowImage.color.a, Is.EqualTo(0.14f).Within(0.0001f));
        }

        [Test]
        public void BattlePlayerInputController_SkipsIdleHighlightRefreshes_AndUpdatesOnStateChange()
        {
            _root = new GameObject("InputHighlightPerfRoot", typeof(RectTransform), typeof(Canvas));
            var bootstrapper = _root.AddComponent<BattleBootstrapper>();
            bootstrapper.enabled = false;
            var provider = JsonCardDefinitionDatabase.FromJson(Resources.Load<TextAsset>("Project333/Data/cards").text).CreateProvider();
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var flow = new BattleFlowController();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(3, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Add(new ResourceSet(3, 3, 3, 5));
            flow.RestoreBattleState(state);
            SetField(bootstrapper, "_battleGateway", new Project333.Runtime.Application.Gateways.LocalBattleGateway(flow));
            SetField(bootstrapper, "_cardDefinitionProvider", provider);
            SetField(bootstrapper, "_sendPlayerActionsToOnlineGateway", false);

            var controller = _root.AddComponent<BattlePlayerInputController>();
            SetField(controller, "_battleBootstrapper", bootstrapper);

            var refreshIfDirty = typeof(BattlePlayerInputController).GetMethod("RefreshHighlightsIfDirty",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(refreshIfDirty, Is.Not.Null);

            refreshIfDirty.Invoke(controller, null);
            var afterFirst = GetIntProperty(controller, "HighlightRefreshCount");
            Assert.That(afterFirst, Is.EqualTo(1));

            for (var i = 0; i < 30; i++)
            {
                refreshIfDirty.Invoke(controller, null);
            }

            Assert.That(GetIntProperty(controller, "HighlightRefreshCount"), Is.EqualTo(1),
                "Idle frames with unchanged battle & input state must not recompute all card/tile highlights.");

            // Resource change immediately triggers a highlight refresh.
            state.Player.Resources.Add(new ResourceSet(0, 0, 0, 1));
            refreshIfDirty.Invoke(controller, null);
            Assert.That(GetIntProperty(controller, "HighlightRefreshCount"), Is.EqualTo(2));

            // Subsequent idle ticks skip again.
            for (var i = 0; i < 10; i++) refreshIfDirty.Invoke(controller, null);
            Assert.That(GetIntProperty(controller, "HighlightRefreshCount"), Is.EqualTo(2));

            // Direct RefreshHighlights() always runs unconditionally.
            controller.RefreshHighlights();
            Assert.That(GetIntProperty(controller, "HighlightRefreshCount"), Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator HandPresenterAndCardTextView_SkipIdleCurvedLayoutSiblingAndVisualRebuilds()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            _root = new GameObject("HandPerfRoot", typeof(RectTransform), typeof(Canvas));
            var canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var handRoot = new GameObject("HandRoot", typeof(RectTransform));
            handRoot.transform.SetParent(_root.transform, false);
            var presenter = _root.AddComponent<HandPresenter>();
            SetField(presenter, "_handRoot", handRoot.transform);
            presenter.RebuildCardRegistry();

            var hand = new HandState();
            hand.Add("Goblin");
            hand.Add("SkeletonArcher");
            hand.Add("ManaPond");
            presenter.Present(hand, spellPower: 0);
            yield return PlayerLoopFrames.Next(3);

            var card0 = presenter.HandCardViews[0].GetComponent<HandCardTextView>();
            var layoutCountAtRest = GetIntProperty(presenter, "CurvedLayoutComputeCount");
            var siblingWritesAtRest = GetIntProperty(card0, "SiblingIndexWriteCount");
            var visualRebuildsAtRest = GetIntProperty(card0, "RuntimeVisualRebuildCount");

            yield return PlayerLoopFrames.Next(10);

            Assert.That(GetIntProperty(presenter, "CurvedLayoutComputeCount"), Is.EqualTo(layoutCountAtRest),
                "Idle 60 fps ticks must not recompute hand fan layout every frame.");
            Assert.That(GetIntProperty(card0, "SiblingIndexWriteCount"), Is.EqualTo(siblingWritesAtRest),
                "Idle ticks must not call SetSiblingIndex when sibling order is unchanged.");
            Assert.That(GetIntProperty(card0, "RuntimeVisualRebuildCount"), Is.EqualTo(visualRebuildsAtRest),
                "Idle ticks must not rewrite Shadow/Outline/StatOverlay on steady-state hand cards.");

            // Expanding the hand must immediately recompute curved layout.
            presenter.SetExpanded(true);
            yield return PlayerLoopFrames.Next(2);
            Assert.That(GetIntProperty(presenter, "CurvedLayoutComputeCount"), Is.GreaterThan(layoutCountAtRest));

            // Changing highlight state must immediately rebuild card visual.
            presenter.HandCardViews[0].SetHighlight(BattleHighlightState.Selected);
            yield return PlayerLoopFrames.Next(2);
            Assert.That(GetIntProperty(card0, "RuntimeVisualRebuildCount"), Is.GreaterThan(visualRebuildsAtRest));
        }

        [UnityTest]
        public IEnumerator TileTextView_EmptyTileSkipsRedundantClearVisual_AndFloatingPopupsReusePool()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            InvokeStatic(typeof(TileTextView), "ResetFloatingPopupPoolStatsForTests");
            _root = new GameObject("EmptyTileAndPopupPerfRoot", typeof(RectTransform), typeof(Canvas));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var tileObj = new GameObject("Tile", typeof(RectTransform));
            tileObj.transform.SetParent(_root.transform, false);
            var tileView = tileObj.AddComponent<TileView>();
            tileView.Configure(PlayerId.Player, 0, 0);
            var tileTextView = tileObj.AddComponent<TileTextView>();
            var tileText = CreateTmp("TileText", tileObj.transform);
            SetField(tileTextView, "_tileView", tileView);
            SetField(tileTextView, "_text", tileText);
            SetField(tileTextView, "_valuePopupDuration", 0.05f);

            tileTextView.SetTile("P(0,0)", string.Empty, false);
            yield return PlayerLoopFrames.Next(2);
            var clearCountAfterInit = GetIntProperty(tileTextView, "ClearVisualExecutionCount");

            for (var i = 0; i < 15; i++) tileTextView.Refresh();
            yield return PlayerLoopFrames.Next(5);
            Assert.That(GetIntProperty(tileTextView, "ClearVisualExecutionCount"), Is.EqualTo(clearCountAfterInit),
                "Already-empty tile must not re-run ClearVisual on every 60 fps frame.");

            // Trigger 3 sequential popups and verify pool reuse instead of Destroy + new GameObject every hit.
            for (var i = 0; i < 3; i++)
            {
                tileTextView.QueueFloatingValuePopup(10 + i, isHealing: false);
                yield return new WaitForSecondsRealtime(0.09f);
            }

            Assert.That(GetStaticIntProperty(typeof(TileTextView), "FloatingPopupCreateCount"), Is.EqualTo(1),
                "Sequential floating popups must allocate once and reuse the pooled TMP_Text.");
            Assert.That(GetStaticIntProperty(typeof(TileTextView), "FloatingPopupReuseCount"), Is.EqualTo(2),
                "Subsequent floating popups must be acquired from the pool.");
            InvokeStatic(typeof(TileTextView), "ResetFloatingPopupPoolStatsForTests");
        }

        [Test]
        public void CombatLogTextView_SkipsRedundantCompactRowRebuildsWhenUnchanged()
        {
            _root = new GameObject("CombatLogPerfRoot", typeof(RectTransform), typeof(Canvas));
            var bootstrapper = _root.AddComponent<BattleBootstrapper>();
            bootstrapper.enabled = false;
            var textGo = new GameObject("LogText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(_root.transform, false);
            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.font = CardFaceTmpResources.CardFontAsset;
            ((RectTransform)textGo.transform).sizeDelta = new Vector2(360f, 160f);

            var view = _root.AddComponent<CombatLogTextView>();
            SetField(view, "_text", tmp);
            view.BindHistorySource(bootstrapper);

            var entries = new System.Collections.Generic.List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto { Sequence = 1, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Goblin" },
                new BattleCombatLogEntryDto { Sequence = 2, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.AI, SourceCardId = "OrcWarrior" }
            };
            typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(bootstrapper, new object[] { entries });

            view.SetLog(bootstrapper.CombatLogText);
            var firstBuildCount = GetIntProperty(view, "CompactRowRebuildCount");
            Assert.That(firstBuildCount, Is.EqualTo(1));

            for (var i = 0; i < 12; i++)
            {
                view.SetLog(bootstrapper.CombatLogText);
            }

            Assert.That(GetIntProperty(view, "CompactRowRebuildCount"), Is.EqualTo(1),
                "Repeated SetLog calls with unchanged entries, settings and layout must skip rebuilding compact rows.");

            entries.Add(new BattleCombatLogEntryDto { Sequence = 3, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "ManaPond" });
            typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(bootstrapper, new object[] { entries });
            view.SetLog(bootstrapper.CombatLogText);
            Assert.That(GetIntProperty(view, "CompactRowRebuildCount"), Is.EqualTo(2),
                "Adding a new combat log entry must immediately trigger a compact row rebuild.");
        }

        [Test]
        public void CombatLogTextView_Trimmed99RowAppend_ReusesSurvivingRowsByStableKeyWithoutRebindingAll()
        {
            _root = new GameObject("CombatLogTrimReuseRoot", typeof(RectTransform), typeof(Canvas));
            var bootstrapper = _root.AddComponent<BattleBootstrapper>();
            bootstrapper.enabled = false;
            var textGo = new GameObject("LogText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(_root.transform, false);
            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.font = CardFaceTmpResources.CardFontAsset;
            ((RectTransform)textGo.transform).sizeDelta = new Vector2(360f, 160f);

            var view = _root.AddComponent<CombatLogTextView>();
            SetField(view, "_text", tmp);
            view.BindHistorySource(bootstrapper);

            var entries = new System.Collections.Generic.List<BattleCombatLogEntryDto>();
            for (var i = 1; i <= 99; i++)
            {
                entries.Add(new BattleCombatLogEntryDto
                {
                    Sequence = i,
                    EntryType = BattleCombatLogEntryType.UnitSummoned,
                    SourceOwnerId = i % 2 == 0 ? PlayerId.AI : PlayerId.Player,
                    SourceCardId = i % 2 == 0 ? "OrcWarrior" : "Goblin"
                });
            }

            var replaceMethod = typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", BindingFlags.Instance | BindingFlags.NonPublic);
            replaceMethod.Invoke(bootstrapper, new object[] { entries });
            view.SetLog(bootstrapper.CombatLogText);

            var pool = GetField<System.Collections.Generic.List<CombatLogRowItemView>>(view, "_rowPool");
            var bindsBefore = 0;
            for (var i = 0; i < pool.Count; i++) bindsBefore += pool[i].BindCount;

            // Append entry #100 and drop entry #1 (simulating a full 99-entry combat log).
            entries.RemoveAt(0);
            entries.Add(new BattleCombatLogEntryDto
            {
                Sequence = 100,
                EntryType = BattleCombatLogEntryType.UnitSummoned,
                SourceOwnerId = PlayerId.Player,
                SourceCardId = "ManaPond"
            });
            replaceMethod.Invoke(bootstrapper, new object[] { entries });
            view.SetLog(bootstrapper.CombatLogText);

            var bindsAfter = 0;
            for (var i = 0; i < pool.Count; i++) bindsAfter += pool[i].BindCount;
            Assert.That(bindsAfter - bindsBefore, Is.EqualTo(1),
                "Appending to a 99-row combat log must reuse all 98 surviving rows by StableKey and only Bind the 1 new row.");
        }

        [Test]
        public void TileTargetPulse_SharesSingleMaterialAcrossMultipleTiles()
        {
            _root = new GameObject("PulseShareRoot", typeof(RectTransform), typeof(Canvas));
            var tileA = new GameObject("TileA", typeof(RectTransform), typeof(Image));
            tileA.transform.SetParent(_root.transform, false);
            var tileB = new GameObject("TileB", typeof(RectTransform), typeof(Image));
            tileB.transform.SetParent(_root.transform, false);

            var pulseA = TileTargetPulse.Create(tileA.GetComponent<Image>());
            var pulseB = TileTargetPulse.Create(tileB.GetComponent<Image>());
            var matProp = typeof(TileTargetPulse).GetProperty("ActiveMaterial", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            var matA = matProp.GetValue(pulseA) as Material;
            var matB = matProp.GetValue(pulseB) as Material;

            Assert.That(matA, Is.Not.Null);
            Assert.That(ReferenceEquals(matA, matB), Is.True,
                "All TileTargetPulse instances must share one Material instead of allocating per-tile materials.");
        }

        [UnityTest]
        public IEnumerator BoardPresenterAndOpponentHand_CacheEdgeQueriesAndIdleLayout()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            _root = new GameObject("BoardEdgeCacheRoot", typeof(RectTransform), typeof(Canvas));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var pRoot = new GameObject("PlayerBoard", typeof(RectTransform));
            pRoot.transform.SetParent(_root.transform, false);
            var aRoot = new GameObject("AiBoard", typeof(RectTransform));
            aRoot.transform.SetParent(_root.transform, false);

            TileTextView CreateTile(Transform parent, string name, float x)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var tv = go.AddComponent<TileView>();
                var ttv = go.AddComponent<TileTextView>();
                var bg = new GameObject("TileBackground", typeof(RectTransform), typeof(Image));
                bg.transform.SetParent(go.transform, false);
                ((RectTransform)bg.transform).anchoredPosition = new Vector2(x, 0f);
                ((RectTransform)bg.transform).sizeDelta = new Vector2(100f, 100f);
                var txt = CreateTmp("TileText", go.transform);
                SetField(ttv, "_tileView", tv);
                SetField(ttv, "_text", txt);
                return ttv;
            }

            CreateTile(pRoot.transform, "PTile0", -300f);
            CreateTile(aRoot.transform, "ATile0", 300f);

            var board = _root.AddComponent<BoardPresenter>();
            SetField(board, "_playerBoardRoot", pRoot.transform);
            SetField(board, "_aiBoardRoot", aRoot.transform);
            SetField(board, "_useResponsiveLayout", true);
            board.ApplyResponsiveLayoutNow();

            var oppHand = _root.AddComponent<OpponentHandPresenter>();
            oppHand.PresentCount(5);

            yield return PlayerLoopFrames.Next(3);
            var scansAtRest = GetIntProperty(board, "TileEdgeScanCount");
            var oppLayoutsAtRest = GetIntProperty(oppHand, "ApplyLayoutFullCount");

            yield return PlayerLoopFrames.Next(10);
            Assert.That(GetIntProperty(board, "TileEdgeScanCount"), Is.EqualTo(scansAtRest),
                "Responsive board edge queries must reuse cached world positions across idle frames.");
            Assert.That(GetIntProperty(oppHand, "ApplyLayoutFullCount"), Is.EqualTo(oppLayoutsAtRest),
                "Idle OpponentHandPresenter must skip full fan layout recalculations.");
        }

        [Test]
        public void TrapStatusMarker_SkipsRedundantWritesWhenCountAndFontUnchanged()
        {
            _root = new GameObject("TrapMarkerPerfRoot", typeof(RectTransform), typeof(Canvas));
            var markerObj = new GameObject("Marker", typeof(RectTransform));
            markerObj.transform.SetParent(_root.transform, false);
            var markerType = typeof(TileTextView).Assembly.GetType("Project333.Runtime.Presentation.Battle.TrapStatusMarker");
            Assert.That(markerType, Is.Not.Null);
            var marker = markerObj.AddComponent(markerType);
            var presentMethod = markerType.GetMethod("Present", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            var font = CardFaceTmpResources.CardFontAsset;

            presentMethod.Invoke(marker, new object[] { 2, font });
            Assert.That(GetIntProperty(marker, "PresentWriteCount"), Is.EqualTo(1));

            for (var i = 0; i < 10; i++)
            {
                presentMethod.Invoke(marker, new object[] { 2, font });
            }

            Assert.That(GetIntProperty(marker, "PresentWriteCount"), Is.EqualTo(1),
                "Unchanged trap count and font must not rewrite RectTransform or allocate strings every frame.");

            presentMethod.Invoke(marker, new object[] { 3, font });
            Assert.That(GetIntProperty(marker, "PresentWriteCount"), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator TileTextView_CachesSpellPowerPerOwnerPerFrame_AndRefreshesImmediatelyOnBoardPresent()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            InvokeStatic(typeof(TileTextView), "ResetSpellPowerCacheForTests");

            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(4, PlayerId.Player, PhaseType.Main);

            var circle = new BuildingState("sp-circle", "MagicAmplificationCircle", PlayerId.Player, new TileCoord(0, 1),
                canAttack: false, attack: 0, maxHp: 10, spellPower: 10);
            state.PlayerBoard.Place(circle.Position, circle);

            var magicUnits = new UnitState[4];
            for (var col = 0; col < 4; col++)
            {
                magicUnits[col] = new UnitState("p-mag-" + col, "BlueDragon", PlayerId.Player, new TileCoord(col, 0),
                    AttackType.Ranged, attack: 20, maxHp: 50, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                    damageType: DamageType.Magic);
                state.PlayerBoard.Place(magicUnits[col].Position, magicUnits[col]);
            }

            var aiMagicUnits = new UnitState[3];
            for (var col = 0; col < 3; col++)
            {
                aiMagicUnits[col] = new UnitState("a-mag-" + col, "Ignis", PlayerId.AI, new TileCoord(col, 0),
                    AttackType.Ranged, attack: 15, maxHp: 30, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                    damageType: DamageType.Magic);
                state.AIBoard.Place(aiMagicUnits[col].Position, aiMagicUnits[col]);
            }

            _root = new GameObject("SpellPowerCacheRoot", typeof(RectTransform), typeof(Canvas));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var pRoot = new GameObject("PlayerBoard", typeof(RectTransform));
            pRoot.transform.SetParent(_root.transform, false);
            var aRoot = new GameObject("AiBoard", typeof(RectTransform));
            aRoot.transform.SetParent(_root.transform, false);

            var pTiles = new TileTextView[10];
            var aTiles = new TileTextView[10];
            for (var i = 0; i < 10; i++)
            {
                pTiles[i] = CreateBoundStatTile(pRoot.transform, "PT_" + i);
                aTiles[i] = CreateBoundStatTile(aRoot.transform, "AT_" + i);
            }

            var board = _root.AddComponent<BoardPresenter>();
            SetField(board, "_playerBoardRoot", pRoot.transform);
            SetField(board, "_aiBoardRoot", aRoot.transform);
            SetField(board, "_useResponsiveLayout", false);
            board.RebuildTileRegistry();

            InvokeStatic(typeof(TileTextView), "ResetSpellPowerCacheForTests");
            board.Present(state);
            var scansAfterPresent = GetStaticIntProperty(typeof(TileTextView), "SpellPowerScanCount");
            Assert.That(scansAfterPresent, Is.EqualTo(2),
                "BoardPresenter.Present with 4 Player + 3 AI magic units must scan SpellPower only once per owner (2 total, not 7).");

            for (var i = 0; i < 4; i++)
            {
                var tv = FindTileAtCoord(pTiles, magicUnits[i].Position);
                var atkTmp = GetField<TMP_Text>(tv, "_occupantStatAttackText");
                Assert.That(atkTmp.text, Is.EqualTo("30"));
                Assert.That(atkTmp.color, Is.EqualTo(TileTextView.SpellPowerStatTextColor));
            }

            // Advance 3 PlayMode frames: each frame must scan at most 1x per owner (<= 2/frame across 7 magic units).
            yield return PlayerLoopFrames.Next();
            var scansBeforeIdle = GetStaticIntProperty(typeof(TileTextView), "SpellPowerScanCount");
            yield return PlayerLoopFrames.Next(3);
            var scansDeltaIdle = GetStaticIntProperty(typeof(TileTextView), "SpellPowerScanCount") - scansBeforeIdle;
            Assert.That(scansDeltaIdle, Is.LessThanOrEqualTo(6),
                "3 idle frames across 7 magic units must run at most 2 SpellPower scans/frame (<=6 total, vs 21 uncached).");

            // Draining MagicAmplificationCircle followed by BoardPresenter.Present in the SAME frame must immediately update all 4 units.
            circle.IsDrained = true;
            var scansBeforeDrain = GetStaticIntProperty(typeof(TileTextView), "SpellPowerScanCount");
            board.Present(state);
            Assert.That(GetStaticIntProperty(typeof(TileTextView), "SpellPowerScanCount") - scansBeforeDrain, Is.EqualTo(2));
            for (var i = 0; i < 4; i++)
            {
                var tv = FindTileAtCoord(pTiles, magicUnits[i].Position);
                var atkTmp = GetField<TMP_Text>(tv, "_occupantStatAttackText");
                Assert.That(atkTmp.text, Is.EqualTo("20"));
                Assert.That(atkTmp.color, Is.EqualTo(Color.white));
            }
        }

        private static TileTextView FindTileAtCoord(TileTextView[] tiles, TileCoord coord)
        {
            for (var i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] != null && tiles[i].GetComponent<TileView>().Coord.Equals(coord))
                {
                    return tiles[i];
                }
            }

            return null;
        }

        [Test]
        public void CombatLogCompactRowIncrementalBuilder_MatchesFullBuildExactly_AndReusesUnchangedTurnSegments()
        {
            var builder = new CombatLogCompactRowIncrementalBuilder();
            var entries = new System.Collections.Generic.List<BattleCombatLogEntryDto>();
            var seq = 1L;
            entries.Add(new BattleCombatLogEntryDto
            {
                Sequence = seq++,
                EntryType = BattleCombatLogEntryType.BattleStarted,
                SourceOwnerId = PlayerId.Player
            });

            for (var turn = 1; turn <= 12; turn++)
            {
                var owner = turn % 2 == 1 ? PlayerId.Player : PlayerId.AI;
                var opp = owner == PlayerId.Player ? PlayerId.AI : PlayerId.Player;
                entries.Add(new BattleCombatLogEntryDto
                {
                    Sequence = seq++,
                    TurnNumber = turn,
                    EntryType = BattleCombatLogEntryType.TurnStarted,
                    SourceOwnerId = owner
                });
                entries.Add(new BattleCombatLogEntryDto
                {
                    Sequence = seq++,
                    TurnNumber = turn,
                    EntryType = BattleCombatLogEntryType.CardDrawn,
                    SourceOwnerId = owner,
                    Amount = 1
                });
                entries.Add(new BattleCombatLogEntryDto
                {
                    Sequence = seq++,
                    TurnNumber = turn,
                    EntryType = BattleCombatLogEntryType.CardDrawn,
                    SourceOwnerId = owner,
                    Amount = 1
                });
                entries.Add(new BattleCombatLogEntryDto
                {
                    Sequence = seq++,
                    TurnNumber = turn,
                    EntryType = BattleCombatLogEntryType.UnitSummoned,
                    SourceOwnerId = owner,
                    SourceCardId = "Goblin"
                });
                entries.Add(new BattleCombatLogEntryDto
                {
                    Sequence = seq++,
                    TurnNumber = turn,
                    EntryType = BattleCombatLogEntryType.Attack,
                    SourceOwnerId = owner,
                    SourceCardId = "Goblin",
                    TargetOwnerId = opp,
                    TargetCardId = "Master",
                    AttackType = AttackType.Melee,
                    DamageType = DamageType.Physical,
                    HasCounterattack = true,
                    SourceHpHistory = new System.Collections.Generic.List<int> { 20, 17 },
                    TargetHpHistory = new System.Collections.Generic.List<int> { 300, 280 }
                });
            }

            string ResolveName(string id) => id;
            bool IsPower(string id) => id == "PowerPlant";
            var collapsed = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

            // 1) Initial build matches full BuildRows exactly.
            var inc1 = builder.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            var full1 = CombatLogCompactRowModel.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            AssertCompactRowsEqual(full1, inc1);
            var builtAfterInit = GetIntProperty(builder, "SegmentsBuiltCount");
            Assert.That(builtAfterInit, Is.EqualTo(13)); // BattleStarted + 12 turns

            // 2) Append 1 new action to latest turn: 12 prior segments reused, only 1 segment rebuilt!
            var reusedBeforeAppend = GetIntProperty(builder, "SegmentsReusedCount");
            var builtBeforeAppend = GetIntProperty(builder, "SegmentsBuiltCount");
            entries.Add(new BattleCombatLogEntryDto
            {
                Sequence = seq++,
                TurnNumber = 12,
                EntryType = BattleCombatLogEntryType.UnitSummoned,
                SourceOwnerId = PlayerId.AI,
                SourceCardId = "OrcWarrior"
            });
            var inc2 = builder.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            var full2 = CombatLogCompactRowModel.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            AssertCompactRowsEqual(full2, inc2);
            Assert.That(GetIntProperty(builder, "SegmentsReusedCount") - reusedBeforeAppend, Is.EqualTo(12));
            Assert.That(GetIntProperty(builder, "SegmentsBuiltCount") - builtBeforeAppend, Is.EqualTo(1));

            // 3) Trim oldest entry & append new entry (rolling 99-cap window): middle turns reused with exact shifted SourceIndex!
            var reusedBeforeTrim = GetIntProperty(builder, "SegmentsReusedCount");
            var builtBeforeTrim = GetIntProperty(builder, "SegmentsBuiltCount");
            entries.RemoveAt(0); // drops BattleStarted
            entries.RemoveAt(0); // drops Turn 1 TurnStarted -> Turn 1 becomes partial leading segment
            entries.Add(new BattleCombatLogEntryDto
            {
                Sequence = seq++,
                TurnNumber = 13,
                EntryType = BattleCombatLogEntryType.TurnStarted,
                SourceOwnerId = PlayerId.Player
            });
            var inc3 = builder.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            var full3 = CombatLogCompactRowModel.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            AssertCompactRowsEqual(full3, inc3);
            Assert.That(GetIntProperty(builder, "SegmentsReusedCount") - reusedBeforeTrim, Is.EqualTo(11),
                "Turns 2..12 must all be reused with shifted SourceIndex when oldest entries are trimmed.");
            Assert.That(GetIntProperty(builder, "SegmentsBuiltCount") - builtBeforeTrim, Is.EqualTo(2),
                "Only the trimmed leading segment and new Turn 13 segment should rebuild.");

            // 4) Toggling collapse on Turn 4 must rebuild ZERO segments!
            var builtBeforeCollapse = GetIntProperty(builder, "SegmentsBuiltCount");
            collapsed.Add("turn:4:1");
            var inc4 = builder.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            var full4 = CombatLogCompactRowModel.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            AssertCompactRowsEqual(full4, inc4);
            Assert.That(GetIntProperty(builder, "SegmentsBuiltCount"), Is.EqualTo(builtBeforeCollapse),
                "Toggling turn collapse must reuse all cached segments without rebuilding.");

            // 5) Language change invalidates cache cleanly and matches English full build.
            After333Localization.ResetForTests(GameLanguage.English);
            var inc5 = builder.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            var full5 = CombatLogCompactRowModel.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            AssertCompactRowsEqual(full5, inc5);

            // 6) In-place mutation of an entry is detected by fingerprint and rebuilt accurately.
            entries[entries.Count - 2].SourceCardId = "BlueDragon";
            var inc6 = builder.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            var full6 = CombatLogCompactRowModel.BuildRows(entries, Array.Empty<string>(), ResolveName, IsPower, collapsed);
            AssertCompactRowsEqual(full6, inc6);
        }

        private static TileTextView CreateBoundStatTile(Transform parent, string name)
        {
            var tileObj = new GameObject(name, typeof(RectTransform));
            tileObj.transform.SetParent(parent, false);
            var tv = tileObj.AddComponent<TileView>();
            var ttv = tileObj.AddComponent<TileTextView>();
            var bg = new GameObject("TileBackground", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(tileObj.transform, false);
            ((RectTransform)bg.transform).sizeDelta = new Vector2(120f, 120f);
            var txt = CreateTmp("TileText", tileObj.transform);
            SetField(ttv, "_tileView", tv);
            SetField(ttv, "_text", txt);
            SetField(ttv, "_showHuanShuStatusIcon", false);
            var onTileChanged = GetField<TileView.TileChangedEvent>(tv, "_onTileChanged");
            onTileChanged.AddListener(ttv.SetTile);
            return ttv;
        }

        private static void AssertCompactRowsEqual(
            System.Collections.Generic.IReadOnlyList<CombatLogCompactRowModel> expected,
            System.Collections.Generic.IReadOnlyList<CombatLogCompactRowModel> actual)
        {
            Assert.That(actual.Count, Is.EqualTo(expected.Count), "Compact row count mismatch.");
            for (var i = 0; i < expected.Count; i++)
            {
                var e = expected[i];
                var a = actual[i];
                Assert.That(a.Kind, Is.EqualTo(e.Kind), $"Row {i} Kind");
                Assert.That(a.Owner, Is.EqualTo(e.Owner), $"Row {i} Owner");
                Assert.That(a.Tone, Is.EqualTo(e.Tone), $"Row {i} Tone");
                Assert.That(a.Icon, Is.EqualTo(e.Icon), $"Row {i} Icon");
                Assert.That(a.PrimaryText, Is.EqualTo(e.PrimaryText), $"Row {i} PrimaryText");
                Assert.That(a.SecondaryText, Is.EqualTo(e.SecondaryText), $"Row {i} SecondaryText");
                Assert.That(a.SourceBadgeText, Is.EqualTo(e.SourceBadgeText), $"Row {i} SourceBadgeText");
                Assert.That(a.BadgeText, Is.EqualTo(e.BadgeText), $"Row {i} BadgeText");
                Assert.That(a.IsSubRow, Is.EqualTo(e.IsSubRow), $"Row {i} IsSubRow");
                Assert.That(a.IsKeyEvent, Is.EqualTo(e.IsKeyEvent), $"Row {i} IsKeyEvent");
                Assert.That(a.IsTurnCollapsed, Is.EqualTo(e.IsTurnCollapsed), $"Row {i} IsTurnCollapsed");
                Assert.That(a.CollapsedSummaryText, Is.EqualTo(e.CollapsedSummaryText), $"Row {i} CollapsedSummaryText");
                Assert.That(a.SourceIndex, Is.EqualTo(e.SourceIndex), $"Row {i} SourceIndex");
                Assert.That(a.StableKey, Is.EqualTo(e.StableKey), $"Row {i} StableKey");
                Assert.That(a.TurnGroupKey, Is.EqualTo(e.TurnGroupKey), $"Row {i} TurnGroupKey");
                Assert.That(a.HasHoldPreview, Is.EqualTo(e.HasHoldPreview), $"Row {i} HasHoldPreview");
                Assert.That(a.LocateRuntimeIds, Is.EqualTo(e.LocateRuntimeIds), $"Row {i} LocateRuntimeIds");
            }
        }

        private static TMP_Text CreateTmp(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            return go.GetComponent<TMP_Text>();
        }

        private static int GetIntProperty(object instance, string name)
        {
            var prop = instance.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(prop, Is.Not.Null, $"Property {name} not found on {instance.GetType().Name}.");
            return (int)prop.GetValue(instance);
        }

        private static int GetStaticIntProperty(Type type, string name)
        {
            var prop = type.GetProperty(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(prop, Is.Not.Null, $"Static property {name} not found on {type.Name}.");
            return (int)prop.GetValue(null);
        }

        private static void InvokeStatic(Type type, string methodName, params object[] args)
        {
            var method = type.GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Static method {methodName} not found on {type.Name}.");
            method.Invoke(null, args);
        }

        private static T GetField<T>(object instance, string name)
        {
            var field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(field, Is.Not.Null, $"Field {name} not found on {instance.GetType().Name}.");
            return (T)field.GetValue(instance);
        }

        private static void SetField(object instance, string name, object value)
        {
            var field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(field, Is.Not.Null, $"Field {name} not found on {instance.GetType().Name}.");
            field.SetValue(instance, value);
        }
    }
}
