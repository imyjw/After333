using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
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
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class BattlePlayerInputControllerTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void ClickingSameHandCardTwice_ClearsCardSelection()
        {
            var controller = CreateControllerWithHand(out var handCardView);

            handCardView.NotifyClicked();
            handCardView.NotifyClicked();

            Assert.That(controller.SelectedCardId, Is.Empty);
            Assert.That(controller.SelectedSlotIndex, Is.EqualTo(-1));
            Assert.That(controller.HasSelectedUnit, Is.False);
            Assert.That(controller.InteractionStatus, Does.Contain("Cancelled hand card selection"));
        }

        [Test]
        public void ClickingHandCard_WhenUnitWasSelected_ClearsUnitSelection()
        {
            var controller = CreateControllerWithHand(out var handCardView);
            SetPrivateField(controller, "_hasSelectedUnit", true);
            SetPrivateField(controller, "_selectedUnitColumn", 2);
            SetPrivateField(controller, "_selectedUnitRow", 1);

            handCardView.NotifyClicked();

            Assert.That(controller.SelectedCardId, Is.EqualTo("sample_firebolt"));
            Assert.That(controller.SelectedSlotIndex, Is.EqualTo(0));
            Assert.That(controller.HasSelectedUnit, Is.False);
        }

        [Test]
        public void ClickingOwnOccupant_WhenCardWasSelected_SwitchesSelectionToOccupant()
        {
            var controller = CreateControllerWithBoardAndBootstrapper(out var tileView);
            SetPrivateField(controller, "_selectedCardId", "sample_firebolt");
            SetPrivateField(controller, "_selectedSlotIndex", 0);

            tileView.NotifyClicked();

            Assert.That(controller.SelectedCardId, Is.Empty);
            Assert.That(controller.SelectedSlotIndex, Is.EqualTo(-1));
            Assert.That(controller.HasSelectedUnit, Is.True);
            Assert.That(controller.SelectedUnitCoord, Is.EqualTo(new TileCoord(2, 1)));
            Assert.That(controller.InteractionStatus, Does.Contain("Selected occupant at (2,1)"));
        }

        [Test]
        public void ClickingBackground_WhenHandCardWasSelected_ClearsCardSelection()
        {
            var controller = CreateControllerWithHand(out var handCardView);
            handCardView.NotifyClicked();

            InvokePrivateMethod(controller, "TryClearCardSelectionFromPointerTarget", new object[] { null });

            Assert.That(controller.SelectedCardId, Is.Empty);
            Assert.That(controller.SelectedSlotIndex, Is.EqualTo(-1));
            Assert.That(controller.InteractionStatus, Does.Contain("selection cleared"));
        }

        [Test]
        public void ClickingButton_WhenHandCardWasSelected_KeepsCardSelection()
        {
            var controller = CreateControllerWithHand(out var handCardView);
            var buttonObject = Track(new GameObject("Button", typeof(RectTransform), typeof(Button)));
            handCardView.NotifyClicked();

            InvokePrivateMethod(controller, "TryClearCardSelectionFromPointerTarget", buttonObject);

            Assert.That(controller.SelectedCardId, Is.EqualTo("sample_firebolt"));
            Assert.That(controller.SelectedSlotIndex, Is.EqualTo(0));
        }

        [Test]
        public void ClickingTile_WhenHandCardWasSelected_KeepsCardSelection()
        {
            var controller = CreateControllerWithHand(out var handCardView);
            var tileObject = Track(new GameObject("Tile"));
            tileObject.AddComponent<TileView>();
            handCardView.NotifyClicked();

            InvokePrivateMethod(controller, "TryClearCardSelectionFromPointerTarget", tileObject);

            Assert.That(controller.SelectedCardId, Is.EqualTo("sample_firebolt"));
            Assert.That(controller.SelectedSlotIndex, Is.EqualTo(0));
        }

        [Test]
        public void ActiveButton_ClickingPlantShowsButton_ActivationConsumesOnceAndHides()
        {
            var controller = CreateControllerWithBoardAndBootstrapper(out var tile);
            var bootstrapper = (BattleBootstrapper)typeof(BattlePlayerInputController)
                .GetField("_battleBootstrapper", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(controller);
            tile.Configure(PlayerId.Player,0,0);
            var state=bootstrapper.CurrentBattleState;
            var plant=new Project333.Runtime.Domain.Cards.BuildingState("active-plant","PowerPlant",
                PlayerId.Player,new TileCoord(0,0),false,0,30);
            state.PlayerBoard.Place(plant.Position,plant);
            tile.NotifyClicked();
            var button=tile.GetComponentInChildren<Button>(true);
            Assert.That(button,Is.Not.Null);
            Assert.That(button.gameObject.activeSelf,Is.True);
            Assert.That(button.GetComponentInChildren<Text>().text,Is.EqualTo("액티브"));
            var frame=Resources.Load<Sprite>(BattlePlayerInputController.ActiveEffectButtonFrameResourcePath);
            Assert.That(frame,Is.Not.Null,"Caption-free end turn button frame.");
            var buttonImage=(Image)button.targetGraphic;
            Assert.That(buttonImage.sprite,Is.SameAs(frame));
            Assert.That(buttonImage.preserveAspect,Is.True);
            Assert.That(buttonImage.color,Is.EqualTo(Color.white));
            var before=state.Player.Resources.Gold;
            button.onClick.Invoke();
            Assert.That(state.Player.Resources.Gold,Is.EqualTo(before-1));
            Assert.That(state.Player.Resources.Power,Is.EqualTo(2));
            Assert.That(button.gameObject.activeSelf,Is.False);
            tile.NotifyClicked();
            Assert.That(button.gameObject.activeSelf,Is.False);
            state.RestoreRuntimeState(state.TurnNumber+2,PlayerId.Player,PhaseType.Main);
            tile.NotifyClicked();
            Assert.That(button.gameObject.activeSelf,Is.True);
            plant.ApplyErasure();
            InvokePrivateMethod(controller,"RefreshActiveEffectButton");
            Assert.That(button.gameObject.activeSelf,Is.False);
        }

        [TestCase(false)][TestCase(true)]
        public void ActiveButton_NoGoldShowsWarningAndCanRetryAfterGainingGold(bool loseGoldAfterSelection)
        {
            var controller = CreateControllerWithBoardAndBootstrapper(out var tile);
            var bootstrapper = (BattleBootstrapper)typeof(BattlePlayerInputController)
                .GetField("_battleBootstrapper", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(controller);
            tile.Configure(PlayerId.Player, 0, 0);
            var state = bootstrapper.CurrentBattleState;
            var plant = new Project333.Runtime.Domain.Cards.BuildingState("no-gold-plant", "PowerPlant",
                PlayerId.Player, tile.Coord, false, 0, 30);
            state.PlayerBoard.Place(tile.Coord, plant);
            if (loseGoldAfterSelection) tile.NotifyClicked();
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            if (!loseGoldAfterSelection) tile.NotifyClicked();
            InvokePrivateMethod(controller, "RefreshActiveEffectButton");
            var button = tile.GetComponentInChildren<Button>(true);
            Assert.That(button, Is.Not.Null);
            Assert.That(button.gameObject.activeSelf && button.interactable, Is.True);
            button.onClick.Invoke();
            Assert.That(controller.InteractionStatus, Is.EqualTo("자원이 부족합니다."));
            var toast = (Text)typeof(BattleBootstrapper).GetField("_onlineErrorToastText", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(bootstrapper);
            Assert.That(toast.text, Does.Contain("자원이 부족합니다."));
            Assert.That(button.gameObject.activeSelf && button.interactable, Is.True);
            Assert.That(plant.LastActiveEffectTurnNumber, Is.EqualTo(-1));
            Assert.That(state.Player.Resources.Power, Is.Zero);
            state.Player.Resources.Add(new Project333.Runtime.Domain.Resources.ResourceSet(0, 0, 0, 1));
            button.onClick.Invoke();
            Assert.That(state.Player.Resources.Gold, Is.Zero);
            Assert.That(state.Player.Resources.Power, Is.EqualTo(2));
            Assert.That(button.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void RealBattleScene_ActiveButtonUsesTileImageRectAndClickableCanvas()
        {
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/Battle_VSlice.unity");
            try
            {
                var controllers=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BattlePlayerInputController>(true));
                var controller=controllers.First();
                var bootstrapper=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BattleBootstrapper>(true)).First();
                var board=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BoardPresenter>(true)).First();
                var flow=CreateFlowControllerInMainPhase();
                SetPrivateField(bootstrapper,"_battleFlowController",flow);
                SetPrivateField(bootstrapper,"_battleGateway",new LocalBattleGateway(flow));
                SetPrivateField(controller,"_battleBootstrapper",bootstrapper);
                SetPrivateField(controller,"_boardPresenter",board);
                controller.RebindViews();
                var tile=board.PlayerTileViews.First(t=>t.Coord==new TileCoord(0,0));
                flow.CurrentBattleState.PlayerBoard.Place(tile.Coord,new Project333.Runtime.Domain.Cards.BuildingState(
                    "real-plant","PowerPlant",PlayerId.Player,tile.Coord,false,0,30));
                tile.NotifyClicked();
                var anchor=tile.GetComponent<TileTextView>().ActiveEffectButtonAnchor;
                Assert.That(anchor,Is.Not.Null);
                var button=anchor.GetComponentInChildren<Button>();
                Assert.That(button,Is.Not.Null);
                Assert.That(button.transform.parent,Is.SameAs(anchor));
                Assert.That(button.GetComponent<Canvas>().overrideSorting,Is.True);
                Assert.That(button.GetComponent<GraphicRaycaster>(),Is.Not.Null);
                Canvas.ForceUpdateCanvases();
                var rect=(RectTransform)button.transform;
                var endTurnRect=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BattleScreenPresenter>(true)).First().TutorialEndTurnRect;
                Assert.That(endTurnRect,Is.Not.Null);
                Assert.That(rect.rect.width,Is.GreaterThan(0));
                Assert.That(rect.rect.height,Is.GreaterThan(0));
                // 2026-11-30: the Active button is the END button's on-screen size times the scene's multiplier.
                var multiplier=(float)typeof(BattlePlayerInputController).GetField("_activeEffectButtonSizeMultiplier",
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(controller);
                Assert.That(multiplier,Is.GreaterThan(1f),"The Active button must be larger than the END button.");
                if (Mathf.Abs(endTurnRect.lossyScale.x) > 0.0001f && Mathf.Abs(rect.lossyScale.x) > 0.0001f)
                {
                    Assert.That(rect.rect.width*Mathf.Abs(rect.lossyScale.x),Is.EqualTo(endTurnRect.rect.width*Mathf.Abs(endTurnRect.lossyScale.x)*multiplier).Within(0.1f));
                    Assert.That(rect.rect.height*Mathf.Abs(rect.lossyScale.y),Is.EqualTo(endTurnRect.rect.height*Mathf.Abs(endTurnRect.lossyScale.y)*multiplier).Within(0.1f));
                }
                else
                {
                    Assert.That(rect.rect.width,Is.EqualTo(endTurnRect.rect.width*multiplier).Within(0.1f));
                    Assert.That(rect.rect.height,Is.EqualTo(endTurnRect.rect.height*multiplier).Within(0.1f));
                }
                button.onClick.Invoke();
                Assert.That(flow.CurrentBattleState.Player.Resources.Power,Is.EqualTo(2));
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        private BattlePlayerInputController CreateControllerWithHand(out HandCardView handCardView)
        {
            var controllerGameObject = Track(new GameObject("BattlePlayerInputController"));
            var controller = controllerGameObject.AddComponent<BattlePlayerInputController>();

            var handPresenterObject = Track(new GameObject("HandPresenter"));
            var handPresenter = handPresenterObject.AddComponent<HandPresenter>();

            var handCardViewObject = Track(new GameObject("HandCard"));
            handCardView = handCardViewObject.AddComponent<HandCardView>();
            handCardView.Configure(0);
            handCardView.Present("sample_firebolt");

            SetPrivateField(handPresenter, "_handCardViews", new[] { handCardView });
            SetPrivateField(controller, "_handPresenter", handPresenter);
            handPresenter.SetExpanded(true); // Existing selection tests start with the hand open.

            controller.RebindViews();
            return controller;
        }

        private BattlePlayerInputController CreateControllerWithBoardAndBootstrapper(out TileView tileView)
        {
            var controllerGameObject = Track(new GameObject("BattlePlayerInputController"));
            var controller = controllerGameObject.AddComponent<BattlePlayerInputController>();

            var boardPresenterObject = Track(new GameObject("BoardPresenter"));
            var boardPresenter = boardPresenterObject.AddComponent<BoardPresenter>();

            var tileObject = Track(new GameObject("PlayerMasterTile"));
            tileView = tileObject.AddComponent<TileView>();
            tileView.Configure(PlayerId.Player, 2, 1);

            SetPrivateField(boardPresenter, "_playerTileViews", new[] { tileView });
            SetPrivateField(boardPresenter, "_aiTileViews", Array.Empty<TileView>());

            var bootstrapperObject = Track(new GameObject("BattleBootstrapper"));
            var bootstrapper = bootstrapperObject.AddComponent<BattleBootstrapper>();
            var battleFlowController = CreateFlowControllerInMainPhase();
            SetPrivateField(bootstrapper, "_battleFlowController", battleFlowController);
            SetPrivateField(bootstrapper, "_battleGateway", new LocalBattleGateway(battleFlowController));

            SetPrivateField(controller, "_battleBootstrapper", bootstrapper);
            SetPrivateField(controller, "_boardPresenter", boardPresenter);

            controller.RebindViews();
            return controller;
        }

        [Test]
        public void EndTurn_LocksButtonAndActionsUntilNextLocalMainPhase()
        {
            var bootstrapper = Track(new GameObject("TurnLock")).AddComponent<BattleBootstrapper>();
            var flow = CreateFlowControllerInMainPhase();
            SetPrivateField(bootstrapper, "_battleFlowController", flow);
            SetPrivateField(bootstrapper, "_battleGateway", new LocalBattleGateway(flow));
            SetPrivateField(bootstrapper, "_autoRunAiTurns", false);
            SetPrivateField(bootstrapper, "_animateAttackSequences", false);
            var presenter = Track(new GameObject("TurnButtonPresenter")).AddComponent<BattleScreenPresenter>();
            var button = Track(new GameObject("EndTurn", typeof(RectTransform), typeof(Image), typeof(Button))).GetComponent<Button>();
            SetPrivateField(presenter, "_battleBootstrapper", bootstrapper);
            SetPrivateField(presenter, "_endTurnButton", button);
            var turn = flow.CurrentBattleState.TurnNumber;
            presenter.EndTurnFromUi();
            Assert.That(button.interactable, Is.False);
            Assert.That(bootstrapper.IsBusy, Is.True);
            presenter.EndTurnFromUi();
            Assert.That(flow.CurrentBattleState.TurnNumber, Is.EqualTo(turn + 1));
            Assert.That(bootstrapper.TryMovePlayerOccupant(new TileCoord(2, 1), new TileCoord(1, 1), out _), Is.False);
            flow.ResolveTurnStart();
            bootstrapper.EndTurn(); // A player click cannot end the AI's turn.
            Assert.That(flow.CurrentBattleState.TurnNumber, Is.EqualTo(turn + 1));
            flow.EndTurn();
            Assert.That(bootstrapper.CanPlayerEndTurn, Is.False);
            flow.ResolveTurnStart();
            InvokePrivateMethod(presenter, "RefreshEndTurnInteractable");
            Assert.That(bootstrapper.IsBusy, Is.False);
            Assert.That(button.interactable, Is.True);
            Assert.That(flow.CurrentBattleState.TurnNumber, Is.EqualTo(turn + 2), "No buffered click runs on unlock.");
        }
        [Test]
        public void EndTurn_HandInspectionRemainsAvailableWhileCommandsStayLocked()
        {
            var controller = CreateControllerWithHand(out var card);
            var bootstrapper = Track(new GameObject("InspectionTurnLock")).AddComponent<BattleBootstrapper>();
            var flow = CreateFlowControllerInMainPhase();
            SetPrivateField(bootstrapper, "_battleFlowController", flow);
            SetPrivateField(bootstrapper, "_battleGateway", new LocalBattleGateway(flow));
            SetPrivateField(bootstrapper, "_autoRunAiTurns", false);
            SetPrivateField(bootstrapper, "_animateAttackSequences", false);
            SetPrivateField(controller, "_battleBootstrapper", bootstrapper);
            bootstrapper.EndTurn();
            Assert.That(bootstrapper.IsBusy, Is.True);
            card.NotifyClicked();
            Assert.That(controller.SelectedCardId, Is.EqualTo(card.CardId));
            InvokePrivateMethod(controller, "HighlightSelectedHandCard");
            Assert.That(card.HighlightState, Is.EqualTo(BattleHighlightState.Selected));
            card.NotifyDragStarted(Vector2.zero);
            Assert.That(typeof(BattlePlayerInputController).GetField("_isDraggingCard", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller), Is.False);
            var pos = new TileCoord(2, 1);
            Assert.That(bootstrapper.TryUsePlayerCardOnTile(card.CardId, PlayerId.AI, pos, out _), Is.False);
            Assert.That(bootstrapper.TryAttackWithPlayerOccupant(pos, pos, out _), Is.False);
            Assert.That(bootstrapper.TryMovePlayerOccupant(pos, new TileCoord(1,1), out _), Is.False);
            Assert.That(bootstrapper.TryActivatePlayerEffect(pos, "master", out _), Is.False);
            card.NotifyClicked();
            Assert.That(controller.SelectedCardId, Is.Empty);
        }

        [Test]
        public void CompactHand_FirstClickOnlyExpands_ThenCardCanBeSelected()
        {
            var controller = CreateControllerWithHand(out var card);
            var hand = (HandPresenter)typeof(BattlePlayerInputController).GetField("_handPresenter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller);
            hand.SetExpanded(false);
            card.NotifyClicked();
            Assert.That(hand.IsExpanded, Is.True);
            Assert.That(controller.SelectedCardId, Is.Empty);
            card.NotifyClicked();
            Assert.That(controller.SelectedCardId, Is.EqualTo(card.CardId));
        }

        [Test]
        public void OutsideClick_CollapsesAfterDispatch_WhileHandPressAndDragDoNot()
        {
            var controller = CreateControllerWithHand(out var card);
            var hand = (HandPresenter)typeof(BattlePlayerInputController).GetField("_handPresenter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller);
            card.NotifyClicked();
            SetPrivateField(controller, "_isTrackingBackgroundDeselectPointer", true);
            SetPrivateField(controller, "_backgroundDeselectPointerId", -1);
            SetPrivateField(controller, "_backgroundDeselectPointerStartedOverPreservingTarget", true); // Board/button consumes its click first.
            InvokePrivateMethod(controller, "EndBackgroundDeselectPointer", -1, Vector2.zero);
            Assert.That(hand.IsExpanded, Is.True);
            Assert.That(controller.SelectedCardId, Is.EqualTo(card.CardId));
            InvokePrivateMethod(controller, "ApplyQueuedHandCollapse");
            Assert.That(hand.IsExpanded, Is.False);
            Assert.That(controller.SelectedCardId, Is.Empty);
            hand.SetExpanded(true);
            SetPrivateField(controller, "_isTrackingBackgroundDeselectPointer", true);
            SetPrivateField(controller, "_backgroundDeselectPointerId", -1);
            SetPrivateField(controller, "_backgroundPointerStartedOverHandPreservingTarget", true);
            InvokePrivateMethod(controller, "EndBackgroundDeselectPointer", -1, Vector2.zero);
            InvokePrivateMethod(controller, "ApplyQueuedHandCollapse");
            Assert.That(hand.IsExpanded, Is.True);
            SetPrivateField(controller, "_isTrackingBackgroundDeselectPointer", true);
            SetPrivateField(controller, "_backgroundDeselectPointerId", -1);
            SetPrivateField(controller, "_backgroundDeselectPointerMovedTooFar", true);
            InvokePrivateMethod(controller, "EndBackgroundDeselectPointer", -1, Vector2.zero);
            InvokePrivateMethod(controller, "ApplyQueuedHandCollapse");
            Assert.That(hand.IsExpanded, Is.True);
        }

        [TestCase(PlayerId.Player, true)]
        [TestCase(PlayerId.AI, true)]
        public void HandCollapse_BothTileSidesAndDetachedSurfacesPreserveExpansion(PlayerId owner, bool expected)
        {
            var tile = Track(new GameObject("Tile")).AddComponent<TileView>();
            tile.Configure(owner, 0, 0);
            var child = new GameObject("TileImage");
            child.transform.SetParent(tile.transform);
            Assert.That(PreservesHand(child), Is.EqualTo(expected));
            var surface = Track(new GameObject("DetachedSurface")).AddComponent<TileLongPressRelay>();
            surface.Initialize(null, tile);
            Assert.That(PreservesHand(surface.gameObject), Is.EqualTo(expected));
        }

        [Test]
        public void HandCollapse_OnlyEndTurnAndGearButtonsAreRegistered()
        {
            var root = Track(new GameObject("Presenter"));
            root.SetActive(false);
            var presenter = root.AddComponent<BattleScreenPresenter>();
            var endTurn = Track(new GameObject("EndTurn", typeof(RectTransform), typeof(Button))).GetComponent<Button>();
            SetPrivateField(presenter, "_endTurnButton", endTurn);
            SetPrivateField(presenter, "_endTurnButtonVisualVersion", 1);
            InvokePrivateMethod(presenter, "ApplyEndTurnButtonVisual");
            Assert.That(PreservesHand(endTurn.gameObject), Is.True);
            var caption = new GameObject("Caption");
            caption.transform.SetParent(endTurn.transform);
            Assert.That(PreservesHand(caption), Is.True);

            var settingsRoot = Track(new GameObject("Settings", typeof(RectTransform)));
            settingsRoot.SetActive(false);
            var settings = settingsRoot.AddComponent<Project333.Runtime.Presentation.Settings.GlobalSettingsMenuController>();
            SetPrivateField(settings, "_safeAreaRoot", settingsRoot.GetComponent<RectTransform>());
            InvokePrivateMethod(settings, "EnsureGearButton");
            var gear = settingsRoot.GetComponentsInChildren<PreserveExpandedHand>(true).Single();
            Assert.That(PreservesHand(gear.gameObject), Is.True);
            var otherButton = Track(new GameObject("OtherButton", typeof(RectTransform), typeof(Button)));
            Assert.That(PreservesHand(otherButton), Is.False);
            Assert.That(PreservesHand(null), Is.False);
        }

        [TestCase(-1)]
        [TestCase(0)]
        public void HandCollapse_PreservedPointerDownSurvivesChangedReleaseTarget_ThenResets(int pointerId)
        {
            var controller = CreateControllerWithHand(out var card);
            var hand = (HandPresenter)typeof(BattlePlayerInputController).GetField("_handPresenter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller);
            SetPrivateField(controller, "_isTrackingBackgroundDeselectPointer", true);
            SetPrivateField(controller, "_backgroundDeselectPointerId", pointerId);
            SetPrivateField(controller, "_backgroundPointerStartedOverHandPreservingTarget", true);
            // Opening settings changes the top release target; the original press still wins.
            InvokePrivateMethod(controller, "EndBackgroundDeselectPointer", pointerId, Vector2.zero);
            InvokePrivateMethod(controller, "ApplyQueuedHandCollapse");
            Assert.That(hand.IsExpanded, Is.True);
            SetPrivateField(controller, "_isTrackingBackgroundDeselectPointer", true);
            SetPrivateField(controller, "_backgroundDeselectPointerId", pointerId);
            InvokePrivateMethod(controller, "EndBackgroundDeselectPointer", pointerId, Vector2.zero);
            InvokePrivateMethod(controller, "ApplyQueuedHandCollapse");
            Assert.That(hand.IsExpanded, Is.False);
        }

        private static bool PreservesHand(GameObject target) =>
            (bool)typeof(BattlePlayerInputController).GetMethod("IsHandExpansionPreservingTarget", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { target });

        [Test]
        public void HandDrag_CollapsesThenReopensOnReturnAndCanLeaveAgainWithoutFlicker()
        {
            var input = CreateControllerWithHand(out var card);
            var hand = (HandPresenter)typeof(BattlePlayerInputController).GetField("_handPresenter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(input);
            var h = Mathf.Max(1f, Screen.height);
            var start = new Vector2(500, h * 0.15f);
            card.NotifyDragStarted(start);
            Assert.That(hand.IsExpanded, Is.False);
            Assert.That(input.SelectedCardId, Is.EqualTo(card.CardId));
            card.NotifyDragged(new Vector2(500, h * 0.45f));
            Assert.That(hand.IsExpanded, Is.False);
            card.NotifyDragged(new Vector2(500, h * 0.25f));
            Assert.That(hand.IsExpanded, Is.True);
            card.NotifyDragged(new Vector2(500, h * 0.315f));
            Assert.That(hand.IsExpanded, Is.True, "Separate thresholds prevent flicker after returning.");
            card.NotifyDragged(new Vector2(500, h * 0.36f));
            Assert.That(hand.IsExpanded, Is.False);
            card.NotifyDragEnded(new Vector2(500, h * 0.20f));
            Assert.That(hand.IsExpanded, Is.True);
            Assert.That(input.SelectedCardId, Is.Empty);
        }

        [TestCase("cancel")]
        [TestCase("clear")]
        [TestCase("disable")]
        public void InterruptedHandDrag_RestoresExpandedHand(string reason)
        {
            var input = CreateControllerWithHand(out var card);
            var hand = (HandPresenter)typeof(BattlePlayerInputController).GetField("_handPresenter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(input);
            card.NotifyDragStarted(new Vector2(500, 100));
            Assert.That(hand.IsExpanded, Is.False);
            if (reason == "cancel") card.NotifyDragCancelled();
            else if (reason == "clear") input.ClearSelection();
            else InvokePrivateMethod(input, "OnDisable");
            Assert.That(hand.IsExpanded, Is.True);
            Assert.That(input.SelectedCardId, Is.Empty);
            Assert.That((bool)typeof(BattlePlayerInputController).GetField("_isDraggingCard", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(input), Is.False);
            card.NotifyDragEnded(new Vector2(500, 400));
            Assert.That(hand.IsExpanded, Is.True, "Late release cannot collapse or submit the cancelled gesture.");
        }

        [Test]
        public void CompactHand_FirstDragOnlyExpandsAndDoesNotStartCardUse()
        {
            var input = CreateControllerWithHand(out var card);
            var hand = (HandPresenter)typeof(BattlePlayerInputController).GetField("_handPresenter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(input);
            hand.SetExpanded(false);
            card.NotifyDragStarted(new Vector2(500, 100));
            card.NotifyDragged(new Vector2(500, 400));
            card.NotifyDragEnded(new Vector2(500, 400));
            Assert.That(hand.IsExpanded, Is.True);
            Assert.That(string.IsNullOrEmpty(input.SelectedCardId), Is.True);
        }

        [Test]
        public void ReturningHandDrag_HonorsCenterGapHorizontalBoundsInsteadOfExpandingOverSideTiles()
        {
            var input = CreateControllerWithHand(out var card);
            var hand = (HandPresenter)typeof(BattlePlayerInputController).GetField("_handPresenter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(input);
            var h = Mathf.Max(1f, Screen.height);
            card.NotifyDragStarted(new Vector2(500, h * 0.35f));
            SetPrivateField(input, "_hasDragReturnHorizontalBounds", true);
            SetPrivateField(input, "_dragReturnHorizontalBounds", new Vector2(300, 700));
            // Low side tiles on both left (player) and right (opponent) never re-expand the hand.
            card.NotifyDragged(new Vector2(250, h * 0.12f));
            Assert.That(hand.IsExpanded, Is.False, "Low player-side tile is outside the center gap.");
            card.NotifyDragged(new Vector2(750, h * 0.12f));
            Assert.That(hand.IsExpanded, Is.False, "Low opponent-side tile is outside the center gap.");
            // Moving back inside the center gap under 30% height re-expands the hand.
            card.NotifyDragged(new Vector2(500, h * 0.25f));
            Assert.That(hand.IsExpanded, Is.True);
            // Moving horizontally back onto a side tile immediately collapses again even under 30% height.
            card.NotifyDragged(new Vector2(280, h * 0.25f));
            Assert.That(hand.IsExpanded, Is.False);
            card.NotifyDragCancelled();
        }

        [Test]
        public void ReturningHandDrag_LegalHoveredTileTakesPriorityOverReturnZone()
        {
            var input = CreateControllerWithHand(out var card);
            var hand = (HandPresenter)typeof(BattlePlayerInputController).GetField("_handPresenter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(input);
            var h = Mathf.Max(1f, Screen.height);
            var tileHost = new GameObject("LegalHoveredTile");
            _createdObjects.Add(tileHost);
            var tileView = tileHost.AddComponent<TileView>();
            tileView.Configure(PlayerId.Player, 4, 0);

            card.NotifyDragStarted(new Vector2(500, h * 0.15f));
            SetPrivateField(input, "_hasDragReturnHorizontalBounds", true);
            SetPrivateField(input, "_dragReturnHorizontalBounds", new Vector2(300, 700));
            card.NotifyDragged(new Vector2(500, h * 0.45f));
            Assert.That(hand.IsExpanded, Is.False);

            // Even inside the center gap below 30% height, a legal hovered tile prevents re-expansion.
            SetPrivateField(input, "_dragHoveredTileView", tileView);
            InvokePrivateMethod(input, "UpdateDraggedHandExpansion", new Vector2(500, h * 0.20f));
            Assert.That(hand.IsExpanded, Is.False);
            Assert.That(GetPrivateField<bool>(input, "_dragReturnedToHand"), Is.False);
            Assert.That(GetPrivateField<TileView>(input, "_dragHoveredTileView"), Is.SameAs(tileView));

            // Clearing the hovered tile inside the return zone allows normal return expansion.
            SetPrivateField(input, "_dragHoveredTileView", (TileView)null);
            InvokePrivateMethod(input, "UpdateDraggedHandExpansion", new Vector2(500, h * 0.20f));
            Assert.That(hand.IsExpanded, Is.True);
            Assert.That(GetPrivateField<bool>(input, "_dragReturnedToHand"), Is.True);
            card.NotifyDragCancelled();
        }

        [Test]
        public void BoardPresenter_CenterGapHorizontalScreenBoundsMatchesEmptyCorridorBetweenBoards()
        {
            var canvasObj = new GameObject("BoardCenterGapCanvas", typeof(RectTransform), typeof(Canvas));
            _createdObjects.Add(canvasObj);
            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var boardObj = new GameObject("BoardCenterGapPresenter");
            boardObj.SetActive(false);
            _createdObjects.Add(boardObj);
            var board = boardObj.AddComponent<BoardPresenter>();
            SetPrivateField(board, "_useResponsiveLayout", false);

            TileView CreatePlacedTile(string name, PlayerId owner, int col, int row, float centerX, float width)
            {
                var host = new GameObject(name, typeof(RectTransform));
                host.transform.SetParent(canvasObj.transform, false);
                var rect = (RectTransform)host.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(width, 100f);
                rect.anchoredPosition = new Vector2(centerX, 200f);
                var tile = host.AddComponent<TileView>();
                tile.Configure(owner, col, row);
                var textView = host.AddComponent<TileTextView>();
                SetPrivateField(textView, "_interactionSurfaceRoot", rect);
                return tile;
            }

            var playerTile = CreatePlacedTile("PlayerFront", PlayerId.Player, 4, 0, centerX: 350f, width: 100f); // right edge = 400
            var aiTile = CreatePlacedTile("AiFront", PlayerId.AI, 0, 0, centerX: 750f, width: 100f);             // left edge = 700
            SetPrivateField(board, "_playerTileViews", new[] { playerTile });
            SetPrivateField(board, "_aiTileViews", new[] { aiTile });
            Canvas.ForceUpdateCanvases();

            Assert.That(board.TryGetCenterGapHorizontalScreenBounds(out var bounds), Is.True);
            Assert.That(bounds.x, Is.EqualTo(400f).Within(1f));
            Assert.That(bounds.y, Is.EqualTo(700f).Within(1f));
        }

        [Test]
        public void TapThenTapAttack_StillExecutesAttackAndClearsSelection()
        {
            var controller = CreateControllerWithFullBoard(out var bootstrapper, out var playerTiles, out var aiTiles);
            var state = bootstrapper.CurrentBattleState;
            var attacker = new UnitState(
                "tap-attacker",
                "Goblin",
                PlayerId.Player,
                new TileCoord(1, 0),
                AttackType.Melee,
                attack: 6,
                maxHp: 12,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0)
            {
                HasSummoningSickness = false,
            };
            var defender = new UnitState(
                "tap-defender",
                "EnemyGoblin",
                PlayerId.AI,
                new TileCoord(1, 0),
                AttackType.Melee,
                attack: 2,
                maxHp: 20,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0);
            state.PlayerBoard.Place(attacker.Position, attacker);
            state.AIBoard.Place(defender.Position, defender);

            var sourceTile = FindBoardTile(playerTiles, attacker.Position);
            var targetTile = FindBoardTile(aiTiles, defender.Position);
            sourceTile.NotifyClicked();
            Assert.That(controller.HasSelectedUnit, Is.True);
            Assert.That(controller.SelectedUnitCoord, Is.EqualTo(attacker.Position));

            targetTile.NotifyClicked();

            Assert.That(defender.CurrentHp, Is.EqualTo(14));
            Assert.That(attacker.RemainingAttacksThisTurn, Is.EqualTo(0));
            Assert.That(controller.HasSelectedUnit, Is.False);
        }

        [Test]
        public void DragToAttack_HighlightsTargetsAndExecutesAttackOnEnemyOccupantRelease()
        {
            var controller = CreateControllerWithFullBoard(out var bootstrapper, out var playerTiles, out var aiTiles);
            var state = bootstrapper.CurrentBattleState;
            var attacker = new UnitState(
                "drag-attacker",
                "Goblin",
                PlayerId.Player,
                new TileCoord(1, 0),
                AttackType.Melee,
                attack: 7,
                maxHp: 12,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0)
            {
                HasSummoningSickness = false,
            };
            var enemyFront = new UnitState(
                "drag-defender",
                "EnemyFront",
                PlayerId.AI,
                new TileCoord(2, 0),
                AttackType.Melee,
                attack: 2,
                maxHp: 20,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0);
            state.PlayerBoard.Place(attacker.Position, attacker);
            state.AIBoard.Place(enemyFront.Position, enemyFront);

            var sourceTile = FindBoardTile(playerTiles, attacker.Position);
            var allyEmptyTile = FindBoardTile(playerTiles, new TileCoord(0, 0));
            var enemyFrontTile = FindBoardTile(aiTiles, enemyFront.Position);
            var enemyMasterTile = FindBoardTile(aiTiles, new TileCoord(2, 1));

            sourceTile.NotifyDragStarted(TileScreenPoint(sourceTile));

            Assert.That(sourceTile.HighlightState, Is.EqualTo(BattleHighlightState.Selected));
            Assert.That(enemyFrontTile.HighlightState, Is.EqualTo(BattleHighlightState.AttackTarget));
            Assert.That(enemyMasterTile.HighlightState, Is.EqualTo(BattleHighlightState.None));
            Assert.That(allyEmptyTile.HighlightState, Is.EqualTo(BattleHighlightState.MoveTarget), "Own empty tiles are drag move targets.");

            sourceTile.NotifyDragged(TileScreenPoint(enemyFrontTile));
            Assert.That(enemyFrontTile.HighlightState, Is.EqualTo(BattleHighlightState.DragHoverTarget));

            // Back-row master is guarded by enemy frontline, so hovering it does not gain DragHoverTarget.
            sourceTile.NotifyDragged(TileScreenPoint(enemyMasterTile));
            Assert.That(enemyMasterTile.HighlightState, Is.EqualTo(BattleHighlightState.None));
            Assert.That(enemyFrontTile.HighlightState, Is.EqualTo(BattleHighlightState.AttackTarget));

            sourceTile.NotifyDragged(TileScreenPoint(enemyFrontTile));
            sourceTile.NotifyDragEnded(TileScreenPoint(enemyFrontTile));

            Assert.That(enemyFront.CurrentHp, Is.EqualTo(13));
            Assert.That(attacker.RemainingAttacksThisTurn, Is.EqualTo(0));
            Assert.That(controller.HasSelectedUnit, Is.False);
            Assert.That(sourceTile.HighlightState, Is.EqualTo(BattleHighlightState.None));
            Assert.That(enemyFrontTile.HighlightState, Is.EqualTo(BattleHighlightState.None));
        }

        [TestCase("empty_enemy")]
        [TestCase("off_board")]
        public void DragToAttack_ReleasedWithoutEnemyOccupant_CancelsCleanlyWithoutBlockingTapAttack(string releaseCase)
        {
            var controller = CreateControllerWithFullBoard(out var bootstrapper, out var playerTiles, out var aiTiles);
            var state = bootstrapper.CurrentBattleState;
            var attacker = new UnitState(
                "cancel-drag-attacker",
                "Goblin",
                PlayerId.Player,
                new TileCoord(1, 0),
                AttackType.Melee,
                attack: 5,
                maxHp: 12,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0)
            {
                HasSummoningSickness = false,
            };
            var defender = new UnitState(
                "cancel-drag-defender",
                "EnemyGoblin",
                PlayerId.AI,
                new TileCoord(1, 0),
                AttackType.Melee,
                attack: 2,
                maxHp: 20,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0);
            state.PlayerBoard.Place(attacker.Position, attacker);
            state.AIBoard.Place(defender.Position, defender);

            var sourceTile = FindBoardTile(playerTiles, attacker.Position);
            var releasePoint = releaseCase switch
            {
                "empty_enemy" => TileScreenPoint(FindBoardTile(aiTiles, new TileCoord(4, 1))),
                _ => new Vector2(-500f, -500f),
            };

            sourceTile.NotifyDragStarted(TileScreenPoint(sourceTile));
            sourceTile.NotifyDragged(releasePoint);
            sourceTile.NotifyDragEnded(releasePoint);

            Assert.That(defender.CurrentHp, Is.EqualTo(20));
            Assert.That(attacker.RemainingAttacksThisTurn, Is.EqualTo(1));
            Assert.That(controller.HasSelectedUnit, Is.False);
            Assert.That(sourceTile.HighlightState, Is.EqualTo(BattleHighlightState.None));

            // Subsequent tap-then-tap attack still works normally.
            sourceTile.NotifyClicked();
            FindBoardTile(aiTiles, defender.Position).NotifyClicked();
            Assert.That(defender.CurrentHp, Is.EqualTo(15));
        }

        [Test]
        public void DragToOwnTile_MovesToEmptyTileAndSwapsOnlyWithMovableOccupant()
        {
            var controller = CreateControllerWithFullBoard(out var bootstrapper, out var playerTiles, out _);
            var state = bootstrapper.CurrentBattleState;
            // Summoning sickness blocks attacking but not moving, so the drag must still start.
            var mover = new UnitState("drag-mover", "Goblin", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee,
                attack: 5, maxHp: 12, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            var partner = new UnitState("drag-partner", "Goblin", PlayerId.Player, new TileCoord(3, 0), AttackType.Melee,
                attack: 5, maxHp: 12, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            var building = new BuildingState("drag-building-block", "ManaPond", PlayerId.Player, new TileCoord(4, 0),
                canAttack: false, attack: 0, maxHp: 10);
            state.PlayerBoard.Place(mover.Position, mover);
            state.PlayerBoard.Place(partner.Position, partner);
            state.PlayerBoard.Place(building.Position, building);

            void Drag(TileCoord from, TileCoord to)
            {
                var source = FindBoardTile(playerTiles, from);
                var target = TileScreenPoint(FindBoardTile(playerTiles, to));
                source.NotifyDragStarted(TileScreenPoint(source));
                source.NotifyDragged(target);
                if (from == new TileCoord(1, 0) && to == new TileCoord(0, 0))
                {
                    Assert.That(FindBoardTile(playerTiles, to).HighlightState, Is.EqualTo(BattleHighlightState.DragHoverTarget));
                    Assert.That(FindBoardTile(playerTiles, partner.Position).HighlightState, Is.EqualTo(BattleHighlightState.SwapTarget));
                    Assert.That(FindBoardTile(playerTiles, building.Position).HighlightState, Is.EqualTo(BattleHighlightState.None));
                }
                source.NotifyDragEnded(target);
            }

            Drag(new TileCoord(1, 0), new TileCoord(0, 0));
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(0, 0)), Is.SameAs(mover), "Empty own tile: move.");
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(1, 0)), Is.Null);
            Assert.That(controller.HasSelectedUnit, Is.False);

            Drag(new TileCoord(0, 0), partner.Position);
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(3, 0)), Is.SameAs(mover), "Movable occupant: swap.");
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(0, 0)), Is.SameAs(partner));

            Drag(new TileCoord(3, 0), building.Position);
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(3, 0)), Is.SameAs(mover), "Immovable building: no swap.");
            Assert.That(state.PlayerBoard.GetOccupant(building.Position), Is.SameAs(building));
        }

        [TestCase("summoning_sickness")]
        [TestCase("building")]
        [TestCase("ai_turn")]
        [TestCase("busy")]
        public void DragToAttack_WhenAttackerCannotAttack_DoesNotStartDragOrAttack(string blockedReason)
        {
            var controller = CreateControllerWithFullBoard(out var bootstrapper, out var playerTiles, out var aiTiles);
            var state = bootstrapper.CurrentBattleState;
            OccupantState sourceOccupant;
            if (blockedReason == "building")
            {
                sourceOccupant = new BuildingState(
                    "drag-building",
                    "ManaPond",
                    PlayerId.Player,
                    new TileCoord(0, 0),
                    canAttack: false,
                    attack: 0,
                    maxHp: 10);
            }
            else
            {
                var unit = new UnitState(
                    "drag-blocked-unit",
                    "Goblin",
                    PlayerId.Player,
                    new TileCoord(0, 0),
                    AttackType.Melee,
                    attack: 5,
                    maxHp: 12,
                    canMove: true,
                    isScience: false,
                    sciencePowerUpkeep: 0);
                if (blockedReason != "summoning_sickness")
                {
                    unit.HasSummoningSickness = false;
                }

                sourceOccupant = unit;
            }

            var defender = new UnitState(
                "blocked-drag-defender",
                "EnemyGoblin",
                PlayerId.AI,
                new TileCoord(0, 0),
                AttackType.Melee,
                attack: 2,
                maxHp: 20,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0);
            state.PlayerBoard.Place(sourceOccupant.Position, sourceOccupant);
            state.AIBoard.Place(defender.Position, defender);

            if (blockedReason == "ai_turn")
            {
                state.RestoreRuntimeState(state.TurnNumber + 1, PlayerId.AI, PhaseType.Main);
            }
            else if (blockedReason == "busy")
            {
                SetPrivateField(bootstrapper, "_isBusy", true);
            }

            var sourceTile = FindBoardTile(playerTiles, sourceOccupant.Position);
            var targetTile = FindBoardTile(aiTiles, defender.Position);
            sourceTile.NotifyDragStarted(TileScreenPoint(sourceTile));
            sourceTile.NotifyDragged(TileScreenPoint(targetTile));
            sourceTile.NotifyDragEnded(TileScreenPoint(targetTile));

            Assert.That(defender.CurrentHp, Is.EqualTo(20));
            Assert.That(controller.HasSelectedUnit, Is.False);
            Assert.That(targetTile.HighlightState, Is.EqualTo(BattleHighlightState.None));
        }

        [Test]
        public void TileLongPressRelay_ForwardsLeftDragToAttack_SuppressesPostDragClick_AndPreservesLaterTap()
        {
            var controller = CreateControllerWithFullBoard(out var bootstrapper, out var playerTiles, out var aiTiles);
            var state = bootstrapper.CurrentBattleState;
            var attacker = new UnitState(
                "relay-attacker",
                "Goblin",
                PlayerId.Player,
                new TileCoord(1, 0),
                AttackType.Melee,
                attack: 6,
                maxHp: 12,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0)
            {
                HasSummoningSickness = false,
            };
            var defender = new UnitState(
                "relay-defender",
                "EnemyGoblin",
                PlayerId.AI,
                new TileCoord(1, 0),
                AttackType.Melee,
                attack: 2,
                maxHp: 20,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0);
            state.PlayerBoard.Place(attacker.Position, attacker);
            state.AIBoard.Place(defender.Position, defender);

            var sourceTile = FindBoardTile(playerTiles, attacker.Position);
            var targetTile = FindBoardTile(aiTiles, defender.Position);
            var relay = sourceTile.gameObject.AddComponent<TileLongPressRelay>();
            relay.Initialize(sourceTile.GetComponent<TileTextView>(), sourceTile);
            var previewReleasedCount = 0;
            relay.PreviewReleased += _ => previewReleasedCount += 1;

            var eventSystemObject = Track(new GameObject("EventSystem", typeof(EventSystem)));
            var eventSystem = eventSystemObject.GetComponent<EventSystem>();

            // Right-button drag does not trigger attack drag.
            var rightDragData = new PointerEventData(eventSystem)
            {
                button = PointerEventData.InputButton.Right,
                position = TileScreenPoint(sourceTile),
            };
            relay.OnBeginDrag(rightDragData);
            relay.OnEndDrag(new PointerEventData(eventSystem)
            {
                button = PointerEventData.InputButton.Right,
                position = TileScreenPoint(targetTile),
            });
            Assert.That(defender.CurrentHp, Is.EqualTo(20));

            // Left-button press-hold-then-drag completes attack, cancels preview release, and suppresses trailing click.
            var leftDownData = new PointerEventData(eventSystem)
            {
                button = PointerEventData.InputButton.Left,
                position = TileScreenPoint(sourceTile),
            };
            relay.OnPointerDown(leftDownData);
            SetPrivateField(relay, "_pointerDown", true);
            SetPrivateField(relay, "_previewShown", true);
            relay.OnBeginDrag(leftDownData);
            relay.OnDrag(new PointerEventData(eventSystem)
            {
                button = PointerEventData.InputButton.Left,
                position = TileScreenPoint(targetTile),
            });
            relay.OnPointerUp(new PointerEventData(eventSystem)
            {
                button = PointerEventData.InputButton.Left,
                position = TileScreenPoint(targetTile),
            });
            relay.OnEndDrag(new PointerEventData(eventSystem)
            {
                button = PointerEventData.InputButton.Left,
                position = TileScreenPoint(targetTile),
            });
            relay.OnPointerClick(new PointerEventData(eventSystem)
            {
                button = PointerEventData.InputButton.Left,
                position = TileScreenPoint(sourceTile),
            });

            Assert.That(previewReleasedCount, Is.Zero);
            Assert.That(defender.CurrentHp, Is.EqualTo(14));
            Assert.That(controller.HasSelectedUnit, Is.False);

            // A fresh tap (PointerDown -> PointerUp -> PointerClick without drag) selects the tile normally.
            var tapData = new PointerEventData(eventSystem)
            {
                button = PointerEventData.InputButton.Left,
                position = TileScreenPoint(sourceTile),
            };
            relay.OnPointerDown(tapData);
            relay.OnPointerUp(tapData);
            relay.OnPointerClick(tapData);

            Assert.That(controller.HasSelectedUnit, Is.True);
            Assert.That(controller.SelectedUnitCoord, Is.EqualTo(attacker.Position));
        }

        [Test]
        public void DragToAttack_ShowsAnimatedRedParabolicArrowFromSourceToPointer_AndHidesOnEndOrCancel()
        {
            var controller = CreateControllerWithFullBoard(out var bootstrapper, out var playerTiles, out var aiTiles);
            var state = bootstrapper.CurrentBattleState;
            var attacker = new UnitState(
                "arrow-attacker",
                "Goblin",
                PlayerId.Player,
                new TileCoord(1, 0),
                AttackType.Melee,
                attack: 6,
                maxHp: 12,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0)
            {
                HasSummoningSickness = false,
            };
            var defender = new UnitState(
                "arrow-defender",
                "EnemyGoblin",
                PlayerId.AI,
                new TileCoord(2, 0),
                AttackType.Melee,
                attack: 2,
                maxHp: 20,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0);
            state.PlayerBoard.Place(attacker.Position, attacker);
            state.AIBoard.Place(defender.Position, defender);

            var sourceTile = FindBoardTile(playerTiles, attacker.Position);
            var targetTile = FindBoardTile(aiTiles, defender.Position);
            var targetPoint = TileScreenPoint(targetTile);

            sourceTile.NotifyDragStarted(TileScreenPoint(sourceTile));
            var arrowView = controller.GetComponentInChildren<DragAttackArrowView>(true);
            Assert.That(arrowView, Is.Not.Null);
            Assert.That(arrowView.IsVisible, Is.True);

            sourceTile.NotifyDragged(targetPoint);
            var linearMidY = (arrowView.StartLocalPoint.y + arrowView.EndLocalPoint.y) * 0.5f;
            Assert.That(arrowView.SegmentPoolCount, Is.GreaterThanOrEqualTo(8));
            Assert.That(arrowView.EndLocalPoint.x, Is.GreaterThan(arrowView.StartLocalPoint.x));
            Assert.That(arrowView.ApexLocalPoint.y, Is.GreaterThan(linearMidY + 20f));
            Assert.That(arrowView.CurrentArrowHeadColor.r, Is.GreaterThan(0.8f));
            Assert.That(arrowView.CurrentArrowHeadColor.g, Is.LessThan(0.5f));
            Assert.That(arrowView.CurrentArrowHeadColor.b, Is.LessThan(0.5f));

            arrowView.RefreshAnimation(1.0f);
            var phaseAtOneSecond = arrowView.AnimationPhase;
            arrowView.RefreshAnimation(1.35f);
            Assert.That(arrowView.AnimationPhase, Is.Not.EqualTo(phaseAtOneSecond).Within(0.01f));

            var canvasGroup = arrowView.GetComponentInChildren<CanvasGroup>(true);
            Assert.That(canvasGroup, Is.Not.Null);
            Assert.That(canvasGroup.blocksRaycasts, Is.False);
            Assert.That(arrowView.GetComponentsInChildren<Image>(true).All(img => !img.raycastTarget), Is.True);

            sourceTile.NotifyDragCancelled();
            Assert.That(arrowView.IsVisible, Is.False);
            Assert.That(defender.CurrentHp, Is.EqualTo(20));

            sourceTile.NotifyDragStarted(TileScreenPoint(sourceTile));
            Assert.That(arrowView.IsVisible, Is.True);
            sourceTile.NotifyDragged(targetPoint);
            sourceTile.NotifyDragEnded(targetPoint);

            Assert.That(arrowView.IsVisible, Is.False);
            Assert.That(defender.CurrentHp, Is.EqualTo(14));
        }

        [Test]
        public void AcupointSeal_HighlightsLegalTargetsAndCastsOnAllyAndEnemyUnits()
        {
            var controller = CreateControllerWithFullBoard(out var bootstrapper, out var playerTiles, out var aiTiles);
            var provider = JsonCardDefinitionDatabase.FromJson(
                File.ReadAllText("Assets/Project333/Resources/Project333/Data/cards.json")).CreateProvider();
            var processor = new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider),
                new MoveService(),
                new AttackService(),
                new EndTurnService());
            var flow = new BattleFlowController(
                new BattleSetupService(),
                new MulliganService(),
                new TurnStartService(provider),
                processor);
            flow.StartBattle(new BattleSetupRequest(CreateDeck("P"), CreateDeck("A"), PlayerId.Player));
            flow.PassMulligan(PlayerId.Player);
            flow.ResolveTurnStart();
            SetPrivateField(bootstrapper, "_cardDefinitionProvider", provider);
            SetPrivateField(bootstrapper, "_battleFlowController", flow);
            SetPrivateField(bootstrapper, "_battleGateway", new LocalBattleGateway(flow));

            var handPresenter = Track(new GameObject("HandPresenter")).AddComponent<HandPresenter>();
            var handCardView = Track(new GameObject("HandCard")).AddComponent<HandCardView>();
            handCardView.Configure(0);
            SetPrivateField(handPresenter, "_handCardViews", new[] { handCardView });
            SetPrivateField(controller, "_handPresenter", handPresenter);
            handPresenter.SetExpanded(true);
            controller.RebindViews();

            var state = bootstrapper.CurrentBattleState;
            state.Player.Resources.Add(new ResourceSet(0, 5, 0, 0));
            var firstCard = state.Player.Hand.Add(AcupointSealRules.CardId);
            var secondCard = state.Player.Hand.Add(AcupointSealRules.CardId);

            var allyUnit = new UnitState("ally-unit", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, false, 0);
            var enemyUnit = new UnitState("enemy-unit", "Goblin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, false, 0);
            var enemyBuilding = new BuildingState("enemy-bldg", "ManaPond", PlayerId.AI, new TileCoord(1, 0),
                canAttack: false, attack: 0, maxHp: 20);
            var hidingEnemy = new UnitState("enemy-hiding", "Goblin", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, 10, 20, true, false, 0, hasHiding: true);
            state.PlayerBoard.Place(allyUnit.Position, allyUnit);
            state.AIBoard.Place(enemyUnit.Position, enemyUnit);
            state.AIBoard.Place(enemyBuilding.Position, enemyBuilding);
            state.AIBoard.Place(hidingEnemy.Position, hidingEnemy);

            handCardView.Present(AcupointSealRules.CardId, firstCard.RuntimeId, false);
            handCardView.NotifyClicked();
            controller.RefreshHighlights();

            Assert.That(FindBoardTile(aiTiles, enemyUnit.Position).HighlightState, Is.EqualTo(BattleHighlightState.SpellTarget));
            Assert.That(FindBoardTile(playerTiles, allyUnit.Position).HighlightState, Is.EqualTo(BattleHighlightState.SpellTarget));
            Assert.That(FindBoardTile(aiTiles, new TileCoord(2, 1)).HighlightState, Is.EqualTo(BattleHighlightState.SpellTarget));
            Assert.That(FindBoardTile(aiTiles, enemyBuilding.Position).HighlightState, Is.EqualTo(BattleHighlightState.None));
            Assert.That(FindBoardTile(aiTiles, hidingEnemy.Position).HighlightState, Is.EqualTo(BattleHighlightState.None));
            Assert.That(FindBoardTile(aiTiles, new TileCoord(4, 0)).HighlightState, Is.EqualTo(BattleHighlightState.None));

            FindBoardTile(aiTiles, enemyUnit.Position).NotifyClicked();
            Assert.That(enemyUnit.IsStunned, Is.True);
            Assert.That(enemyUnit.StunTurnEndsRemaining, Is.EqualTo(AcupointSealRules.StunTurnEnds));

            handCardView.Present(AcupointSealRules.CardId, secondCard.RuntimeId, false);
            var allyPoint = TileScreenPoint(FindBoardTile(playerTiles, allyUnit.Position));
            handCardView.NotifyDragStarted(new Vector2(500f, 100f));
            handCardView.NotifyDragged(allyPoint);
            handCardView.NotifyDragEnded(allyPoint);
            Assert.That(allyUnit.IsStunned, Is.True);
            Assert.That(allyUnit.StunTurnEndsRemaining, Is.EqualTo(AcupointSealRules.StunTurnEnds));
        }

        private BattlePlayerInputController CreateControllerWithFullBoard(
            out BattleBootstrapper bootstrapper,
            out TileView[] playerTiles,
            out TileView[] aiTiles)
        {
            var root = Track(new GameObject("FullBoardInputTest"));
            var controller = root.AddComponent<BattlePlayerInputController>();
            bootstrapper = root.AddComponent<BattleBootstrapper>();
            var boardPresenter = root.AddComponent<BoardPresenter>();

            playerTiles = CreateBoardTiles(root.transform, PlayerId.Player);
            aiTiles = CreateBoardTiles(root.transform, PlayerId.AI);
            SetPrivateField(boardPresenter, "_playerTileViews", playerTiles);
            SetPrivateField(boardPresenter, "_aiTileViews", aiTiles);

            var flow = CreateFlowControllerInMainPhase();
            SetPrivateField(bootstrapper, "_battleFlowController", flow);
            SetPrivateField(bootstrapper, "_battleGateway", new LocalBattleGateway(flow));
            SetPrivateField(bootstrapper, "_autoRunAiTurns", false);
            SetPrivateField(bootstrapper, "_animateAttackSequences", false);

            SetPrivateField(controller, "_battleBootstrapper", bootstrapper);
            SetPrivateField(controller, "_boardPresenter", boardPresenter);
            controller.RebindViews();
            return controller;
        }

        private static TileView[] CreateBoardTiles(Transform parent, PlayerId owner)
        {
            var tiles = new TileView[10];
            for (var index = 0; index < tiles.Length; index++)
            {
                var column = index % 5;
                var row = index / 5;
                var tileObject = new GameObject($"Tile_{owner}_{column}_{row}", typeof(RectTransform));
                tileObject.transform.SetParent(parent, false);
                var rect = (RectTransform)tileObject.transform;
                rect.sizeDelta = new Vector2(80f, 80f);
                rect.position = new Vector3(
                    100f + column * 100f,
                    100f + row * 100f + (owner == PlayerId.Player ? 0f : 400f),
                    0f);

                var tileView = tileObject.AddComponent<TileView>();
                tileView.Configure(owner, column, row);
                var textView = tileObject.AddComponent<TileTextView>();
                SetPrivateField(textView, "_interactionSurfaceRoot", rect);
                tiles[index] = tileView;
            }

            return tiles;
        }

        private static TileView FindBoardTile(TileView[] tiles, TileCoord coord) =>
            tiles.Single(tile => tile.Coord == coord);

        private static Vector2 TileScreenPoint(TileView tile) =>
            RectTransformUtility.WorldToScreenPoint(null, tile.transform.position);

        private static BattleFlowController CreateFlowControllerInMainPhase()
        {
            var battleFlowController = new BattleFlowController();
            battleFlowController.StartBattle(new BattleSetupRequest(CreateDeck("P"), CreateDeck("A"), PlayerId.Player));
            battleFlowController.PassMulligan(PlayerId.Player);
            battleFlowController.ResolveTurnStart();
            return battleFlowController;
        }

        private GameObject Track(GameObject gameObject)
        {
            _createdObjects.Add(gameObject);
            return gameObject;
        }

        private static TValue GetPrivateField<TValue>(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Expected field '{fieldName}' on {target.GetType().Name}.");
            return (TValue)field.GetValue(target);
        }

        private static void SetPrivateField<TTarget, TValue>(TTarget target, string fieldName, TValue value)
            where TTarget : class
        {
            var fieldInfo = typeof(TTarget).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (fieldInfo == null)
            {
                throw new InvalidOperationException($"Field '{fieldName}' was not found on '{typeof(TTarget).Name}'.");
            }

            fieldInfo.SetValue(target, value);
        }

        private static void InvokePrivateMethod<TTarget>(TTarget target, string methodName, params object[] arguments)
            where TTarget : class
        {
            var methodInfo = typeof(TTarget).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (methodInfo == null)
            {
                throw new InvalidOperationException($"Method '{methodName}' was not found on '{typeof(TTarget).Name}'.");
            }

            methodInfo.Invoke(target, arguments);
        }

        private static IReadOnlyList<string> CreateDeck(string prefix)
        {
            return new List<string>
            {
                prefix + "-00",
                prefix + "-01",
                prefix + "-02",
                prefix + "-03",
                prefix + "-04",
                prefix + "-05",
                prefix + "-06",
                prefix + "-07",
                prefix + "-08",
                prefix + "-09",
            };
        }
    }
}
