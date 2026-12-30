using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Startup;
using Project333.Runtime.Presentation.Tutorial;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class IntroTutorialPresentationTests
    {
        private const string CatalogAssetPath =
            "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) UnityEngine.Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
            IntroTutorialEntry.ClearAllStateForTests();
            FirstRealDeckBuildingGuideBridge.Clear();
            TutorialRuntimeIsolation.CancelEntry();
        }

        [Test]
        public void Paginator_SplitsAllIntroScriptsIntoCompactPages_WithoutDroppingAnyCharacter()
        {
            var scriptField = typeof(IntroTutorialStep).GetField(
                "Script",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(scriptField, "Expected IntroTutorialStep.Script field.");
            var steps = (IReadOnlyList<IntroTutorialStep>)scriptField.GetValue(null);
            Assert.Greater(steps.Count, 20);

            foreach (var step in steps)
            {
                var pages = IntroDialoguePaginator.Split(step.Dialogue);
                if (string.IsNullOrWhiteSpace(step.Dialogue))
                {
                    Assert.AreEqual(0, pages.Count, $"Cue {step.Cue} should have 0 pages.");
                    continue;
                }

                Assert.GreaterOrEqual(pages.Count, 1, $"Cue {step.Cue} should produce at least 1 page.");
                var joined = StripWhitespace(string.Concat(pages));
                var original = StripWhitespace(step.Dialogue);
                Assert.AreEqual(original, joined, $"Paginator altered characters on cue {step.Cue}.");
            }

            // Verify script #10 preserves user's exact Gold description verbatim.
            IntroTutorialStep resourceStep = default;
            foreach (var s in steps) if (s.Cue == IntroCue.Resources) resourceStep = s;
            var resPages = IntroDialoguePaginator.Split(resourceStep.Dialogue);
            Assert.AreEqual(
                StripWhitespace("왼쪽 아래에는 자네의 자원이, 위에는 상대의 자원이 표시되네. 자원의 종류는 마나, 기, 전력, 골드 이렇게 총 4가지가 있네. 내 턴이 될 때마다 3골드를 기본적으로 지급받네."),
                StripWhitespace(string.Concat(resPages)));
        }

        [Test]
        public void SpotlightView_SupportsMultipleSimultaneousCutouts_AndNeverBlocksRaycasts()
        {
            var host = Track(new GameObject("SpotlightHost", typeof(RectTransform)));
            var spotlight = host.AddComponent<IntroTutorialSpotlightView>();
            spotlight.Initialize(host.transform, IntroTutorialSceneController.BoardSpotlightSortingOrder);

            var r1 = new Rect(-200f, -100f, 120f, 160f);
            var r2 = new Rect(80f, -100f, 120f, 160f);
            var r3 = new Rect(-50f, 120f, 140f, 80f);
            spotlight.SetTargets(new[]
            {
                new IntroSpotlightTargetSpec(r1, 8f),
                new IntroSpotlightTargetSpec(r2, 8f),
                new IntroSpotlightTargetSpec(r3, 8f)
            }, dimOutside: true);

            Assert.IsTrue(spotlight.IsDimActive);
            Assert.AreEqual(3, spotlight.ActiveHighlightCount);
            Assert.AreEqual(3, spotlight.ResolvedTargetRects.Count);

            foreach (var graphic in host.GetComponentsInChildren<Graphic>(true))
            {
                Assert.IsFalse(graphic.raycastTarget, $"Spotlight graphic '{graphic.name}' must not intercept raycasts.");
            }

            spotlight.RefreshLayout(temporarilyHidden: true);
            Assert.IsFalse(spotlight.IsDimActive);
            Assert.AreEqual(0, spotlight.ActiveHighlightCount);

            spotlight.SetSortingOrder(IntroTutorialSceneController.ResourceSpotlightSortingOrder);
            Assert.AreEqual(IntroTutorialSceneController.ResourceSpotlightSortingOrder, spotlight.SortingOrder);
        }

        [Test]
        public void PointerView_WaitsIdleDelay_HidesOnInput_ResumesOnCancel_AndBlocksNoRaycasts()
        {
            var canvasGo = Track(new GameObject("PointerHostCanvas", typeof(RectTransform), typeof(Canvas)));
            var hostRect = (RectTransform)canvasGo.transform;
            hostRect.sizeDelta = new Vector2(1920f, 1080f);

            var targetGo = Track(new GameObject("Target", typeof(RectTransform)));
            var targetRect = (RectTransform)targetGo.transform;
            targetRect.SetParent(hostRect, false);
            targetRect.sizeDelta = new Vector2(160f, 160f);

            var pointerGo = Track(new GameObject("Pointer", typeof(RectTransform)));
            var pointer = pointerGo.AddComponent<IntroTutorialPointerView>();
            pointer.Initialize(hostRect);
            pointer.IdleDelaySeconds = 1.0f;

            pointer.SetGuidance(IntroPointerMode.Tap, targetRect);
            pointer.Tick(0.5f);
            Assert.IsFalse(pointer.IsVisible, "Pointer must stay hidden before idle delay elapses.");

            pointer.Tick(0.6f);
            Assert.IsTrue(pointer.IsVisible, "Pointer should become visible after idle delay.");

            pointer.NotifyInteractionStarted();
            Assert.IsFalse(pointer.IsVisible, "Pointer must hide immediately on interaction start.");

            pointer.NotifyInteractionCancelled();
            pointer.Tick(0.4f);
            Assert.IsFalse(pointer.IsVisible, "Pointer should wait idle delay again after cancel.");
            pointer.Tick(0.8f);
            Assert.IsTrue(pointer.IsVisible, "Pointer should reappear after cancel + idle delay.");

            foreach (var graphic in pointerGo.GetComponentsInChildren<Graphic>(true))
            {
                Assert.IsFalse(graphic.raycastTarget, $"Pointer graphic '{graphic.name}' must not intercept raycasts.");
            }
        }

        [Test]
        public void FirstRealDeckBuildingGuide_ShowsThreeLinesAndRerollHighlight_OnlyInRealDeckBuilding()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.IsNotNull(catalog);

            var hostObj = Track(new GameObject("DraftHost"));
            var fakeHost = hostObj.AddComponent<FakeDraftHost>();
            fakeHost.Catalog = catalog;

            var presenterGo = Track(new GameObject("DraftOverlayPresenter", typeof(DraftOverlayPresenter)));
            var presenter = presenterGo.GetComponent<DraftOverlayPresenter>();
            var visualVerField = typeof(DraftOverlayPresenter).GetField(
                "_deckBuildingVisualVersion",
                BindingFlags.NonPublic | BindingFlags.Instance);
            visualVerField?.SetValue(presenter, 1);
            presenter.Bind(fakeHost);
            presenter.SetRerollState(0, 3);

            var offer1 = BuildOffer(catalog, 1, true, "BlueDragon", "RedDragon", "Phoenix");
            var offer2 = BuildOffer(catalog, 2, false, "Goblin", "ManaWeaver", "SkeletonArcher");
            var offer3 = BuildOffer(catalog, 3, false, "ManaPond", "OrcWarrior", "firebolt");

            // 1. Not configured -> never shown.
            FirstRealDeckBuildingGuideBridge.Clear();
            presenter.ShowOffer(offer1, Array.Empty<string>());
            var guide = presenter.GetComponent<FirstRealDeckBuildingGuide>();
            Assert.IsTrue(guide == null || !guide.IsPanelVisible, "Guide must not show when not requested.");

            // 2. Tutorial mode -> never shown even when requested.
            var completedCount = 0;
            FirstRealDeckBuildingGuideBridge.Configure(true, () => completedCount++);
            presenter.BindTutorial(fakeHost, null, () => true, 0);
            presenter.ShowOffer(offer1, Array.Empty<string>());
            guide = presenter.GetComponent<FirstRealDeckBuildingGuide>();
            Assert.IsTrue(guide == null || !guide.IsPanelVisible, "Guide must never show in tutorial mode.");
            Assert.AreEqual(0, completedCount);

            // 3. Real non-tutorial deck building -> shows 3 authored lines & highlights Reroll on 2nd offer.
            presenter.Bind(fakeHost);
            presenter.SetRerollState(0, 3);
            presenter.ShowOffer(offer1, Array.Empty<string>());
            guide = presenter.GetComponent<FirstRealDeckBuildingGuide>();
            Assert.IsNotNull(guide);
            Assert.IsTrue(guide.IsPanelVisible);
            Assert.AreEqual(FirstRealDeckBuildingGuide.FirstOfferLine, guide.CurrentText);
            Assert.IsFalse(guide.IsRerollHighlighted);

            // Dismiss 1st tip -> hidden until 2nd offer arrives.
            guide.ClickActionFromUi();
            Assert.IsFalse(guide.IsPanelVisible);

            // 2nd real offer -> shows reroll guide + highlights Reroll button cleanly.
            presenter.ShowOffer(offer2, new[] { "BlueDragon" });
            Assert.IsTrue(guide.IsPanelVisible);
            Assert.AreEqual(FirstRealDeckBuildingGuide.SecondOfferRerollLine, guide.CurrentText);
            Assert.IsTrue(guide.IsRerollHighlighted);

            // Click [다음] -> closing 33-card line, reroll highlight cleared.
            guide.ClickActionFromUi();
            Assert.IsTrue(guide.IsPanelVisible);
            Assert.AreEqual(FirstRealDeckBuildingGuide.ClosingLine, guide.CurrentText);
            Assert.IsFalse(guide.IsRerollHighlighted);
            Assert.AreEqual(0, completedCount);

            // Click [확인] -> completes cleanly once and clears bridge flag.
            guide.ClickActionFromUi();
            Assert.IsFalse(guide.IsPanelVisible);
            Assert.AreEqual(1, completedCount);
            Assert.IsFalse(FirstRealDeckBuildingGuideBridge.ShouldShow);

            // 3rd real offer -> never reappears.
            presenter.ShowOffer(offer3, new[] { "BlueDragon", "Goblin" });
            Assert.IsFalse(guide.IsPanelVisible);
            Assert.AreEqual(1, completedCount);
        }

        [UnityTest]
        public IEnumerator IntroPlayMode_DetailedTutorialRemainsDefault_WhenIntroNotRequested()
        {
            yield return new EnterPlayMode();
            yield return RunDetailedRemainsDefaultBody();
            yield return new ExitPlayMode();
        }

        private static IEnumerator RunDetailedRemainsDefaultBody()
        {
            IntroTutorialEntry.ClearAllStateForTests();
            TutorialRuntimeIsolation.RequestEntry(1);
            var load = SceneManager.LoadSceneAsync(TutorialSceneController.SceneName, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;

            var detailed = UnityEngine.Object.FindFirstObjectByType<TutorialSceneController>();
            var intro = UnityEngine.Object.FindFirstObjectByType<IntroTutorialSceneController>();
            Assert.IsNotNull(detailed);
            Assert.IsTrue(detailed.enabled, "Detailed 5-chapter tutorial must remain active by default.");
            Assert.IsNotNull(detailed.Session);
            Assert.IsNull(intro, "Intro controller must not spawn without IntroTutorialEntry.RequestEntry.");

            IntroTutorialEntry.ClearAllStateForTests();
            TutorialRuntimeIsolation.CancelEntry();
        }

        [UnityTest]
        public IEnumerator IntroPlayMode_FullWalkthrough_ArcherFirst_WithGift_AndLearnMore()
        {
            yield return new EnterPlayMode();
            yield return RunFullWalkthroughBody(archerFirst: true, hasUnclaimedGift: true, chooseLearnMore: true);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator IntroPlayMode_FullWalkthrough_FireballFirst_DirectDrag_NoGift_ToStart()
        {
            yield return new EnterPlayMode();
            yield return RunFullWalkthroughBody(archerFirst: false, hasUnclaimedGift: false, chooseLearnMore: false);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator IntroPlayMode_SkipMidway_CleansUpAndAllowsCleanReentry()
        {
            yield return new EnterPlayMode();
            yield return RunSkipAndReentryBody();
            yield return new ExitPlayMode();
        }

        private static IEnumerator RunFullWalkthroughBody(bool archerFirst, bool hasUnclaimedGift, bool chooseLearnMore)
        {
            IntroTutorialEntry.ClearAllStateForTests();
            var finishedCount = 0;
            IntroTutorialCompletionResult capturedResult = default;

            IntroTutorialEntry.RequestEntry(hasUnclaimedGift, result =>
            {
                finishedCount++;
                capturedResult = result;
            });

            var load = SceneManager.LoadSceneAsync(TutorialSceneController.SceneName, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;

            var intro = UnityEngine.Object.FindFirstObjectByType<IntroTutorialSceneController>();
            var detailed = UnityEngine.Object.FindFirstObjectByType<TutorialSceneController>();
            Assert.IsNotNull(intro, "IntroTutorialSceneController must spawn when intro entry is requested.");
            Assert.IsTrue(detailed == null || !detailed.enabled, "Detailed controller must stay disabled during intro.");
            Assert.IsNull(detailed?.Session, "Detailed TutorialSession must not be initialized during intro.");

            intro.PresentationTimeScale = 10f;
            yield return WaitUntilReady(intro, "GameStart_VSlice");

            // Verify intro UI omits Previous / ChapterSelection / StepCounter, and has Skip.
            Assert.IsNotNull(intro.SkipButton);
            Assert.IsTrue(intro.SkipButton.gameObject.activeInHierarchy);
            Assert.IsNull(intro.transform.Find("IntroTutorialCanvas/SafeAreaRoot/TutorialSelectionButton"));
            Assert.IsNull(intro.DialoguePanelRect.Find("PreviousButton"));
            Assert.IsNull(intro.DialoguePanelRect.Find("StepCounter"));

            // 01 Welcome -> StartRun (step through all pages of Welcome)
            Assert.AreEqual(IntroCue.Welcome, intro.Session.Cue);
            yield return ClickActionThroughPages(intro, IntroCue.StartRun);
            Assert.AreEqual(IntroCue.StartRun, intro.Session.Cue);
            Assert.IsFalse(intro.ActionButton.gameObject.activeSelf, "[다음] must be hidden during practice.");

            var startCtrl = UnityEngine.Object.FindFirstObjectByType<GameStartSceneController>();
            Assert.IsNotNull(startCtrl);
            startCtrl.StartGameFromUi();
            yield return WaitUntilReady(intro, "DeckBuilding_VSlice");

            // 02 Legendary -> 03 SecondPick -> 04 CompleteDeck
            Assert.AreEqual(IntroCue.Legendary, intro.Session.Cue);
            yield return AdvanceIntermediatePages(intro);
            Assert.IsTrue(intro.CanPractice);
            var firstPick = intro.Session.Offer[0];
            intro.SelectDraftCard(firstPick);
            yield return null;

            Assert.AreEqual(IntroCue.SecondPick, intro.Session.Cue);
            yield return AdvanceIntermediatePages(intro);
            var secondPick = intro.Session.Offer[1];
            intro.SelectDraftCard(secondPick);
            yield return null;

            Assert.AreEqual(IntroCue.CompleteDeck, intro.Session.Cue);
            yield return AdvanceIntermediatePages(intro);
            Assert.AreEqual("계속", intro.ActionButton.GetComponentInChildren<Text>().text);
            intro.ActionButton.onClick.Invoke();
            yield return WaitUntilReady(intro, "Draft_VSlice");

            // 05 StartBattle (33-card deck preserving both player picks; modern Draft lobby)
            Assert.AreEqual(33, intro.Session.DraftCardIds.Count);
            Assert.AreEqual(firstPick, intro.Session.DraftCardIds[0]);
            Assert.AreEqual(secondPick, intro.Session.DraftCardIds[1]);
            Assert.AreEqual(IntroCue.StartBattle, intro.Session.Cue);
            yield return AdvanceIntermediatePages(intro);
            Assert.IsNotNull(intro.PracticeLobby);
            Assert.IsNotNull(intro.PracticeLobby.TutorialBattleButtonRect);
            intro.PracticeLobby.TutorialBattleButtonRect.GetComponent<Button>().onClick.Invoke();
            yield return WaitUntilReady(intro, "Battle_VSlice");

            var battle = intro.PracticeBattle;
            Assert.IsNotNull(battle);
            battle.IntroPresentationTimeScale = 10f;
            // Keep real attack/counterattack/RPG animations enabled on ArcherFirst run so WaitForCounter timing is genuinely verified!
            battle.SetAttackAnimationsEnabledForTests(archerFirst);

            // 06 Mulligan -> cancel test -> 07 ConfirmMulligan
            Assert.AreEqual(IntroCue.Mulligan, intro.Session.Cue);
            Assert.AreEqual(PhaseType.Mulligan, battle.CurrentBattleState.Phase);
            // Multi-page 06 blocks practice until last page
            if (!intro.IsOnLastDialoguePage)
            {
                Assert.IsFalse(intro.CanPractice, "Practice must stay blocked before last page of 06.");
                yield return AdvanceIntermediatePages(intro);
            }
            Assert.IsTrue(intro.CanPractice);

            var mulligan = battle.TutorialScreen.TutorialMulligan;
            Assert.IsNotNull(mulligan);
            yield return WaitWhile(() =>
            {
                var btn = mulligan.TutorialConfirmRect != null ? mulligan.TutorialConfirmRect.GetComponent<Button>() : null;
                return btn == null || !btn.interactable;
            }, 8f);
            mulligan.ToggleCardFromUi(1); // Goblin ON
            Assert.AreEqual(IntroCue.ConfirmMulligan, intro.Session.Cue);
            mulligan.ToggleCardFromUi(1); // Goblin OFF (cancel)
            Assert.AreEqual(IntroCue.Mulligan, intro.Session.Cue, "Unselecting Goblin must return to Mulligan (06).");
            mulligan.ToggleCardFromUi(1); // Goblin ON again
            Assert.AreEqual(IntroCue.ConfirmMulligan, intro.Session.Cue);

            // Fast-finish mulligan result display for deterministic test speed
            var resultSecField = typeof(BattleMulliganOverlayPresenter).GetField(
                "_resultDisplaySeconds",
                BindingFlags.NonPublic | BindingFlags.Instance);
            resultSecField?.SetValue(mulligan, 0.05f);
            mulligan.ConfirmSelectionFromUi();
            yield return WaitWhile(() => intro.Session.Cue == IntroCue.ConfirmMulligan || battle.IsIntroResolving || battle.IsMulliganPresentationActive, 10f);

            // 08 Goal -> 09 Boards -> 10 Resources -> 11 SelectWeaver
            Assert.AreEqual(IntroCue.Goal, intro.Session.Cue);
            Assert.AreEqual(PhaseType.Main, battle.CurrentBattleState.Phase);
            Assert.IsTrue(battle.CurrentBattleState.Player.Hand.Contains("SkeletonArcher"), "SkeletonArcher must replace Goblin.");
            yield return ClickActionThroughPages(intro, IntroCue.Boards);
            if (archerFirst) yield return CheckComparison(intro, horizontal: true);
            yield return ClickActionThroughPages(intro, IntroCue.Resources);
            if (archerFirst) yield return CheckComparison(intro, horizontal: false);
            yield return ClickActionThroughPages(intro, IntroCue.SelectWeaver);

            // 11 SelectWeaver -> 12 SummonWeaver (test direct drag on FireballFirst run; tap+cancel+tap on ArcherFirst run)
            yield return AdvanceIntermediatePages(intro);
            var weaverCard = battle.CurrentBattleState.Player.Hand.GetCardForPlay("ManaWeaver");
            Assert.IsNotNull(weaverCard);
            if (archerFirst)
            {
                battle.TutorialHandInputCompleted(true, "ManaWeaver", weaverCard.RuntimeId);
                Assert.AreEqual(IntroCue.SummonWeaver, intro.Session.Cue);
                battle.NotifyIntroSelectionCancelled();
                Assert.AreEqual(IntroCue.SelectWeaver, intro.Session.Cue, "Cancel selection must return to SelectWeaver.");
                battle.TutorialHandInputCompleted(true, "ManaWeaver", weaverCard.RuntimeId);
                Assert.AreEqual(IntroCue.SummonWeaver, intro.Session.Cue);
                yield return AdvanceIntermediatePages(intro);
            }
            // Summon ManaWeaver (from SummonWeaver or directly from SelectWeaver)
            Assert.IsTrue(battle.TryUsePlayerCardOnTile("ManaWeaver", weaverCard.RuntimeId, PlayerId.Player, IntroTutorialBattle.WeaverTile, out _));
            Assert.AreEqual(1, battle.CurrentBattleState.Player.Resources.Gold, "Gold must drop 3 -> 1.");
            Assert.AreEqual(IntroCue.EndFirst, intro.Session.Cue);

            // 13 EndFirst -> EnemyGoblin -> AfterGoblin -> 14 Income
            yield return AdvanceIntermediatePages(intro);
            battle.EndTurn();
            yield return WaitWhile(() => intro.Session.Cue != IntroCue.Income || battle.IsIntroResolving, 10f);
            Assert.AreEqual(IntroCue.Income, intro.Session.Cue);
            Assert.AreEqual(4, battle.CurrentBattleState.Player.Resources.Gold, "Turn 2 Gold must be 4.");
            Assert.AreEqual(1, battle.CurrentBattleState.Player.Resources.Mana, "Turn 2 Mana must be 1.");
            Assert.AreEqual("Goblin", battle.CurrentBattleState.AIBoard.GetOccupant(IntroTutorialBattle.GoblinTile)?.CardId);

            // 14 Income -> 15 SelectMaster -> BlockedAttack
            yield return ClickActionThroughPages(intro, IntroCue.SelectMaster);
            yield return AdvanceIntermediatePages(intro);
            battle.NotifyIntroUnitSelected(IntroTutorialBattle.MasterTile);
            Assert.AreEqual(IntroCue.BlockedAttack, intro.Session.Cue);
            yield return AdvanceIntermediatePages(intro);

            // Attempt blocked attack on Enemy Master -> returns false (keeps Master selected), preserves attack right, moves to AttackGoblin!
            var blockedRet = battle.TryAttackWithPlayerOccupant(IntroTutorialBattle.MasterTile, IntroTutorialBattle.MasterTile, out _);
            Assert.IsFalse(blockedRet);
            Assert.AreEqual(IntroCue.AttackGoblin, intro.Session.Cue);
            Assert.AreEqual(1, battle.CurrentBattleState.Player.Master.RemainingAttacksThisTurn, "Attack right must be preserved.");

            // 16 AttackGoblin -> WaitForCounter -> Counter
            yield return AdvanceIntermediatePages(intro);
            Assert.IsTrue(battle.TryAttackWithPlayerOccupant(IntroTutorialBattle.MasterTile, IntroTutorialBattle.GoblinTile, out _));
            if (archerFirst)
            {
                // Real melee attack + counterattack animation must still hold WaitForCounter before Counter dialogue appears.
                Assert.AreEqual(IntroCue.WaitForCounter, intro.Session.Cue, "Counter dialogue must NOT appear before attack/counterattack animation finishes.");
                Assert.IsTrue(battle.IsIntroResolving);
                Assert.IsFalse(intro.DialogueClusterRect.gameObject.activeSelf);
            }
            yield return WaitWhile(() => intro.Session.Cue != IntroCue.Counter || battle.IsIntroResolving, 12f);
            Assert.AreEqual(IntroCue.Counter, intro.Session.Cue);
            Assert.AreEqual(17, battle.CurrentBattleState.AIBoard.GetOccupant(IntroTutorialBattle.GoblinTile).CurrentHp);
            Assert.AreEqual(313, battle.CurrentBattleState.Player.Master.CurrentHp);

            // 16 Counter -> 17 SummonArcher -> 18 Payment -> 19 EndSecond -> 20 Spell
            yield return ClickActionThroughPages(intro, IntroCue.SummonArcher);
            yield return AdvanceIntermediatePages(intro);
            var archerCard = battle.CurrentBattleState.Player.Hand.GetCardForPlay("SkeletonArcher");
            Assert.IsNotNull(archerCard);
            Assert.IsTrue(battle.TryUsePlayerCardOnTile("SkeletonArcher", archerCard.RuntimeId, PlayerId.Player, IntroTutorialBattle.ArcherTile, out _));
            Assert.AreEqual(0, battle.CurrentBattleState.Player.Resources.Mana, "Mana must drop 1 -> 0.");
            Assert.AreEqual(4, battle.CurrentBattleState.Player.Resources.Gold, "Gold must stay 4.");
            Assert.AreEqual(IntroCue.Payment, intro.Session.Cue);

            yield return ClickActionThroughPages(intro, IntroCue.EndSecond);
            yield return AdvanceIntermediatePages(intro);
            battle.EndTurn();
            yield return WaitWhile(() => intro.Session.Cue != IntroCue.Spell || battle.IsIntroResolving, 10f);
            Assert.IsNull(battle.CurrentBattleState.PlayerBoard.GetOccupant(IntroTutorialBattle.WeaverTile), "RPG must destroy ManaWeaver.");
            Assert.IsTrue(battle.CurrentBattleState.Player.Hand.Contains("firebolt"), "Turn 3 must draw firebolt.");

            // 20 Spell -> 21 Assist -> 22 FinishFight (Enemy Master HP 333 -> 20, zero Assist log entry)
            var combatLogBeforeAssist = battle.CombatLogEntries.Count;
            yield return ClickActionThroughPages(intro, IntroCue.Assist);
            yield return WaitWhile(() => intro.Session.Cue != IntroCue.FinishFight || intro.IsPlayingAssist, 10f);
            Assert.AreEqual(IntroCue.FinishFight, intro.Session.Cue);
            Assert.AreEqual(IntroTutorialBattle.AssistedHp, battle.CurrentBattleState.AI.Master.CurrentHp);
            Assert.AreEqual(combatLogBeforeAssist, battle.CombatLogEntries.Count, "Assist must not add a combat log entry.");

            // 22 FinishFight -> LastHit -> WaitForVictory (test BOTH finishing orders!)
            yield return AdvanceIntermediatePages(intro);
            var fireCard = battle.CurrentBattleState.Player.Hand.GetCardForPlay("firebolt");
            Assert.IsNotNull(fireCard);
            if (archerFirst)
            {
                Assert.IsTrue(battle.TryAttackWithPlayerOccupant(IntroTutorialBattle.ArcherTile, IntroTutorialBattle.MasterTile, out _));
                yield return WaitWhile(() => battle.IsIntroResolving, 5f);
                Assert.AreEqual(IntroCue.LastHit, intro.Session.Cue);
                Assert.IsFalse(intro.DialogueClusterRect.gameObject.activeSelf, "Stale '20 남았네' dialogue must clear on LastHit.");
                Assert.IsTrue(battle.TryUsePlayerCardOnTile("firebolt", fireCard.RuntimeId, PlayerId.AI, IntroTutorialBattle.MasterTile, out _));
            }
            else
            {
                Assert.IsTrue(battle.TryUsePlayerCardOnTile("firebolt", fireCard.RuntimeId, PlayerId.AI, IntroTutorialBattle.MasterTile, out _));
                yield return WaitWhile(() => battle.IsIntroResolving, 5f);
                Assert.AreEqual(IntroCue.LastHit, intro.Session.Cue);
                Assert.IsFalse(intro.DialogueClusterRect.gameObject.activeSelf, "Stale '20 남았네' dialogue must clear on LastHit.");
                Assert.IsTrue(battle.TryAttackWithPlayerOccupant(IntroTutorialBattle.ArcherTile, IntroTutorialBattle.MasterTile, out _));
            }

            Assert.IsTrue(battle.CurrentBattleState.IsEnded);
            Assert.AreEqual(PlayerId.Player, battle.CurrentBattleState.Result.Winner);
            yield return WaitWhile(() => intro.Session.Cue != IntroCue.Victory || intro.IsWaitingForVictoryBanner, 10f);
            Assert.AreEqual(IntroCue.Victory, intro.Session.Cue);

            // 23 Victory -> conditional 24 Gift -> Completion Overlay
            yield return ClickActionThroughPages(intro, hasUnclaimedGift ? IntroCue.Gift : IntroCue.Victory, allowSessionEnd: !hasUnclaimedGift);
            if (hasUnclaimedGift)
            {
                Assert.AreEqual(IntroCue.Gift, intro.Session.Cue);
                yield return AdvanceIntermediatePages(intro);
                intro.ActionButton.onClick.Invoke();
                yield return null;
            }

            Assert.AreEqual(IntroTutorialStatus.Completed, intro.Session.Status);
            Assert.IsTrue(intro.IsCompletionOverlayVisible, "Completion overlay must be visible.");
            Assert.AreEqual(hasUnclaimedGift, intro.IsGiftPanelVisible, "Gift panel visibility must match HasUnclaimedGift.");

            // Click Completion button
            if (chooseLearnMore) intro.CompletionLearnMoreButton.onClick.Invoke();
            else intro.CompletionStartButton.onClick.Invoke();

            // Wait for GameStart_VSlice load
            var started = DateTime.UtcNow;
            var frames = 0;
            while (!string.Equals(SceneManager.GetActiveScene().name, TutorialSceneController.ReturnSceneName, StringComparison.Ordinal) &&
                   ((DateTime.UtcNow - started).TotalSeconds < 10.0 || frames < 10))
            {
                frames++;
                yield return null;
            }
            yield return null;

            Assert.AreEqual(1, finishedCount, "Completion callback must fire exactly once.");
            Assert.AreEqual(IntroTutorialStatus.Completed, capturedResult.Status);
            Assert.AreEqual(
                chooseLearnMore ? IntroTutorialDestination.DetailedTutorialSelection : IntroTutorialDestination.StartScene,
                capturedResult.Destination);
            Assert.AreEqual(hasUnclaimedGift, capturedResult.HasUnclaimedGift);
            Assert.IsTrue(IntroTutorialEntry.TryConsumeResult(out var consumed));
            Assert.AreEqual(capturedResult.Destination, consumed.Destination);
            Assert.IsFalse(IntroTutorialEntry.TryConsumeResult(out _), "Result must be one-shot.");
            Assert.IsFalse(TutorialRuntimeIsolation.IsActive);

            var landedStart = UnityEngine.Object.FindFirstObjectByType<GameStartSceneController>();
            Assert.IsNotNull(landedStart);
            Assert.AreEqual(chooseLearnMore, landedStart.IsTutorialSelectionOpen,
                "[더 자세히 배우기] must open the existing 5-chapter selection modal on GameStart_VSlice.");
            if (chooseLearnMore)
            {
                landedStart.CloseTutorialSelection();
                yield return null;
                Assert.IsFalse(landedStart.IsTutorialSelectionOpen);
                Assert.IsFalse(IntroTutorialEntry.IsEntryRequested, "Closing 5-chapter selection must never re-run intro.");
            }
        }

        private static IEnumerator RunSkipAndReentryBody()
        {
            IntroTutorialEntry.ClearAllStateForTests();
            var skipEvents = 0;
            IntroTutorialCompletionResult last = default;

            IntroTutorialEntry.RequestEntry(false, r => { skipEvents++; last = r; });
            var load = SceneManager.LoadSceneAsync(TutorialSceneController.SceneName, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;

            var intro = UnityEngine.Object.FindFirstObjectByType<IntroTutorialSceneController>();
            Assert.IsNotNull(intro);
            yield return WaitUntilReady(intro, "GameStart_VSlice");

            intro.SkipButton.onClick.Invoke();
            var started = DateTime.UtcNow;
            var frames = 0;
            while (!string.Equals(SceneManager.GetActiveScene().name, TutorialSceneController.ReturnSceneName, StringComparison.Ordinal) &&
                   ((DateTime.UtcNow - started).TotalSeconds < 10.0 || frames < 10))
            {
                frames++;
                yield return null;
            }
            yield return null;

            Assert.AreEqual(1, skipEvents);
            Assert.AreEqual(IntroTutorialStatus.Skipped, last.Status);
            Assert.AreEqual(IntroTutorialDestination.StartScene, last.Destination);
            Assert.IsFalse(TutorialRuntimeIsolation.IsActive);

            // Clean re-entry starts a brand new session from Welcome.
            IntroTutorialEntry.RequestEntry(true);
            var reload = SceneManager.LoadSceneAsync(TutorialSceneController.SceneName, LoadSceneMode.Single);
            while (!reload.isDone) yield return null;
            yield return null;

            var intro2 = UnityEngine.Object.FindFirstObjectByType<IntroTutorialSceneController>();
            Assert.IsNotNull(intro2);
            Assert.AreEqual(IntroCue.Welcome, intro2.Session.Cue);
            Assert.IsTrue(intro2.Session.HasUnclaimedGift);
            IntroTutorialEntry.ClearAllStateForTests();
            TutorialRuntimeIsolation.CancelEntry();
        }

        private static IEnumerator WaitUntilReady(IntroTutorialSceneController intro, string expectedScene, float timeout = 12f)
        {
            var started = DateTime.UtcNow;
            var frames = 0;
            while ((DateTime.UtcNow - started).TotalSeconds < timeout || frames < 10)
            {
                if (intro != null && intro.IsPracticeSceneReady &&
                    string.Equals(intro.PracticeSceneName, expectedScene, StringComparison.Ordinal))
                {
                    yield return null;
                    yield break;
                }
                frames++;
                yield return null;
            }
            Assert.Fail($"Timed out waiting for intro practice scene '{expectedScene}'. Current='{intro?.PracticeSceneName}', Ready={intro?.IsPracticeSceneReady}");
        }

        private static IEnumerator WaitWhile(Func<bool> condition, float timeout)
        {
            var started = DateTime.UtcNow;
            var frames = 0;
            while (condition() && ((DateTime.UtcNow - started).TotalSeconds < timeout || frames < 10))
            {
                frames++;
                yield return null;
            }
            Assert.IsFalse(condition(), "Timed out waiting for intro state transition.");
        }

        private static IEnumerator AdvanceIntermediatePages(IntroTutorialSceneController intro)
        {
            var guard = 0;
            while (intro != null && !intro.IsOnLastDialoguePage && guard++ < 10)
            {
                Assert.IsTrue(intro.ActionButton.gameObject.activeSelf && intro.ActionButton.interactable);
                intro.ActionButton.onClick.Invoke();
                yield return null;
            }
        }

        private static IEnumerator CheckComparison(IntroTutorialSceneController intro, bool horizontal)
        {
            var targets = intro.SpotlightView.ResolvedTargetRects;
            Assert.AreEqual(1, targets.Count, "Player side first");
            var first = targets[0].center;
            yield return WaitWhile(() => targets.Count == 1 &&
                (horizontal ? targets[0].center.x <= first.x + 10f : targets[0].center.y <= first.y + 10f), 4f);
            Assert.AreEqual(1, targets.Count, "Opponent side second");
            yield return WaitWhile(() => targets.Count != 2, 4f);
        }

        private static IEnumerator ClickActionThroughPages(
            IntroTutorialSceneController intro,
            IntroCue expectedNextCue,
            bool allowSessionEnd = false)
        {
            yield return AdvanceIntermediatePages(intro);
            Assert.IsTrue(intro.ActionButton.gameObject.activeSelf && intro.ActionButton.interactable);
            intro.ActionButton.onClick.Invoke();
            yield return null;
            if (!allowSessionEnd)
            {
                Assert.AreEqual(expectedNextCue, intro.Session.Cue);
            }
        }

        private static DraftOffer BuildOffer(CardDefinitionCatalogAsset catalog, int pickNumber, bool legendary, params string[] ids)
        {
            var list = new List<CardDefinitionAsset>(ids.Length);
            foreach (var id in ids)
            {
                Assert.IsTrue(catalog.TryGetCardAsset(id, out var asset), "Missing card asset: " + id);
                list.Add(asset);
            }
            return new DraftOffer(list, pickNumber, legendary);
        }

        private static string StripWhitespace(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var sb = new StringBuilder(value.Length);
            for (var i = 0; i < value.Length; i++)
            {
                if (!char.IsWhiteSpace(value[i])) sb.Append(value[i]);
            }
            return sb.ToString();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            _created.Add(obj);
            return obj;
        }

        private sealed class FakeDraftHost : MonoBehaviour, IDraftOverlayHost, IDraftOfferRerollHost
        {
            public CardDefinitionCatalogAsset Catalog;
            public string LastSelectedCardId;
            public int RerollCount;
            public void SelectDraftCard(string cardId) => LastSelectedCardId = cardId;
            public void ReturnFromDraftOverlay() { }
            public void RerollDraftOffer() => RerollCount++;
            public bool TryGetCardDefinitionAsset(string cardId, out CardDefinitionAsset asset)
            {
                asset = null;
                return Catalog != null && Catalog.TryGetCardAsset(cardId, out asset);
            }
        }
    }
}
