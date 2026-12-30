using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.Startup;
using Project333.Runtime.Presentation.Tutorial;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Domain.Battle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{

    public sealed class TutorialSceneControllerTests
    {
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private readonly Dictionary<string, Scene> _borrowedScenes = new Dictionary<string, Scene>();
        private GameObject _host;
        private TutorialSceneController _controller;

        private TutorialSceneController Create(bool attachStartScene = true)
        {
            _host = new GameObject("TutorialSceneControllerTest");
            _controller = _host.AddComponent<TutorialSceneController>();
            _controller.ConfigurePracticeCatalog(AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath));
            _controller.ConfigureReturnAction(() => { });
            _controller.Initialize();
            if (attachStartScene) AttachCurrentScene();
            return _controller;
        }

        private Scene AttachCurrentScene()
        {
            var name = (string)typeof(TutorialSceneController)
                .GetProperty("DesiredPracticeSceneName", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_controller);
            if (!_borrowedScenes.TryGetValue(name, out var scene))
            {
                // Native scene assets are borrowed in memory and are never saved by this fixture.
                scene = EditorSceneManager.OpenScene("Assets/" + name + ".unity", OpenSceneMode.Additive);
                _borrowedScenes.Add(name, scene);
            }
            _controller.AttachPracticeScene(scene);
            Canvas.ForceUpdateCanvases();
            Assert.That(_controller.IsPracticeSceneReady, Is.True);
            Assert.That(_controller.PracticeSceneName, Is.EqualTo(name));
            return scene;
        }

        private static IEnumerable<T> InScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
        private T PracticeComponent<T>() where T : Component =>
            InScene<T>(_borrowedScenes[_controller.PracticeSceneName]).First();
        private static T Field<T>(object target, string field) =>
            (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private Button Button(string name) => _host.GetComponentsInChildren<Button>(true).First(x => x.name == name);
        private Button RealStartButton() => PracticeComponent<GameStartSceneController>()
            .TutorialStartButtonRect.GetComponent<Button>();
        private GameObject Offer(int index = 0) => PracticeComponent<DraftOverlayPresenter>()
            .TutorialOfferRects[index].gameObject;
        private Text RealDeckText() => Field<Text>(PracticeComponent<DraftOverlayPresenter>(), "_deckListText");
        private RectTransform[] VisiblePracticeAuras()
        {
            Canvas.ForceUpdateCanvases();
            typeof(TutorialSceneController).GetMethod("RefreshPracticeHighlightLayouts", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_controller, null);
            typeof(TutorialSceneController).GetMethod("RefreshPracticeDialogueLayout", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_controller, null);
            return _host.GetComponentsInChildren<RectTransform>(true)
                .Where(x => x.name.StartsWith("PracticeAura_", StringComparison.Ordinal) && x.gameObject.activeInHierarchy).ToArray();
        }
        private void AssertPracticeFeedback(int targetCount, int? expectedAuras = null)
        {
            Assert.That(Button("NextButton").gameObject.activeSelf, Is.EqualTo(targetCount == 0),
                "Player practice has no Next button; completing it restores normal dialogue navigation.");
            var auras = VisiblePracticeAuras();
            Assert.That(auras.Length, Is.EqualTo(expectedAuras ?? targetCount));
            foreach (var aura in auras)
            {
                Assert.That(aura.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
                Assert.That(aura.GetComponentsInChildren<Image>().All(x => !x.raycastTarget && x.color.g > x.color.r), Is.True,
                    "Green border guidance must allow the actual control to receive the gesture.");
            }
        }
        [TestCase(-15f, .31f)]
        [TestCase(15f, 1f)]
        public void CardGuidanceFollowsAllFourCornersDuringRotationAndScaling(float angle, float scale)
        {
            Create(); EnterDeckBuilding(); AdvanceToAction(_controller, TutorialAction.PreviewOffer);
            var art = PracticeComponent<DraftOverlayPresenter>().GetTutorialOfferArtwork(0);
            art.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            art.rectTransform.localScale = Vector3.one * scale;
            var aura = VisiblePracticeAuras().Single(x => x.name == "PracticeAura_0");
            var spriteRect = Project333.Runtime.Presentation.Hand.HandCardStatOverlayLayout.CalculateRenderedSpriteRect(art);
            var expected = new[] { spriteRect.min, new Vector2(spriteRect.xMin, spriteRect.yMax),
                spriteRect.max, new Vector2(spriteRect.xMax, spriteRect.yMin) };
            var actual = new Vector3[4]; aura.GetWorldCorners(actual);
            for (var i = 0; i < actual.Length; i++)
                Assert.That(Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null, actual[i]),
                    RectTransformUtility.WorldToScreenPoint(null, art.rectTransform.TransformPoint(expected[i]))),
                    Is.LessThan(2f), "Aura lost rotated/scaled card corner " + i);
            Assert.That(aura.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
        }

        [Test]
        public void HeldDeckBuildingPreviewAndTooltipsRenderAbovePracticeBorders()
        {
            var controller = Create(); EnterDeckBuilding(); AdvanceToAction(controller, TutorialAction.PreviewOffer);
            var target = Offer(); var step = controller.Session.StepIndex;
            var data = Press(target); AdvanceHold(target, .5f);
            var preview = Resources.FindObjectsOfTypeAll<DeckCardPreviewOverlay>().Single(x => x.gameObject.activeInHierarchy);
            var previewCanvas = preview.GetComponent<Canvas>();
            var auras = VisiblePracticeAuras(); Assert.That(auras.Length, Is.EqualTo(3));
            foreach (var aura in auras)
            {
                var canvas = aura.GetComponentInParent<Canvas>();
                Assert.That(canvas.sortingLayerID, Is.EqualTo(previewCanvas.sortingLayerID));
                Assert.That(canvas.sortingOrder, Is.LessThan(previewCanvas.sortingOrder), "Guidance must not cover held card tooltips.");
            }
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(HoldComponent(target)), Is.False);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step + 1));
            Assert.That(controller.Session.ManualPickCount, Is.Zero);
        }

        private static object[] RealAccountState() => new object[]
        {
            AccountSessionState.Tickets, AccountSessionState.ResourceGold,
            AccountSessionState.ActiveRunId, AccountSessionState.ActiveRunStatus,
            AccountSessionState.ActiveRunWins, AccountSessionState.ActiveRunLosses,
            AccountSessionState.ActiveDeckId, AccountSessionState.ActiveDeckCardCount,
            AccountSessionState.ActiveDraftPicks.ToArray(), AccountSessionState.ActiveDraftOffer.ToArray(),
        };

        private static PointerEventData Press(GameObject target, Vector2? position = null)
        {
            var rect = target.GetComponent<RectTransform>();
            var point = position ?? RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var data = new PointerEventData(null)
            {
                pointerId = 1, button = PointerEventData.InputButton.Left,
                eligibleForClick = true, position = point, pressPosition = point,
            };
            // EditMode does not run this runtime audio component's Awake.
            // Keep its unrelated sound playback out of native input simulations.
            var sound = target.GetComponent<ButtonTouchSound>();
            var soundEnabled = sound != null && sound.enabled;
            if (sound != null) sound.enabled = false;
            try { ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler); }
            finally { if (sound != null) sound.enabled = soundEnabled; }
            return data;
        }

        private static Component HoldComponent(GameObject target) =>
            (Component)target.GetComponent<CardHoldPreview>() ?? target.GetComponent<DeckListCardHoldPreview>();
        private static void AdvanceHold(GameObject target, float seconds)
        {
            var hold = HoldComponent(target);
            Assert.That(hold, Is.Not.Null, "Practice must use the real card/list hold component.");
            var type = hold.GetType();
            var started = (float)type.GetField("_pressedAt", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hold);
            type.GetMethod("AdvanceHold", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(hold, new object[] { started + seconds });
        }

        private static PointerEventData HoldRelease(GameObject target, Vector2? position = null)
        {
            var data = Press(target, position);
            AdvanceHold(target, .5f);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(HoldComponent(target)), Is.True);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            return data;
        }

        private static void ShortTap(GameObject target, Vector2? position = null)
        {
            var data = Press(target, position);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            if (data.eligibleForClick) ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
        }

        private void EnterDeckBuilding()
        {
            SelectChapter(TutorialSession.DeckChapter);
            AdvanceToAction(_controller, TutorialAction.StartRun);
            RealStartButton().onClick.Invoke();
            Assert.That(_controller.Session.IsDeckBuildingLesson, Is.True);
            AttachCurrentScene();
        }

        private void SelectChapter(int chapter)
        {
            Button("TutorialSelectionButton").onClick.Invoke();
            Button("Chapter" + chapter).onClick.Invoke();
            AttachCurrentScene();
        }

        private void EnterResourceBattle()
        {
            SelectChapter(TutorialSession.ResourceChapter);
            Assert.That(_controller.Session.IsBattleLesson, Is.True);
        }

        private void CompleteDeckBuilding()
        {
            AdvanceToAction(_controller, TutorialAction.PreviewOffer);
            HoldRelease(Offer()); ShortTap(Offer());
            AdvanceToAction(_controller, TutorialAction.RerollOffer);
            ShortTap(RerollButton().gameObject);
            Assert.That(_controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.PickCard));
            ShortTap(Offer());
            AdvanceToAction(_controller, TutorialAction.CompleteDeck);
            ShortTap(Button("NextButton").gameObject);
            Assert.That(_controller.Session.IsDraftReady, Is.True);
            AttachCurrentScene();
        }

        private Button RerollButton() => PracticeComponent<DraftOverlayPresenter>().TutorialRerollButtonRect.GetComponent<Button>();

        private void AdvanceToAction(TutorialSceneController controller, TutorialAction action)
        {
            var remaining = 40;
            while (!controller.Session.WaitingForAction && remaining-- > 0) Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(action));
        }

        private Vector2 PointForDeckCard(Text text, string cardId)
        {
            Assert.That(_controller.TryGetCardDefinitionAsset(cardId, out var card), Is.True);
            var scroll = text.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 0;
            Canvas.ForceUpdateCanvases();
            var relay = text.GetComponent<DeckListCardHoldPreview>();
            Assert.That(relay.TryGetCardLocalBounds(cardId, out var bounds), Is.True);
            var local = bounds.center;
            var point = RectTransformUtility.WorldToScreenPoint(null, text.rectTransform.TransformPoint(local));
            if (scroll != null && scroll.viewport != null)
                Assert.That(RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport, point, null), Is.True,
                    "The practice gesture must target a visible native deck row.");
            return point;
        }

        [TearDown]
        public void Cleanup()
        {
            if (_host != null) Object.DestroyImmediate(_host);
            foreach (var overlay in Resources.FindObjectsOfTypeAll<DeckCardPreviewOverlay>())
                if (!EditorUtility.IsPersistent(overlay)) Object.DestroyImmediate(overlay.gameObject);
            foreach (var scene in _borrowedScenes.Values)
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            _borrowedScenes.Clear();
            TutorialRuntimeIsolation.CancelEntry();
        }

        [Test]
        public void InitializationIsIdempotentAndWaitsForTheNativeSceneBeforeAdvancing()
        {
            var controller = Create(attachStartScene: false);
            controller.Initialize();
            Assert.That(_host.GetComponentsInChildren<Canvas>().Length, Is.EqualTo(1));
            Assert.That(controller.IsPracticeSceneReady, Is.False);
            Assert.That(Button("NextButton").interactable, Is.False);
            Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.StepIndex, Is.Zero);
            AttachCurrentScene();
            Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.StepIndex, Is.EqualTo(1));
            Assert.That(_host.GetComponentsInChildren<Text>().All(t => t.font != null), Is.True);
            Assert.That(_host.GetComponentsInChildren<GameStartSceneController>(), Is.Empty);
            Assert.That(_host.GetComponentsInChildren<DraftOverlayPresenter>(), Is.Empty);
        }

        [Test]
        public void NativeStartButtonRequiresThePracticeActionAndEntersNativeDeckBuildingLocally()
        {
            var realAccount = RealAccountState();
            var controller = Create();
            var start = PracticeComponent<GameStartSceneController>();
            var button = RealStartButton();
            Assert.That(button.gameObject.scene.name, Is.EqualTo("GameStart_VSlice"));
            Assert.That(Field<Image>(start, "_backgroundImage").sprite, Is.Not.Null);
            Assert.That(Field<Image>(start, "_startButtonImage").sprite, Is.Not.Null);
            Assert.That(button.interactable, Is.True, "The real start button retains its ordinary appearance.");
            Assert.That(Field<Text>(start, "_ticketText").GetComponent<AccountWalletView>().TicketValue.text,
                Is.EqualTo("3"));
            Assert.That(Field<Button>(start, "_shopButton").interactable, Is.True);
            Assert.That(Field<Button>(start, "_ownedCardsButton").interactable, Is.True);
            Field<Button>(start, "_shopButton").onClick.Invoke();
            Field<Button>(start, "_ownedCardsButton").onClick.Invoke();
            Assert.That(controller.Session.StepIndex, Is.EqualTo(TutorialSession.FirstChapterStep));
            Assert.That(RealAccountState(), Is.EqualTo(realAccount));
            button.onClick.Invoke();
            Assert.That(controller.Session.TutorialRunStarted, Is.False);
            SelectChapter(TutorialSession.DeckChapter);
            Assert.That(Button("NextButton").interactable, Is.False);
            AssertPracticeFeedback(1);
            Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.Chapter, Is.EqualTo(TutorialSession.DeckChapter));
            ShortTap(button.gameObject);
            Assert.That(controller.Session.Chapter, Is.EqualTo(TutorialSession.DeckChapter));
            Assert.That(controller.Session.IsDeckBuildingLesson, Is.True);
            Assert.That(controller.Session.IsComplete, Is.False);
            Assert.That(controller.Session.PracticeTickets, Is.Zero);
            Assert.That(controller.IsPracticeSceneReady, Is.False);
            Assert.Throws<ArgumentException>(() => controller.AttachPracticeScene(_borrowedScenes["GameStart_VSlice"]));
            AttachCurrentScene();
            Assert.That(PracticeComponent<DraftOverlayPresenter>().TutorialOfferRects.Count, Is.EqualTo(3));
            Assert.That(Offer().gameObject.scene.name, Is.EqualTo("DeckBuilding_VSlice"));
            Assert.That(_host.GetComponentsInChildren<CardHoldPreview>(), Is.Empty);
            Assert.That(RealAccountState(), Is.EqualTo(realAccount));
        }

        [Test]
        public void OfferPracticeRequiresHoldAndReleaseAndDoesNotSelectFromTheSamePress()
        {
            var controller = Create(); EnterDeckBuilding(); AdvanceToAction(controller, TutorialAction.PreviewOffer);
            AssertPracticeFeedback(3);
            var step = controller.Session.StepIndex;
            ShortTap(Offer()); Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            var target = Offer(); var data = Press(target); AdvanceHold(target, .5f);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step), "Opening alone is not completed practice.");
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            Assert.That(data.eligibleForClick, Is.False, "The release must never fall through to a card pick.");
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.PickCard));
            AssertPracticeFeedback(3);
            Assert.That(controller.Session.ManualPickCount, Is.Zero);
            HoldRelease(Offer()); Assert.That(controller.Session.ManualPickCount, Is.Zero);
            ShortTap(Offer()); Assert.That(controller.Session.ManualPickCount, Is.EqualTo(1));
            AssertPracticeFeedback(0);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CanceledOfferHoldAndDifferentFingerCannotCompletePractice(bool move)
        {
            var controller = Create(); EnterDeckBuilding(); AdvanceToAction(controller, TutorialAction.PreviewOffer);
            var step = controller.Session.StepIndex; var target = Offer(); var data = Press(target); AdvanceHold(target, .5f);
            var stranger = new PointerEventData(null) { pointerId = 2, button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(target, stranger, ExecuteEvents.pointerUpHandler);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(target.GetComponent<CardHoldPreview>()), Is.True);
            if (move)
            { data.position += new Vector2(200, 200); ExecuteEvents.Execute(target, data, ExecuteEvents.pointerMoveHandler); }
            else ExecuteEvents.Execute(target, data, ExecuteEvents.pointerExitHandler);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Assert.That(controller.Session.ManualPickCount, Is.Zero);
        }

        [Test]
        public void NativeOfferPicksAndRerollPracticeReachTheExplainedNativeDeckScreen()
        {
            var realAccount = RealAccountState();
            var controller = Create(); EnterDeckBuilding(); AdvanceToAction(controller, TutorialAction.PreviewOffer);
            HoldRelease(Offer()); ShortTap(Offer());
            Assert.That(controller.Session.ManualPickCount, Is.EqualTo(1));
            var presenter = PracticeComponent<DraftOverlayPresenter>();
            Assert.That(presenter.IsRerollButtonVisible, Is.True, "The tutorial shows the real reroll button.");
            Assert.That(presenter.RerollLabelText, Is.EqualTo("리롤 3/3"));

            while (controller.Session.CurrentStep.Cue != TutorialCue.DeckList) Button("NextButton").onClick.Invoke();
            AssertPracticeFeedback(0, expectedAuras: 0);
            var step = controller.Session.StepIndex;
            ShortTap(RerollButton().gameObject);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Assert.That(controller.Session.CurrentOfferCardIds, Is.EqualTo(new[] { "Goblin", "ManaPond", "firebolt" }));

            Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.RerollOffer));
            AssertPracticeFeedback(1);
            var dialoguePanel = _host.GetComponentsInChildren<RectTransform>().First(x => x.name == "DialoguePanel");
            var guidePortrait = _host.GetComponentsInChildren<Image>().First(x => x.name == "GuidePortrait");
            var rerollAura = VisiblePracticeAuras().Single(); // Drawn over the actual Reroll button.
            Assert.That(ScreenRect(dialoguePanel).Overlaps(ScreenRect(rerollAura)), Is.False, "The dialogue must not cover the Reroll button.");
            Assert.That(ScreenRect(guidePortrait.rectTransform).Overlaps(ScreenRect(rerollAura)), Is.False, "The guide must not cover the Reroll button.");
            ShortTap(Offer()); Assert.That(controller.Session.ManualPickCount, Is.EqualTo(1), "Offers are not pickable during the reroll practice.");
            ShortTap(RerollButton().gameObject);
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.PickCard));
            Assert.That(controller.Session.CurrentOfferCardIds, Is.EqualTo(new[] { "SkeletonArcher", "ManaCannon", "GaebangBranch" }));
            Assert.That(presenter.RerollLabelText, Is.EqualTo("리롤 2/3"));
            ShortTap(RerollButton().gameObject);
            Assert.That(controller.Session.PracticeRerollsUsed, Is.EqualTo(1), "One practice reroll only.");
            AssertPracticeFeedback(3);
            ShortTap(Offer(1));
            Assert.That(controller.Session.ManualPickCount, Is.EqualTo(TutorialSession.ManualDraftPicks));
            AssertPracticeFeedback(0);
            AdvanceToAction(controller, TutorialAction.CompleteDeck);
            Assert.That(Button("NextButton").GetComponentInChildren<Text>().text, Is.EqualTo("계속"));
            ShortTap(Button("NextButton").gameObject);
            Assert.That(controller.Session.IsDraftReady, Is.True);
            Assert.That(controller.Session.DraftCardIds.Count, Is.EqualTo(33));
            Assert.That(controller.IsPracticeSceneReady, Is.False);
            AttachCurrentScene();
            var completedDraft = PracticeComponent<DraftSceneController>();
            // Draft deck rows (user 2026-12-02: rarity strip + "Nx" name rows instead of bullet text).
            Assert.That(completedDraft.TutorialDeckListText.GetComponentsInChildren<Text>().Any(t => t.name == "CardName" && t.text.Contains("x ")), Is.True);
            Assert.That(completedDraft.TutorialDeckListText.GetComponentsInChildren<Image>().Any(i => i.name == "RarityStrip"), Is.True);
            Assert.That(completedDraft.TutorialDeckListText.GetComponent<DeckListCardHoldPreview>(), Is.Not.Null);
            Assert.That(completedDraft.IsBonusDungeonInfoVisible, Is.False, "The deck-screen info icon stays out of the tutorial.");
            Field<Button>(completedDraft, "_startPveBattleButton").onClick.Invoke();
            Field<Button>(completedDraft, "_startPvpBattleButton").onClick.Invoke();
            Assert.That(controller.Session.IsDraftReady, Is.True);
            Assert.That(controller.PracticeSceneName, Is.EqualTo("Draft_VSlice"));
            Assert.That(RealAccountState(), Is.EqualTo(realAccount), "Mode controls cannot start a real run.");
            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.GameModes));
            Assert.That(Button("NextButton").gameObject.activeSelf, Is.True);
            Assert.That(Button("NextButton").GetComponentInChildren<Text>().text, Is.EqualTo("다음"));
            var deck = controller.Session.DraftCardIds.ToArray();
            ShortTap(Button("NextButton").gameObject);
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.StartBattle));
            AssertPracticeFeedback(1);
            ShortTap(completedDraft.TutorialBattleButtonRect.gameObject);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(TutorialSession.ThirdChapterStep));
            Assert.That(controller.Session.Chapter, Is.EqualTo(TutorialSession.ResourceChapter));
            Assert.That(controller.Session.DraftCardIds, Is.EqualTo(deck));
            Assert.That(controller.IsPracticeSceneReady, Is.False);
            AttachCurrentScene();
            Assert.That(controller.PracticeSceneName, Is.EqualTo("Battle_VSlice"));
            Assert.That(_borrowedScenes.Count, Is.EqualTo(4));
        }

        [Test]
        public void SelectionCancelsHeldPreviewAndStartsOnlyImplementedChaptersWithFreshState()
        {
            var controller = Create(); EnterDeckBuilding(); AdvanceToAction(controller, TutorialAction.PreviewOffer);
            var target = Offer(); var data = Press(target); AdvanceHold(target, .5f);
            Button("TutorialSelectionButton").onClick.Invoke();
            Assert.That(VisiblePracticeAuras(), Is.Empty, "Practice guidance is hidden while selecting a chapter.");
            Button("CloseSelectionButton").onClick.Invoke();
            AssertPracticeFeedback(3);
            Button("TutorialSelectionButton").onClick.Invoke();
            var step = controller.Session.StepIndex;
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            Button("NextButton").onClick.Invoke(); Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(target.GetComponent<CardHoldPreview>()), Is.False);
            AssertSelectionListIsVerticalTitlesOnly(_host.transform);
            Button("Chapter5").onClick.Invoke(); Assert.That(controller.Session.StepIndex, Is.EqualTo(TutorialSession.FifthChapterStep));
            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.ShopIntro));
            Button("TutorialSelectionButton").onClick.Invoke();
            Button("Chapter2").onClick.Invoke();
            Assert.That(controller.Session.StepIndex, Is.EqualTo(TutorialSession.SecondChapterStep));
            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.StartPractice));
            Assert.That(controller.Session.DraftCardIds, Is.Empty);
            Assert.That(controller.IsPracticeSceneReady, Is.False);
            AttachCurrentScene();
            Button("TutorialSelectionButton").onClick.Invoke(); Button("Chapter1").onClick.Invoke();
            Assert.That(controller.Session.StepIndex, Is.Zero, "Topic 1 starts with the introduction.");
            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.Introduction));
            Assert.That(controller.Session.PracticeTickets, Is.EqualTo(3));
            Assert.That(controller.IsPracticeSceneReady, Is.True);
            Assert.That(_borrowedScenes.Count, Is.EqualTo(2));
        }

        internal static void AssertSelectionListIsVerticalTitlesOnly(Transform root)
        {
            var modal = root.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == TutorialChapterSelectionView.ModalName);
            var buttons = modal.GetComponentsInChildren<Button>(true).Where(b => b.name.StartsWith("Chapter", StringComparison.Ordinal)).ToArray();
            Assert.That(buttons.Select(b => b.name), Is.EqualTo(new[] { "Chapter1", "Chapter2", "Chapter3", "Chapter4", "Chapter5" }));
            Assert.That(buttons.Select(b => b.GetComponentInChildren<Text>().text),
                Is.EqualTo(new[] { "1. 카드·자원 시스템 설명", "2. 덱 빌딩", "3. 전투 1(전투 화면 설명, 소환, 자원생산)", "4. 전투 2(공격과 이동, 마법 사용)", "5. 상점과 카드 강화" }));
            Assert.That(buttons.All(b => b.interactable), Is.True);
            for (var i = 1; i < buttons.Length; i++)
            {
                var upper = (RectTransform)buttons[i - 1].transform; var lower = (RectTransform)buttons[i].transform;
                Assert.That(lower.anchorMax.y, Is.LessThanOrEqualTo(upper.anchorMin.y), "One topic per line, top to bottom.");
                Assert.That(lower.anchorMin.x, Is.EqualTo(upper.anchorMin.x));
            }
            var panel = (RectTransform)buttons[0].transform.parent;
            Assert.That(panel.anchorMax.y - panel.anchorMin.y, Is.GreaterThan(panel.anchorMax.x - panel.anchorMin.x), "Taller than wide.");
            Assert.That(modal.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains("처음부터")), Is.False);
            Assert.That(modal.GetComponentsInChildren<Button>(true).Any(b => b.name == TutorialChapterSelectionView.CloseButtonName), Is.True);
        }

        [Test]
        public void StartSceneTopicRequestOpensTheTutorialAtThatTopic()
        {
            TutorialRuntimeIsolation.RequestEntry(TutorialSession.CombatChapter);
            var controller = Create(attachStartScene: false);
            Assert.That(controller.Session.Chapter, Is.EqualTo(TutorialSession.CombatChapter));
            Assert.That(controller.Session.StepIndex, Is.EqualTo(TutorialSession.FourthChapterStep));
            Assert.That(TutorialRuntimeIsolation.ConsumeRequestedChapter(), Is.Zero, "The request is used once.");
            Object.DestroyImmediate(_host);
            TutorialRuntimeIsolation.RequestEntry(1);
            controller = Create(attachStartScene: false);
            Assert.That(controller.Session.StepIndex, Is.Zero);
        }

        [Test]
        public void DeckScreenIgnoresPrematureBattleAndBonusClicks()
        {
            var account = RealAccountState();
            var controller = Create(); EnterDeckBuilding(); CompleteDeckBuilding();
            var draft = PracticeComponent<DraftSceneController>();
            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.GameModes));
            Assert.That(controller.Session.WaitingForAction, Is.False);
            var auras = VisiblePracticeAuras();
            Assert.That(auras.Length, Is.EqualTo(2), "The Battle button and the Win/Loss record named by the explanation.");
            var panel = _host.GetComponentsInChildren<RectTransform>().First(x => x.name == "DialoguePanel");
            var guide = _host.GetComponentsInChildren<Image>().First(x => x.name == "GuidePortrait");
            foreach (var aura in auras)
            {
                Assert.That(ScreenRect(panel).Overlaps(ScreenRect(aura)), Is.False, "Dialogue covers " + aura.name);
                Assert.That(ScreenRect(guide.rectTransform).Overlaps(ScreenRect(aura)), Is.False, "Guide covers " + aura.name);
            }
            Assert.That(Field<Text>(draft, "_startPveBattleButtonLabel").text, Does.Contain("1/1"));
            Assert.That(Field<Text>(draft, "_startPvpBattleButtonLabel").text, Is.EqualTo("전투"));
            var step = controller.Session.StepIndex;
            var text = draft.TutorialDeckListText;
            HoldRelease(text.gameObject, PointForDeckCard(text, controller.Session.DraftCardIds[0]));
            draft.StartPveBattleFromUi(); draft.StartPvpBattleFromUi();
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step), "Deck-list holds and mode buttons are not lesson actions.");
            Assert.That(controller.Session.PracticeBattleStarted, Is.False);
            Assert.That(RealAccountState(), Is.EqualTo(account));
        }

        // CC-20261219-07: walk the whole tutorial (topics 1–4) and, at every step, check that neither the dialogue
        // panel nor the guide portrait covers a green highlight. Battle practice is advanced with the same shared
        // commands the practice runs, because edit mode runs no coroutines or animations.
        [Test]
        public void EveryStepKeepsDialogueAndGuideOffTheHighlightedTargets()
        {
            var controller = Create();
            var problems = new List<string>();
            var visited = new HashSet<int>();
            var checkedAuras = 0;
            for (var guard = 0; guard < 400 && !controller.Session.IsComplete; guard++)
            {
                if (!controller.IsPracticeSceneReady) AttachCurrentScene();
                visited.Add(controller.Session.StepIndex);
                // The chart is created at canvas refresh after the turn animation releases input.
                FinishBattlePresentation();
                checkedAuras += CollectGuidanceOverlaps(problems);
                if (controller.Session.CurrentStep.Cue == TutorialCue.DamageTypes)
                {
                    var chart = _host.GetComponentsInChildren<Image>().Single(image => image.name == "DamageTypeComparison");
                    Assert.That(chart.GetComponentsInChildren<Image>().Count(i => i.name.StartsWith("DamageWeapon") && i.sprite != null), Is.EqualTo(3));
                    Assert.That(chart.GetComponentsInChildren<RawImage>().Count(i => i.texture != null), Is.EqualTo(2));
                }
                if (controller.Session.WaitingForAction) PerformPracticeAction(controller.Session.CurrentStep.RequiredAction);
                else Button("NextButton").onClick.Invoke();
            }
            Assert.That(controller.Session.IsComplete, Is.True,
                "Stuck at step " + controller.Session.StepIndex + " " + controller.Session.CurrentStep.Cue);
            if (!controller.IsPracticeSceneReady) AttachCurrentScene();
            visited.Add(controller.Session.StepIndex);
            checkedAuras += CollectGuidanceOverlaps(problems);
            Assert.That(visited.Count, Is.EqualTo(controller.Session.StepCount), "Every step was checked.");
            Assert.That(checkedAuras, Is.GreaterThanOrEqualTo(28), "Every practice target was highlighted at least once.");
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        // The deck-exhaustion demo waits for its impact animation, which edit mode never plays.
        private void FinishBattlePresentation()
        {
            var battle = InScene<BattleBootstrapper>(_borrowedScenes[_controller.PracticeSceneName]).FirstOrDefault();
            if (battle == null || !battle.IsTutorialResolving) return;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(BattleBootstrapper).GetMethod("CancelPresentationSequence", flags).Invoke(battle, null);
            typeof(BattleBootstrapper).GetMethod("RefreshPresenter", flags).Invoke(battle, null);
            typeof(BattleBootstrapper).GetField("_tutorialResolving", flags).SetValue(battle, false);
        }

        private int CollectGuidanceOverlaps(List<string> problems)
        {
            var auras = VisiblePracticeAuras();
            var panel = ScreenRect(_host.GetComponentsInChildren<RectTransform>(true).First(x => x.name == "DialoguePanel"));
            var guide = _host.GetComponentsInChildren<Image>(true).First(x => x.name == "GuidePortrait");
            var where = "step " + _controller.Session.StepIndex + " " + _controller.Session.CurrentStep.Cue + ": ";
            foreach (var aura in auras)
            {
                var target = ScreenRect(aura);
                if (target.width < 1f || target.height < 1f) continue;
                if (panel.Overlaps(target)) problems.Add(where + "the dialogue covers " + aura.name);
                if (guide.gameObject.activeInHierarchy && guide.sprite != null && ScreenRect(guide.rectTransform).Overlaps(target))
                    problems.Add(where + "the guide portrait covers " + aura.name);
            }
            return auras.Length;
        }

        private void PerformPracticeAction(TutorialAction action)
        {
            var step = _controller.Session.StepIndex;
            switch (action)
            {
                case TutorialAction.PreviewPond: HoldRelease(Offer(1)); return;
                case TutorialAction.StartBattle: ShortTap(PracticeComponent<DraftSceneController>().TutorialBattleButtonRect.gameObject); return;
                case TutorialAction.StartRun: RealStartButton().onClick.Invoke(); return;
                case TutorialAction.PreviewOffer: HoldRelease(Offer()); return;
                case TutorialAction.PickCard: ShortTap(Offer()); return;
                case TutorialAction.RerollOffer: ShortTap(RerollButton().gameObject); return;
                case TutorialAction.CompleteDeck: ShortTap(Button("NextButton").gameObject); return;
                case TutorialAction.SelectMulliganCard: PracticeComponent<BattleBootstrapper>().TutorialMulliganSelectionChanged(true); return;
            }
            var battle = PracticeComponent<BattleBootstrapper>();
            var gateway = (LocalBattleGateway)typeof(BattleBootstrapper)
                .GetField("_battleGateway", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(battle);
            void Attack(Project333.Runtime.Domain.Board.TileCoord from, Project333.Runtime.Domain.Board.TileCoord to) =>
                gateway.ExecuteCommand(PlayerId.Player, new AttackCommand(from, to));
            void OpponentTurn(bool golem)
            {
                gateway.EndTurn(); gateway.ResolveTurnStart();
                gateway.ExecuteCommand(PlayerId.AI, TutorialCombatBattle.OpponentSummon(gateway.CurrentBattleState, golem));
                gateway.EndTurn(); gateway.ResolveTurnStart();
            }
            switch (action)
            {
                case TutorialAction.ConfirmMulligan:
                    gateway.ApplyMulligan(PlayerId.Player, new[] { "firebolt" }, new TutorialResourceBattle.MulliganDeck());
                    gateway.ResolveTurnStart();
                    battle.TutorialScreen.TutorialMulligan.ResetTutorialSession(); // The replacement flight never ends in edit mode.
                    break;
                case TutorialAction.ExpandHand: battle.TutorialScreen.TutorialHand.SetExpanded(true); break;
                case TutorialAction.SummonGoblin:
                    gateway.ExecuteCommand(PlayerId.Player, new PlayUnitCardCommand("Goblin", TutorialResourceBattle.GoblinTile)); break;
                case TutorialAction.SummonManaPond:
                    gateway.ExecuteCommand(PlayerId.Player, new PlayBuildingCardCommand("ManaPond", TutorialResourceBattle.PondTile)); break;
                case TutorialAction.EndTurn:
                    gateway.EndTurn(); gateway.ResolveTurnStart();
                    gateway.ExecuteCommand(PlayerId.AI, new PlayUnitCardCommand("SkeletonArcher", TutorialResourceBattle.OpponentArcherTile));
                    gateway.EndTurn(); gateway.ResolveTurnStart();
                    break;
                case TutorialAction.SummonArcherAndEndTurn:
                    gateway.ExecuteCommand(PlayerId.Player, new PlayUnitCardCommand("SkeletonArcher", TutorialCombatBattle.ArcherTile));
                    OpponentTurn(false);
                    break;
                case TutorialAction.RangedMasterAttack: Attack(TutorialCombatBattle.ArcherTile, TutorialResourceBattle.MasterTile); break;
                case TutorialAction.MeleeCounterattack: Attack(TutorialResourceBattle.GoblinTile, TutorialCombatBattle.EnemyGoblinTile); break;
                case TutorialAction.EndTurnForGolem: OpponentTurn(true); break;
                case TutorialAction.AttackGolem: Attack(TutorialCombatBattle.ArcherTile, TutorialCombatBattle.GolemTile); break;
                case TutorialAction.CastPracticeFireball:
                    gateway.ExecuteCommand(PlayerId.Player, new CastDamageSpellCommand("firebolt", PlayerId.AI, TutorialResourceBattle.MasterTile)); break;
                case TutorialAction.MovePracticeUnit:
                    gateway.ExecuteCommand(PlayerId.Player, new MoveOccupantCommand(TutorialCombatBattle.ArcherTile, TutorialCombatBattle.MovedArcherTile)); break;
                case TutorialAction.SwapPracticeUnits:
                    gateway.ExecuteCommand(PlayerId.Player, new MoveOccupantCommand(TutorialCombatBattle.MovedArcherTile, TutorialResourceBattle.MasterTile)); break;
                case TutorialAction.FinishPracticeBattle:
                    Attack(TutorialCombatBattle.FindPlayerArcher(gateway.CurrentBattleState), TutorialResourceBattle.MasterTile); break;
                // SelectGoblin, SelectManaPond, AttemptBlockedAttack, PreviewOccupant and AttemptBuildingMove change no state.
            }
            typeof(BattleBootstrapper).GetMethod("RefreshPresenter", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(battle, null);
            typeof(TutorialSceneController).GetMethod("OnBattlePracticeCompleted", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_controller, new object[] { action });
            Assert.That(_controller.Session.StepIndex, Is.Not.EqualTo(step), "Practice " + action + " did not complete.");
        }

        private static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return new Rect(min, max - min);
        }

        [Test]
        public void ResourceTopicStartsTheDeterministicLocalBattleAndReplayLeavesRealRunUntouched()
        {
            var account = RealAccountState();
            var runFields = typeof(DraftRunSessionState).GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)
                .Where(f => !f.IsLiteral).ToDictionary(f => f, f => f.GetValue(null));
            var controller = Create();
            SelectChapter(TutorialSession.ResourceChapter);
            Assert.That(controller.PracticeSceneName, Is.EqualTo("Battle_VSlice"));
            Assert.That(controller.Session.PracticeBattleStarted, Is.True);
            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.MulliganIntro));
            var battle = PracticeComponent<BattleBootstrapper>();
            Assert.That(Field<IBattleGateway>(battle, "_battleGateway"), Is.TypeOf<LocalBattleGateway>());
            Assert.That(battle.OnlineConnectionTester, Is.Null);
            Assert.That(battle.CurrentBattleState.ActivePlayerId, Is.EqualTo(PlayerId.Player));
            Assert.That(battle.CurrentBattleState.Phase, Is.EqualTo(PhaseType.Mulligan));
            Assert.That(battle.CurrentBattleState.Player.Master.CurrentHp, Is.EqualTo(333));
            Assert.That(battle.CurrentBattleState.Player.Hand.Count, Is.EqualTo(5));
            var hand = battle.CurrentBattleState.Player.Hand.CardIds.ToArray();
            var state = battle.CurrentBattleState;
            controller.AttachPracticeScene(_borrowedScenes["Battle_VSlice"]);
            Assert.That(battle.CurrentBattleState, Is.SameAs(state), "Refresh must not restart entry.");
            // Re-enter the topic through the real selector instead of ending the whole lesson.
            EnterResourceBattle();
            Assert.That(PracticeComponent<BattleBootstrapper>().CurrentBattleState.Player.Hand.CardIds, Is.EqualTo(hand));
            Assert.That(RealAccountState(), Is.EqualTo(account));
            foreach (var entry in runFields) Assert.That(entry.Key.GetValue(null), Is.EqualTo(entry.Value), entry.Key.Name);
        }

        private Text DialogueText() => _host.GetComponentsInChildren<Text>(true).Single(x => x.name == "DialogueText");

        [Test]
        public void PreviousReviewsVisitedDialogueWithoutRewindingOrSkippingTheLesson()
        {
            var controller = Create();
            var first = DialogueText().text;
            Assert.That(Button("PreviousButton").interactable, Is.False);
            Button("PreviousButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(first));
            Button("NextButton").onClick.Invoke(); var second = DialogueText().text;
            Button("NextButton").onClick.Invoke(); var current = DialogueText().text;
            var step = controller.Session.StepIndex;
            Button("PreviousButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(second));
            Button("PreviousButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(first));
            Assert.That(Button("PreviousButton").interactable, Is.False);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Button("NextButton").onClick.Invoke(); Button("NextButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(current));
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step + 1));
        }

        [Test]
        public void ReviewingARequiredPracticeBlocksInputAndRestoresItsHiddenNextAndAuras()
        {
            var controller = Create(); EnterDeckBuilding(); AdvanceToAction(controller, TutorialAction.PreviewOffer);
            HoldRelease(Offer()); // The actual next action is selecting a card.
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.PickCard));
            var current = DialogueText().text; var step = controller.Session.StepIndex;
            Button("PreviousButton").onClick.Invoke();
            Assert.That(Button("NextButton").gameObject.activeSelf, Is.True);
            Assert.That(VisiblePracticeAuras(), Is.Empty);
            var blocker = _host.GetComponentsInChildren<TutorialPracticeInputBlocker>(true).Single();
            Assert.That(blocker.gameObject.activeSelf, Is.True);
            Assert.That(blocker.IsRaycastLocationValid(Vector2.zero, null), Is.True);
            ShortTap(Offer()); HoldReleaseWhileReviewing();
            Assert.That(controller.Session.ManualPickCount, Is.Zero);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Button("NextButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(current));
            AssertPracticeFeedback(3);
            Assert.That(blocker.gameObject.activeSelf, Is.False);
            Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step), "Review must not complete an unperformed action.");
            ShortTap(Offer());
            Assert.That(controller.Session.ManualPickCount, Is.EqualTo(1));
        }

        private void HoldReleaseWhileReviewing()
        {
            var target = Offer(); var data = Press(target); AdvanceHold(target, .5f);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
        }

        [Test]
        public void ReviewingCompletedCardSelectionDoesNotAddAnotherCardOrResetOffers()
        {
            var account = RealAccountState();
            var controller = Create(); EnterDeckBuilding(); AdvanceToAction(controller, TutorialAction.PreviewOffer);
            HoldRelease(Offer()); ShortTap(Offer());
            var cards = controller.Session.DraftCardIds.ToArray();
            var offers = controller.Session.CurrentOfferCardIds.ToArray();
            var step = controller.Session.StepIndex; var current = DialogueText().text;
            Button("PreviousButton").onClick.Invoke();
            ShortTap(Offer());
            Button("NextButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(current));
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Assert.That(controller.Session.ManualPickCount, Is.EqualTo(1));
            Assert.That(controller.Session.DraftCardIds, Is.EqualTo(cards));
            Assert.That(controller.Session.CurrentOfferCardIds, Is.EqualTo(offers));
            Assert.That(RealAccountState(), Is.EqualTo(account));
        }

        [Test]
        public void PreviousAcrossChapterBoundaryKeepsCurrentSceneAndSpentPracticeTickets()
        {
            var controller = Create(); SelectChapter(TutorialSession.DeckChapter); AdvanceToAction(controller, TutorialAction.StartRun);
            var instruction = DialogueText().text;
            RealStartButton().onClick.Invoke();
            Assert.That(Button("PreviousButton").interactable, Is.False, "Do not navigate during additive scene loading.");
            AttachCurrentScene();
            var scene = controller.PracticeSceneName;
            var step = controller.Session.StepIndex;
            Button("PreviousButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(instruction));
            Assert.That(controller.PracticeSceneName, Is.EqualTo(scene));
            Assert.That(controller.IsPracticeSceneReady, Is.True);
            Assert.That(controller.Session.PracticeTickets, Is.Zero);
            Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Assert.That(controller.Session.PracticeTickets, Is.Zero);
        }

        [Test]
        public void ChapterChoiceClearsReviewHistoryAndModalBlocksPrevious()
        {
            var controller = Create(); Button("NextButton").onClick.Invoke(); Button("NextButton").onClick.Invoke();
            var current = DialogueText().text;
            Button("TutorialSelectionButton").onClick.Invoke();
            Button("PreviousButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(current));
            Button("Chapter2").onClick.Invoke(); AttachCurrentScene();
            Assert.That(Button("PreviousButton").interactable, Is.False);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(TutorialSession.SecondChapterStep));
            Button("NextButton").onClick.Invoke();
            Button("PreviousButton").onClick.Invoke();
            Button("TutorialSelectionButton").onClick.Invoke(); Button("Chapter1").onClick.Invoke(); AttachCurrentScene();
            Assert.That(Button("PreviousButton").interactable, Is.False);
            Assert.That(controller.Session.StepIndex, Is.Zero);
        }

        [Test]
        public void FirstTopicUsesLocalCardsAndRequiresThePondHoldWithoutPicking()
        {
            var controller = Create();
            Button("NextButton").onClick.Invoke();
            var map = _host.GetComponentsInChildren<Image>().Single(image => image.name == "World");
            Assert.That(map.sprite, Is.Not.Null);
            for (var i = 0; i < 10 && controller.IsPracticeSceneReady; i++)
                Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.IsCardExample, Is.True);
            AttachCurrentScene();
            AdvanceToAction(controller, TutorialAction.PreviewPond);
            AssertPracticeFeedback(1);
            ShortTap(Offer(1));
            HoldRelease(Offer(0));
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.PreviewPond));
            HoldRelease(Offer(1));
            Assert.That(controller.Session.PracticeTickets, Is.EqualTo(3));
            Assert.That(controller.Session.DraftCardIds, Is.Empty);
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.StartRun));
            AttachCurrentScene();
            Assert.That(controller.PracticeSceneName, Is.EqualTo("GameStart_VSlice"));
        }

        [Test]
        public void ReviewingResourceTopicRestoresTheVisualAidForTheDisplayedDialogue()
        {
            var controller = Create();
            SelectChapter(TutorialSession.CardChapter);
            while (controller.Session.CurrentStep.Cue != TutorialCue.Resources) Button("NextButton").onClick.Invoke();
            var resources = _host.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == "CivilizationResources");
            var gold = _host.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == "GoldSubstitution");
            var goldOnly = _host.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == "BattleGold");
            Button("NextButton").onClick.Invoke();
            Assert.That(goldOnly.gameObject.activeSelf, Is.True);
            Button("PreviousButton").onClick.Invoke();
            Assert.That(resources.gameObject.activeSelf, Is.True);
            Assert.That(gold.gameObject.activeSelf, Is.False);
            Button("NextButton").onClick.Invoke();
            Assert.That(resources.gameObject.activeSelf, Is.False);
            Assert.That(goldOnly.gameObject.activeSelf, Is.True);
            Button("NextButton").onClick.Invoke();
            Assert.That(gold.gameObject.activeSelf, Is.True);
        }

        [TestCase(500f, 230f)]
        [TestCase(1600f, 160f)]
        public void PreviousSitsLeftOfNextWithoutCoveringDialogue(float width, float height)
        {
            Create();
            var panel = (RectTransform)DialogueText().transform.parent;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(width, height);
            typeof(TutorialSceneController).GetMethod("RefreshDialogueNavigationLayout", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_controller, null);
            var previous = Button("PreviousButton").GetComponent<RectTransform>();
            var next = Button("NextButton").GetComponent<RectTransform>();
            Rect Bounds(RectTransform child)
            {
                var corners = new Vector3[4]; child.GetWorldCorners(corners);
                var min = (Vector2)panel.InverseTransformPoint(corners[0]);
                var max = (Vector2)panel.InverseTransformPoint(corners[2]);
                return new Rect(min, max-min);
            }
            var left = Bounds(previous); var right = Bounds(next); var text = Bounds(DialogueText().rectTransform);
            Assert.That(left.xMax, Is.LessThan(right.xMin));
            Assert.That(text.Overlaps(left) || text.Overlaps(right), Is.False);
            Assert.That(panel.rect.Contains(left.min) && panel.rect.Contains(right.max), Is.True);
            Assert.That(left.height, Is.GreaterThanOrEqualTo(44f));
            Assert.That(text.height, Is.GreaterThan(45f));
        }

        [Test]
        public void BattleReviewPreservesMulliganAndCancellationDoesNotAccumulateHistory()
        {
            var controller = Create();
            EnterResourceBattle();
            var battle = PracticeComponent<BattleBootstrapper>();
            Button("NextButton").onClick.Invoke();
            var state = battle.CurrentBattleState;
            var hand = state.Player.Hand.CardIds.ToArray();
            var step = controller.Session.StepIndex;
            var instruction = DialogueText().text;
            Button("PreviousButton").onClick.Invoke();
            var intro = DialogueText().text;
            battle.TutorialMulliganSelectionChanged(true);
            Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            Button("NextButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(instruction));
            Assert.That(battle.CurrentBattleState, Is.SameAs(state));
            Assert.That(state.Player.Hand.CardIds, Is.EqualTo(hand));
            Assert.That(state.Phase, Is.EqualTo(PhaseType.Mulligan));
            for (var i = 0; i < 3; i++)
            {
                battle.TutorialMulliganSelectionChanged(true);
                Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.ConfirmMulligan));
                battle.TutorialMulliganSelectionChanged(false);
                Assert.That(controller.Session.StepIndex, Is.EqualTo(step));
            }
            Button("PreviousButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(intro));
            Button("PreviousButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(intro), "Direct entry has no previous chapter in its history.");
        }

        [Test]
        public void BattleResolutionLocksPreviousUntilTheActionCompletes()
        {
            var controller = Create();
            EnterResourceBattle();
            Button("NextButton").onClick.Invoke();
            var battle = PracticeComponent<BattleBootstrapper>(); var instruction = DialogueText().text;
            var resolving = typeof(BattleBootstrapper).GetField("_tutorialResolving", BindingFlags.Instance | BindingFlags.NonPublic);
            var refresh = typeof(TutorialSceneController).GetMethod("RefreshBattlePracticeInput", BindingFlags.Instance | BindingFlags.NonPublic);
            resolving.SetValue(battle, true); refresh.Invoke(controller, null);
            Assert.That(Button("PreviousButton").interactable, Is.False);
            Button("PreviousButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(instruction));
            resolving.SetValue(battle, false); refresh.Invoke(controller, null);
            Assert.That(Button("PreviousButton").interactable, Is.True);
        }

        [Test]
        public void ReviewingTheFarewellDoesNotExitUntilCurrentFinishIsPressed()
        {
            var controller = Create(); var returned = 0; controller.ConfigureReturnAction(() => returned++);
            SelectChapter(TutorialSession.ShopChapter);
            while (controller.Session.CurrentStep.Cue != TutorialCue.UpgradeMaximum)
            {
                Assert.That(Button("NextButton").gameObject.activeSelf, Is.True, "Topic 4 has no required practice.");
                Button("NextButton").onClick.Invoke();
                if (!controller.IsPracticeSceneReady) AttachCurrentScene();
            }
            Button("NextButton").onClick.Invoke();
            AttachCurrentScene();
            Assert.That(controller.Session.IsComplete, Is.True);
            var farewell = DialogueText().text;
            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.TutorialConclusion));
            Button("PreviousButton").onClick.Invoke();
            Assert.That(Button("NextButton").GetComponentInChildren<Text>().text, Is.EqualTo("다음"));
            Button("NextButton").onClick.Invoke();
            Assert.That(DialogueText().text, Is.EqualTo(farewell));
            Assert.That(returned, Is.Zero);
            Assert.That(Button("NextButton").GetComponentInChildren<Text>().text, Is.EqualTo("튜토리얼 마치기"));
            Button("NextButton").onClick.Invoke();
            Assert.That(returned, Is.EqualTo(1));
        }

        [Test]
        public void TutorialSceneGuideIdleFramesHaveNoMissingSpritesAndControllerSkipsNullSlots()
        {
            var tutorialScene = EditorSceneManager.OpenScene("Assets/Tutorial_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var sceneController = InScene<TutorialSceneController>(tutorialScene).Single();
                var serializedFrames = Field<Sprite[]>(sceneController, "_guideIdleFrames");
                Assert.That(serializedFrames, Is.Not.Null);
                Assert.That(serializedFrames.Length, Is.GreaterThanOrEqualTo(3));
                Assert.That(serializedFrames.All(s => s != null), Is.True,
                    "Tutorial_VSlice _guideIdleFrames must not contain missing/null sprite references that flash white.");
            }
            finally
            {
                EditorSceneManager.CloseScene(tutorialScene, true);
            }

            var tex = new Texture2D(4, 4);
            var validSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            try
            {
                var controller = Create();
                controller.Configure(new[] { null, validSprite, null }, null);
                var refresh = typeof(TutorialSceneController).GetMethod("RefreshGuidePortrait", BindingFlags.Instance | BindingFlags.NonPublic);
                refresh.Invoke(controller, null);
                var guide = _host.GetComponentsInChildren<Image>(true).First(x => x.name == "GuidePortrait");
                Assert.That(guide.sprite, Is.EqualTo(validSprite),
                    "Null idle frames must be filtered out so the guide portrait never flashes white.");
            }
            finally
            {
                Object.DestroyImmediate(validSprite);
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void DeckBuildingTutorialNextDialogueDoesNotReplayOfferEntranceEffects()
        {
            var controller = Create();
            EnterDeckBuilding();

            var draftPresenter = PracticeComponent<DraftOverlayPresenter>();
            var auras = draftPresenter.GetComponentsInChildren<DraftCardRarityAuraView>(true);
            var effects = draftPresenter.GetComponentInChildren<DraftSceneEffectsController>(true);
            Assert.That(auras.Length, Is.EqualTo(3));
            Assert.That(effects, Is.Not.Null);

            // Initial entry plays the opening presentation once.
            Assert.That(auras.All(a => a.IsPlayingEntrance), Is.True);
            Assert.That(effects.IsLegendaryOpeningActive, Is.True);

            // Complete initial animations.
            foreach (var aura in auras) aura.AdvanceAnimation(0.5f);
            effects.AdvanceEffects(1.0f);
            Assert.That(auras.All(a => !a.IsPlayingEntrance), Is.True);
            Assert.That(effects.IsLegendaryOpeningActive, Is.False);

            // Clicking Next on GaebangChief's dialogue while on the same offer must NOT replay entrance/burst.
            Assert.That(Button("NextButton").gameObject.activeSelf, Is.True);
            Button("NextButton").onClick.Invoke();
            Assert.That(auras.All(a => !a.IsPlayingEntrance), Is.True,
                "Advancing tutorial dialogue must not replay card entrance animation.");
            Assert.That(effects.IsLegendaryOpeningActive, Is.False,
                "Advancing tutorial dialogue must not replay legendary opening burst.");
        }

        [Test]
        public void SkipClosesTheNativePreviewAndRequestsReturnOnlyOnce()
        {
            var controller = Create(); EnterDeckBuilding(); AdvanceToAction(controller, TutorialAction.PreviewOffer);
            var target = Offer(); var data = Press(target); AdvanceHold(target, .5f);
            var requests = 0; controller.ConfigureReturnAction(() => requests++);
            Button("SkipButton").onClick.Invoke(); Button("SkipButton").onClick.Invoke();
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            Assert.That(requests, Is.EqualTo(1)); Assert.That(controller.Session.IsExited, Is.True);
            Assert.That(controller.Session.ManualPickCount, Is.Zero);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(target.GetComponent<CardHoldPreview>()), Is.False);
            Assert.That(VisiblePracticeAuras(), Is.Empty);
        }

        [Test]
        public void TutorialDraftLobby_UsesModernTacticalMapIconsAndDeckComposition_AndHidesLegacyText()
        {
            var controller = Create();
            EnterDeckBuilding();
            AdvanceToAction(controller, TutorialAction.PreviewOffer);
            HoldRelease(Offer());
            ShortTap(Offer());
            AdvanceToAction(controller, TutorialAction.RerollOffer);
            ShortTap(RerollButton().gameObject);
            ShortTap(Offer());
            ShortTap(Button("NextButton").gameObject); // CompleteDeck -> Draft_VSlice
            AttachCurrentScene();

            var draft = PracticeComponent<DraftSceneController>();
            Assert.That(draft.transform.Find("DraftMap")?.gameObject.activeSelf, Is.True, "Modern DraftMap backdrop must be active in tutorial.");
            var scoreRoot = draft.transform.Find("RunStatusPanel/Score");
            Assert.That(scoreRoot != null && scoreRoot.gameObject.activeInHierarchy, Is.True, "Modern Win/Loss Score icons must be active.");
            Assert.That(draft.TutorialRunRecordRect, Is.SameAs(scoreRoot));
            Assert.That(scoreRoot.Find("Wins")?.GetComponent<Text>()?.text, Is.EqualTo("0"));
            Assert.That(scoreRoot.Find("Losses")?.GetComponent<Text>()?.text, Is.EqualTo("0"));
            Assert.That(Field<Text>(draft, "_recordText").gameObject.activeSelf, Is.False, "Legacy 'Wins: 0' text must stay hidden.");
            Assert.That(draft.transform.Find("DeckPanel/DeckComposition")?.gameObject.activeInHierarchy, Is.True, "Modern DeckComposition must show in tutorial.");
            Assert.That(Field<Button>(draft, "_returnToStartButton")?.gameObject.activeSelf, Is.False, "Return button must hide behind tutorial Skip/Select controls.");
        }

        [Test]
        public void ChapterOneGoblinCostAid_DisplaysCardAttackAndHpStats()
        {
            var controller = Create();
            for (var i = 0; i < 5; i++) Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.CardCost));
            var goblinImage = _host.GetComponentsInChildren<Image>(true).First(i => i.name == "Goblin");
            var overlay = goblinImage.GetComponent<OwnedCardFaceStatOverlay>();
            Assert.That(overlay, Is.Not.Null);
            Assert.That(overlay.IsActive, Is.True);
            Assert.That(overlay.LeftStatText.text, Is.EqualTo("20"));
            Assert.That(overlay.RightStatText.text, Is.EqualTo("20"));
        }

        [Test]
        public void ChapterOneContinentsMapAndManaPondHighlight_MatchUpdatedRequirements()
        {
            var controller = Create();
            Button("NextButton").onClick.Invoke();
            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.Civilizations));
            var world = _host.GetComponentsInChildren<Image>(true).Single(i => i.name == "World");
            Assert.That(world.sprite, Is.Not.Null);
            Assert.That(world.sprite.texture.width, Is.GreaterThanOrEqualTo(1024));
            Assert.That(world.sprite.texture.filterMode, Is.EqualTo(FilterMode.Bilinear));

            for (var i = 0; i < 10 && controller.IsPracticeSceneReady; i++)
                Button("NextButton").onClick.Invoke();
            AttachCurrentScene();
            AdvanceToAction(controller, TutorialAction.PreviewPond);
            Assert.That(controller.Session.CurrentStep.Dialogue, Does.EndWith("마나의 샘 카드를 꾹 눌러보게."));

            // Advance PlayMode aura frames to ensure DraftCardRarityAuraView.Update preserves the tutorial focus dim/scale.
            var draftPresenter = PracticeComponent<DraftOverlayPresenter>();
            foreach (var aura in draftPresenter.GetComponentsInChildren<DraftCardRarityAuraView>(true))
                aura.AdvanceAnimation(0.5f);

            // ManaPond (index 1) stays full brightness & focused while non-target cards (0 & 2) are softly dimmed.
            var offer0Group = Offer(0).GetComponent<CanvasGroup>();
            var offer1Group = Offer(1).GetComponent<CanvasGroup>();
            var offer2Group = Offer(2).GetComponent<CanvasGroup>();
            Assert.That(offer0Group != null && offer0Group.alpha < 0.5f, Is.True, "Non-target offer 0 should dim during PreviewPond even after aura tick.");
            Assert.That(offer1Group == null || offer1Group.alpha >= 0.99f, Is.True, "ManaPond offer 1 must stay full brightness.");
            Assert.That(Offer(1).transform.localScale.x, Is.GreaterThan(1.02f), "ManaPond offer 1 must scale up slightly for focus.");
            Assert.That(offer2Group != null && offer2Group.alpha < 0.5f, Is.True, "Non-target offer 2 should dim during PreviewPond even after aura tick.");
            AssertPracticeFeedback(1);
        }

        [Test]
        public void TutorialBattle_AllowsFreeHandExpandAndCollapseOnAnyHandCard_WhileStillBlockingWrongSelection()
        {
            var controller = Create();
            SelectChapter(TutorialSession.ResourceChapter);
            for (var guard = 0; guard < 60 && controller.Session.CurrentStep.RequiredAction != TutorialAction.SelectManaPond; guard++)
            {
                if (!controller.IsPracticeSceneReady) AttachCurrentScene();
                FinishBattlePresentation();
                if (controller.Session.WaitingForAction) PerformPracticeAction(controller.Session.CurrentStep.RequiredAction);
                else Button("NextButton").onClick.Invoke();
            }
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.SelectManaPond));

            var battle = PracticeComponent<BattleBootstrapper>();
            var input = PracticeComponent<BattlePlayerInputController>();
            var hand = battle.TutorialScreen.TutorialHand;
            Assert.That(hand, Is.Not.Null);
            Assert.That(input, Is.Not.Null);

            // Collapse the hand, then click a NON-ManaPond card in the hand -> hand must expand freely!
            hand.SetExpanded(false);
            Assert.That(hand.IsExpanded, Is.False);
            var nonTargetCard = hand.HandCardViews.First(v => v != null && v.HasCard && v.CardId != "ManaPond");
            var nonTargetArt = nonTargetCard.GetComponent<Project333.Runtime.Presentation.Hand.HandCardTextView>()?.TutorialArtwork;
            Assert.That(nonTargetArt, Is.Not.Null);
            var nonTargetRect = nonTargetArt.rectTransform;
            var nonTargetScreenPoint = RectTransformUtility.WorldToScreenPoint(null, nonTargetRect.TransformPoint(nonTargetRect.rect.center));
            var allowsPointer = (bool)typeof(TutorialSceneController)
                .GetMethod("AllowsBattlePracticePointer", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(controller, new object[] { nonTargetScreenPoint, null });
            Assert.That(allowsPointer, Is.True, "Tutorial pointer blocker must pass clicks on any hand card during Main phase so hand expansion works.");

            var handleClick = typeof(BattlePlayerInputController).GetMethod("HandleHandCardClicked", BindingFlags.Instance | BindingFlags.NonPublic);
            handleClick.Invoke(input, new object[] { nonTargetCard });

            Assert.That(hand.IsExpanded, Is.True, "Clicking any card in a collapsed hand must expand the hand during tutorial.");
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.SelectManaPond),
                "Expanding via another card must not falsely advance SelectManaPond.");

            // Clicking a non-target card while expanded must still NOT select or advance the step.
            handleClick.Invoke(input, new object[] { nonTargetCard });
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.SelectManaPond));

            // Collapsing again works freely, and clicking ManaPond while expanded completes SelectManaPond.
            hand.SetExpanded(false);
            Assert.That(hand.IsExpanded, Is.False);
            handleClick.Invoke(input, new object[] { nonTargetCard });
            Assert.That(hand.IsExpanded, Is.True);
            var manaPondCard = hand.HandCardViews.First(v => v != null && v.HasCard && v.CardId == "ManaPond");
            handleClick.Invoke(input, new object[] { manaPondCard });
            Assert.That(controller.Session.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.SummonManaPond));
        }

        [Test]
        public void ChapterFourDamageTypeComparison_DisplaysLargeAtScreenCenterWithoutOverlappingDialogue()
        {
            var controller = Create();
            SelectChapter(TutorialSession.CombatChapter);
            for (var guard = 0; guard < 60 && controller.Session.CurrentStep.Cue != TutorialCue.DamageTypes; guard++)
            {
                if (!controller.IsPracticeSceneReady) AttachCurrentScene();
                FinishBattlePresentation();
                if (controller.Session.WaitingForAction) PerformPracticeAction(controller.Session.CurrentStep.RequiredAction);
                else Button("NextButton").onClick.Invoke();
            }

            Assert.That(controller.Session.CurrentStep.Cue, Is.EqualTo(TutorialCue.DamageTypes));
            FinishBattlePresentation();
            VisiblePracticeAuras();

            var chartRect = _host.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "DamageTypeComparison");
            Assert.That(chartRect.gameObject.activeInHierarchy, Is.True);
            var centerX = (chartRect.anchorMin.x + chartRect.anchorMax.x) * 0.5f;
            var widthFrac = chartRect.anchorMax.x - chartRect.anchorMin.x;
            var heightFrac = chartRect.anchorMax.y - chartRect.anchorMin.y;
            Assert.That(centerX, Is.InRange(0.45f, 0.55f), "DamageTypeComparison must be horizontally centered.");
            Assert.That(widthFrac, Is.GreaterThanOrEqualTo(0.65f), "DamageTypeComparison must display large across center.");
            Assert.That(heightFrac, Is.GreaterThanOrEqualTo(0.42f), "DamageTypeComparison must have generous height.");

            var dialoguePanel = _host.GetComponentsInChildren<RectTransform>(true).First(x => x.name == "DialoguePanel");
            Assert.That(ScreenRect(chartRect).Overlaps(ScreenRect(dialoguePanel)), Is.False,
                "Centered DamageTypeComparison must not overlap the top Battle dialogue panel.");
        }
    }

    public sealed class TutorialPlayModeRegressionTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            TutorialRuntimeIsolation.CancelEntry();
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ChapterThreeEntry_OpensMulliganWithoutCombatLogNullCrash()
        {
            EditorSceneManager.OpenScene("Assets/Tutorial_VSlice.unity", OpenSceneMode.Single);
            yield return new EnterPlayMode();
            yield return VerifyChapterThreeMulliganInPlayMode();
            yield return new ExitPlayMode();
        }

        private static IEnumerator VerifyChapterThreeMulliganInPlayMode()
        {
            yield return null;
            var tut = Object.FindFirstObjectByType<TutorialSceneController>();
            Assert.That(tut, Is.Not.Null);
            tut.Session.SelectChapter(TutorialSession.ResourceChapter);
            typeof(TutorialSceneController).GetMethod("PresentStep", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(tut, null);

            var deadline = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < deadline && !tut.IsPracticeSceneReady)
                yield return null;
            Assert.That(tut.IsPracticeSceneReady, Is.True, "Battle_VSlice failed to become ready in tutorial Chapter 3.");
            Assert.That(tut.PracticeSceneName, Is.EqualTo("Battle_VSlice"));

            yield return new WaitForSecondsRealtime(0.2f);
            var battle = Object.FindFirstObjectByType<BattleBootstrapper>(FindObjectsInactive.Include);
            Assert.That(battle, Is.Not.Null);
            Assert.That(battle.CurrentBattleState?.Phase, Is.EqualTo(PhaseType.Mulligan));
            var mulligan = battle.TutorialScreen?.TutorialMulligan;
            Assert.That(mulligan, Is.Not.Null);
            Assert.That(mulligan.gameObject.activeInHierarchy, Is.True, "Mulligan overlay must be visible on tutorial battle entry.");
            Assert.That(mulligan.IsSessionActive, Is.True, "Mulligan session must be active on tutorial battle entry.");
            Assert.That(battle.CombatLogEntries.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(battle.CombatLogEntries[0], Is.Not.Null, "Tutorial combat log entry must carry structured DTO.");
        }
    }
}
