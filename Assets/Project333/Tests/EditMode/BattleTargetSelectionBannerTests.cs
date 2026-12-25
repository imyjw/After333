using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class BattleTargetSelectionBannerTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();
        private GameLanguage _originalLanguage;

        [SetUp]
        public void SetUp()
        {
            _originalLanguage = After333Localization.CurrentLanguage;
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
            After333Localization.SetLanguage(_originalLanguage, persist: false);
        }

        [Test]
        public void PromptText_ResolvesExactKoreanAndEnglishCopyForDeployAndActiveCards()
        {
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(BattleTargetSelectionBannerView.ResolveTitle(BattleTargetSelectionKind.Deploy, NecronomiconRules.CardId),
                Is.EqualTo("네크로노미콘 · 출정"));
            Assert.That(BattleTargetSelectionBannerView.ResolveBody(BattleTargetSelectionKind.Deploy, NecronomiconRules.CardId),
                Is.EqualTo("소생을 부여할 유닛을 선택하세요."));

            Assert.That(BattleTargetSelectionBannerView.ResolveTitle(BattleTargetSelectionKind.Deploy, AssassinRules.CardId),
                Is.EqualTo("살수 · 출정"));
            Assert.That(BattleTargetSelectionBannerView.ResolveBody(BattleTargetSelectionKind.Deploy, AssassinRules.CardId),
                Is.EqualTo("10의 물리 데미지를 입힐 유닛을 선택하세요."));

            Assert.That(BattleTargetSelectionBannerView.ResolveTitle(BattleTargetSelectionKind.Deploy, MasterAssassinRules.CardId),
                Is.EqualTo("살문주 · 출정"));
            Assert.That(BattleTargetSelectionBannerView.ResolveBody(BattleTargetSelectionKind.Deploy, MasterAssassinRules.CardId),
                Is.EqualTo("30의 물리 데미지를 입힐 유닛을 선택하세요."));

            Assert.That(BattleTargetSelectionBannerView.ResolveTitle(BattleTargetSelectionKind.Active, GigaFactoryRules.CardId),
                Is.EqualTo("기가 팩토리 · 액티브"));
            Assert.That(BattleTargetSelectionBannerView.ResolveBody(BattleTargetSelectionKind.Active, GigaFactoryRules.CardId),
                Is.EqualTo("복사할 아군 기계 종족 유닛을 선택하세요."));
            Assert.That(BattleTargetSelectionBannerView.ResolveCancelHint(), Is.EqualTo("다른 곳을 누르면 취소됩니다"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(BattleTargetSelectionBannerView.ResolveTitle(BattleTargetSelectionKind.Deploy, NecronomiconRules.CardId),
                Is.EqualTo("Necronomicon · Deploy"));
            Assert.That(BattleTargetSelectionBannerView.ResolveBody(BattleTargetSelectionKind.Deploy, NecronomiconRules.CardId),
                Is.EqualTo("Select a unit to grant Revive."));
            Assert.That(BattleTargetSelectionBannerView.ResolveTitle(BattleTargetSelectionKind.Deploy, AssassinRules.CardId),
                Is.EqualTo("Assassin · Deploy"));
            Assert.That(BattleTargetSelectionBannerView.ResolveBody(BattleTargetSelectionKind.Deploy, AssassinRules.CardId),
                Is.EqualTo("Select a unit to deal 10 physical damage."));
            Assert.That(BattleTargetSelectionBannerView.ResolveTitle(BattleTargetSelectionKind.Active, GigaFactoryRules.CardId),
                Is.EqualTo("Giga Factory · Active"));
            Assert.That(BattleTargetSelectionBannerView.ResolveBody(BattleTargetSelectionKind.Active, GigaFactoryRules.CardId),
                Is.EqualTo("Choose an allied Machine unit to copy."));
            Assert.That(BattleTargetSelectionBannerView.ResolveCancelHint(), Is.EqualTo("Tap elsewhere to cancel"));
        }

        [Test]
        public void BannerView_UpdatesTextLiveOnLanguageSwitch_AndNeverBlocksRaycasts()
        {
            var canvasObj = Track(new GameObject("BannerCanvas", typeof(RectTransform), typeof(Canvas)));
            ((RectTransform)canvasObj.transform).sizeDelta = new Vector2(1920f, 1080f);
            var banner = BattleTargetSelectionBannerView.Create(canvasObj.transform, null);

            banner.Show(BattleTargetSelectionKind.Deploy, NecronomiconRules.CardId);
            Assert.That(banner.IsVisible, Is.True);
            Assert.That(banner.TitleTextValue, Is.EqualTo("네크로노미콘 · 출정"));
            Assert.That(banner.BodyTextValue, Is.EqualTo("소생을 부여할 유닛을 선택하세요."));
            Assert.That(banner.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), Is.True,
                "Banner must be non-raycasted so it never blocks tiles or background cancel clicks.");

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(banner.TitleTextValue, Is.EqualTo("Necronomicon · Deploy"));
            Assert.That(banner.BodyTextValue, Is.EqualTo("Select a unit to grant Revive."));
            Assert.That(banner.CancelHintTextValue, Is.EqualTo("Tap elsewhere to cancel"));

            banner.Hide();
            Assert.That(banner.IsVisible, Is.False);
        }

        [Test]
        public void RealBattleScene_DeployAndActiveSelection_ShowPersistentCenterBannerAndCancelOnAnyNonTarget()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Battle_VSlice.unity");
            try
            {
                var controller = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BattlePlayerInputController>(true)).First();
                var bootstrapper = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BattleBootstrapper>(true)).First();
                var board = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BoardPresenter>(true)).First();
                var hand = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<HandPresenter>(true)).First();

                var flow = CreateFlowInMainPhase(out var provider);
                SetField(bootstrapper, "_battleFlowController", flow);
                SetField(bootstrapper, "_battleGateway", new LocalBattleGateway(flow));
                SetField(bootstrapper, "_cardDefinitionProvider", provider);
                SetField(bootstrapper, "_sendPlayerActionsToOnlineGateway", false);
                SetField(controller, "_battleBootstrapper", bootstrapper);
                SetField(controller, "_boardPresenter", board);
                SetField(controller, "_handPresenter", hand);
                controller.RebindViews();

                var state = flow.CurrentBattleState;
                state.Player.Resources.Add(new ResourceSet(10, 10, 10, 10));

                // 1) Necronomicon Deploy target selection
                var allyGoblin = new UnitState("ally-goblin", "goblin", PlayerId.Player, new TileCoord(0, 0),
                    AttackType.Melee, 5, 20, true, true, 1);
                state.PlayerBoard.Place(allyGoblin.Position, allyGoblin);
                state.Player.Hand.Add(NecronomiconRules.CardId);
                var necroRuntimeId = state.Player.Hand.Cards[state.Player.Hand.Count - 1].RuntimeId;

                var entered = (bool)Invoke(controller, "TryBeginDeployTargetSelection",
                    state, NecronomiconRules.CardId, necroRuntimeId, 0, PlayerId.Player, new TileCoord(2, 1));
                Assert.That(entered, Is.True);
                Assert.That(controller.IsDeployTargetSelectionMode, Is.True);
                Assert.That(controller.TargetSelectionBanner, Is.Not.Null);
                Assert.That(controller.TargetSelectionBanner.IsVisible, Is.True);
                Assert.That(controller.TargetSelectionBanner.TitleTextValue, Is.EqualTo("네크로노미콘 · 출정"));
                Assert.That(controller.TargetSelectionBanner.BodyTextValue, Is.EqualTo("소생을 부여할 유닛을 선택하세요."));

                // Clicking background cancels Deploy and hides banner
                Invoke(controller, "TryClearCardSelectionFromPointerTarget", new object[] { null });
                Assert.That(controller.IsDeployTargetSelectionMode, Is.False);
                Assert.That(controller.TargetSelectionBanner.IsVisible, Is.False);

                // Re-enter Deploy with Assassin -> clicking a hand card cancels cleanly without expanding hand
                state.Player.Hand.Add(AssassinRules.CardId);
                var assassinRuntimeId = state.Player.Hand.Cards[state.Player.Hand.Count - 1].RuntimeId;
                Assert.That((bool)Invoke(controller, "TryBeginDeployTargetSelection",
                    state, AssassinRules.CardId, assassinRuntimeId, 1, PlayerId.Player, new TileCoord(1, 0)), Is.True);
                Assert.That(controller.TargetSelectionBanner.IsVisible, Is.True);
                Assert.That(controller.TargetSelectionBanner.TitleTextValue, Is.EqualTo("살수 · 출정"));
                Assert.That(controller.TargetSelectionBanner.BodyTextValue, Is.EqualTo("10의 물리 데미지를 입힐 유닛을 선택하세요."));

                var anyHandView = hand.HandCardViews.First(v => v != null);
                Invoke(controller, "HandleHandCardClicked", anyHandView);
                Assert.That(controller.IsDeployTargetSelectionMode, Is.False);
                Assert.That(controller.TargetSelectionBanner.IsVisible, Is.False);
                Assert.That(hand.IsExpanded, Is.False, "Cancelling tap on hand card must not re-expand hand.");

                // 2) Giga Factory Active Effect target selection
                var giga = new BuildingState("giga-1", GigaFactoryRules.CardId, PlayerId.Player, new TileCoord(3, 1), false, 0, 30);
                var robot = new UnitState("robot-1", "A-111", PlayerId.Player, new TileCoord(1, 0),
                    AttackType.Melee, 6, 15, true, true, 1, races: new[] { UnitRace.Robot });
                state.PlayerBoard.Place(giga.Position, giga);
                state.PlayerBoard.Place(robot.Position, robot);
                var gigaTile = board.PlayerTileViews.First(t => t.Coord == giga.Position);
                gigaTile.NotifyClicked();
                var activeButton = gigaTile.GetComponentInChildren<Button>(true);
                Assert.That(activeButton, Is.Not.Null);
                activeButton.onClick.Invoke();

                Assert.That(controller.IsActiveEffectTargetSelectionMode, Is.True);
                Assert.That(controller.TargetSelectionBanner.IsVisible, Is.True);
                Assert.That(controller.TargetSelectionBanner.CurrentKind, Is.EqualTo(BattleTargetSelectionKind.Active));
                Assert.That(controller.TargetSelectionBanner.TitleTextValue, Is.EqualTo("기가 팩토리 · 액티브"));
                Assert.That(controller.TargetSelectionBanner.BodyTextValue, Is.EqualTo("복사할 아군 기계 종족 유닛을 선택하세요."));

                // Clicking background cancels Active target selection and hides banner
                Invoke(controller, "TryClearCardSelectionFromPointerTarget", new object[] { null });
                Assert.That(controller.IsActiveEffectTargetSelectionMode, Is.False);
                Assert.That(controller.TargetSelectionBanner.IsVisible, Is.False);

                // Re-enter Active -> clicking legal Robot executes and hides banner
                gigaTile.NotifyClicked();
                activeButton.onClick.Invoke();
                Assert.That(controller.TargetSelectionBanner.IsVisible, Is.True);
                var robotTile = board.PlayerTileViews.First(t => t.Coord == robot.Position);
                robotTile.NotifyClicked();
                Assert.That(controller.IsActiveEffectTargetSelectionMode, Is.False);
                Assert.That(controller.TargetSelectionBanner.IsVisible, Is.False);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static BattleFlowController CreateFlowInMainPhase(out ICardDefinitionProvider provider)
        {
            var json = Resources.Load<TextAsset>("Project333/Data/cards").text;
            provider = JsonCardDefinitionDatabase.FromJson(json).CreateProvider();
            var flow = new BattleFlowController(
                new BattleSetupService(),
                new MulliganService(),
                new TurnStartService(),
                new BattleCommandProcessor(
                    new PlayCardService(provider),
                    new SpellService(provider),
                    new MoveService(),
                    new AttackService(),
                    new EndTurnService()));
            var deck = Enumerable.Repeat("goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.SetPhase(PhaseType.Main);
            flow.RestoreBattleState(state);
            return flow;
        }

        private T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, Hidden).SetValue(target, value);

        private static object Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Hidden).Invoke(target, args);
    }
}
