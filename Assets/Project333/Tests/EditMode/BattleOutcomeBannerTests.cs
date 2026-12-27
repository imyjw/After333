using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Battle;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Project333.Tests.EditMode
{
    public sealed class BattleOutcomeBannerTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _root;
        private BattleBootstrapper _bootstrapper;
        private BattleOutcomeTextView _outcome;
        private BattleFlowController _flow;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("OutcomeTest");
            _root.SetActive(false);
            _bootstrapper = _root.AddComponent<BattleBootstrapper>();
            _outcome = _root.AddComponent<BattleOutcomeTextView>();
            _flow = new BattleFlowController();
            _flow.RestoreBattleState(NewState());
            Set(_bootstrapper, "_battleGateway", new LocalBattleGateway(_flow));
            Set(_bootstrapper, "_sendPlayerActionsToOnlineGateway", false);
            Set(_outcome, "_battleBootstrapper", _bootstrapper);
            _root.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }

        [Test]
        public void LethalAttack_RevealsOnlyAfterPresentationFinishes()
        {
            _outcome.Refresh();
            Assert.That(_root.GetComponentInChildren<BattleOutcomeBannerView>(true), Is.Null);
            var state = _flow.CurrentBattleState;
            state.EndBattle(PlayerId.Player);
            Set(_bootstrapper, "_isBusy", true);
            _outcome.Refresh();
            Assert.That(_root.GetComponentInChildren<BattleOutcomeBannerView>(true), Is.Null);
            Set(_bootstrapper, "_isBusy", false);
            _outcome.Refresh();
            var banner = _root.GetComponentInChildren<BattleOutcomeBannerView>(true);
            Assert.That(banner.gameObject.activeSelf, Is.True);
            Assert.That(banner.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            Assert.That(state.Result.Winner, Is.EqualTo(PlayerId.Player));
            Assert.That(_flow.CurrentBattleState, Is.SameAs(state), "The UI must only observe the result.");
        }

        [Test]
        public void RepeatedRefresh_ReusesBannerAndNewBattleClearsIt()
        {
            _flow.CurrentBattleState.EndBattle(PlayerId.AI);
            _outcome.Refresh();
            var banner = _root.GetComponentInChildren<BattleOutcomeBannerView>(true);
            Set(banner, "_elapsed", 1.25f);
            _outcome.Refresh();
            Assert.That(_root.GetComponentsInChildren<BattleOutcomeBannerView>(true).Length, Is.EqualTo(1));
            Assert.That(Get<float>(banner, "_elapsed"), Is.EqualTo(1.25f));
            var repeatedFinalSnapshot = NewState();
            repeatedFinalSnapshot.EndBattle(PlayerId.AI);
            _flow.RestoreBattleState(repeatedFinalSnapshot);
            _outcome.Refresh();
            Assert.That(Get<float>(banner, "_elapsed"), Is.EqualTo(1.25f), "Equivalent online final snapshots cannot restart the result.");
            _flow.RestoreBattleState(NewState());
            _outcome.Refresh();
            Assert.That(banner.gameObject.activeSelf, Is.False);
            _flow.CurrentBattleState.EndBattleAsDraw();
            _outcome.Refresh();
            var title = banner.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            Assert.That(title.text, Is.EqualTo("무승부"));
            Assert.That(banner.transform.Find("AnimatedBanner/CrownBanner").GetComponent<UnityEngine.UI.Image>().enabled, Is.False);
        }

        [Test]
        public void DraftReturn_WaitsForLethalPresentationThenReadableBannerHold()
        {
            _flow.CurrentBattleState.EndBattle(PlayerId.Player);
            Set(_bootstrapper, "_isBusy", true);
            Set(_bootstrapper, "_returnToDraftSceneDelaySeconds", 0f);
            var sequence = ReturnSequence();
            Assert.That(sequence.MoveNext(), Is.True);
            Assert.That(sequence.Current, Is.Null, "Lethal animation is still running.");
            Set(_bootstrapper, "_isBusy", false);
            Assert.That(sequence.MoveNext(), Is.True);
            var wait = sequence.Current as BattleOutcomeReturnWait;
            Assert.That(wait, Is.Not.Null);
            Assert.That(wait.WaitTime, Is.EqualTo(BattleOutcomeBannerView.AutoReturnDelaySeconds).Within(0.01f));
            Assert.That(wait.keepWaiting, Is.True);
            // Do not advance into the actual server/result/scene transition path.
        }

        [Test]
        public void DraftReturn_AbandonsAnOldBattleWhileWaitingForPresentation()
        {
            _flow.CurrentBattleState.EndBattle(PlayerId.Player);
            Set(_bootstrapper, "_isBusy", true);
            var sequence = ReturnSequence();
            Assert.That(sequence.MoveNext(), Is.True);
            _flow.RestoreBattleState(NewState());
            Set(_bootstrapper, "_isBusy", false);
            Assert.That(sequence.MoveNext(), Is.False);
            Assert.That(Get<bool>(_bootstrapper, "_hasQueuedDraftSceneReturn"), Is.False);
            Assert.That(_flow.CurrentBattleState.IsEnded, Is.False);
        }

        [Test]
        public void OutcomeScreen_DimsResourceHud_UsesPixelReviewButton_AndShowsBottomRightTapHint()
        {
            var originalLang = Project333.Runtime.Presentation.Localization.After333Localization.CurrentLanguage;
            try
            {
                Project333.Runtime.Presentation.Localization.After333Localization.SetLanguage(
                    Project333.Runtime.Presentation.Localization.GameLanguage.Korean, persist: false);

                _flow.CurrentBattleState.EndBattle(PlayerId.Player);
                _outcome.Refresh();

                var banner = _root.GetComponentInChildren<BattleOutcomeBannerView>(true);
                Assert.That(banner, Is.Not.Null);

                // 1) Existing victory artwork is preserved.
                var art = banner.transform.Find("AnimatedBanner/CrownBanner").GetComponent<UnityEngine.UI.Image>();
                Assert.That(art.enabled, Is.True);
                Assert.That(art.sprite, Is.Not.Null);
                Assert.That(art.sprite.name, Is.EqualTo("Victory"));

                // 2) Outcome dimmer sits strictly above ResourceBarTextView (25000) and below Settings (30000)/Tutorial (32000).
                var bannerCanvas = banner.GetComponent<Canvas>();
                var controlsCanvas = banner.ReviewCombatLogButton.GetComponentInParent<Canvas>();
                Assert.That(bannerCanvas.sortingOrder, Is.EqualTo(BattleOutcomeBannerView.BannerCanvasSortingOrder));
                Assert.That(bannerCanvas.sortingOrder, Is.GreaterThan(25000), "Outcome dimmer must cover the resource HUD.");
                Assert.That(controlsCanvas.sortingOrder, Is.GreaterThan(bannerCanvas.sortingOrder));
                Assert.That(controlsCanvas.sortingOrder, Is.LessThan(30000), "Outcome controls must stay below Settings and Tutorial.");

                // 3) Review button sits at bottom-left (clear of resource HUD and hand) and uses crisp pixel art.
                var reviewButton = banner.ReviewCombatLogButton;
                Assert.That(reviewButton, Is.Not.Null);
                var reviewRect = (RectTransform)reviewButton.transform;
                Assert.That(reviewRect.anchorMin, Is.EqualTo(Vector2.zero));
                Assert.That(reviewRect.anchorMax, Is.EqualTo(Vector2.zero));
                Assert.That(reviewRect.pivot, Is.EqualTo(Vector2.zero));
                Assert.That(reviewRect.anchoredPosition.x, Is.GreaterThanOrEqualTo(170f), "Keep clear of left resource HUD even on 4:3 screens.");
                var reviewImage = reviewButton.GetComponent<UnityEngine.UI.Image>();
                Assert.That(reviewImage.sprite, Is.Not.Null);
                Assert.That(reviewImage.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(reviewButton.transform.Find("BorderRing"), Is.Null, "Legacy rounded BorderRing must be removed.");
                var reviewLabel = reviewButton.GetComponentInChildren<TMPro.TMP_Text>(true);
                Assert.That(reviewLabel.text, Is.EqualTo("전투기록 보기"));

                // 4) Bottom-right tap-to-continue hint is visible, non-blocking, localized, and hidden while reviewing combat log.
                var hint = banner.TapToContinueHintText;
                Assert.That(hint, Is.Not.Null);
                Assert.That(hint.gameObject.activeSelf, Is.True);
                Assert.That(hint.raycastTarget, Is.False, "Hint text must never block screen taps.");
                Assert.That(hint.text, Is.EqualTo("화면을 터치하면 다음 화면으로 이동합니다"));
                var hintRect = hint.rectTransform;
                Assert.That(hintRect.anchorMin, Is.EqualTo(new Vector2(1f, 0f)));
                Assert.That(hintRect.anchorMax, Is.EqualTo(new Vector2(1f, 0f)));
                Assert.That(hintRect.pivot, Is.EqualTo(new Vector2(1f, 0f)));

                // Live English switch updates both button and hint.
                Project333.Runtime.Presentation.Localization.After333Localization.SetLanguage(
                    Project333.Runtime.Presentation.Localization.GameLanguage.English, persist: false);
                Assert.That(reviewLabel.text, Is.EqualTo("View Log"));
                Assert.That(hint.text, Is.EqualTo("Tap anywhere to continue"));

                // 5) Entering combat-log review hides the banner dimmer & bottom-right hint and pauses auto-return.
                var wait = new BattleOutcomeReturnWait(BattleOutcomeBannerView.AutoReturnDelaySeconds);
                reviewButton.onClick.Invoke();
                Assert.That(banner.IsReviewingCombatLog, Is.True);
                Assert.That(hint.gameObject.activeSelf, Is.False, "Tap-to-continue hint must hide while reviewing combat log.");
                Assert.That(reviewLabel.text, Is.EqualTo("Continue"));
                Assert.That(wait.keepWaiting, Is.True);
            }
            finally
            {
                Project333.Runtime.Presentation.Localization.After333Localization.SetLanguage(originalLang, persist: false);
            }
        }

        [Test]
        public void OutcomeReview_WhenCombatLogHiddenOrCompact_TemporarilyShowsExpandedLogWithoutMutatingSettings()
        {
            var prevHidden = Project333.Runtime.Presentation.Settings.After333CombatLogSettings.IsHidden;
            var prevExpanded = Project333.Runtime.Presentation.Settings.After333CombatLogSettings.IsExpanded;
            var prevTextSize = Project333.Runtime.Presentation.Settings.After333CombatLogSettings.TextSize;
            var prevOpacity = Project333.Runtime.Presentation.Settings.After333CombatLogSettings.BackgroundOpacity;

            var canvas = new GameObject("OutcomeLogReviewCanvas", typeof(RectTransform), typeof(UnityEngine.Canvas));
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920f, 1080f);
            var textGo = new GameObject("CombatLogText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            textGo.transform.SetParent(canvas.transform, false);
            var tmp = textGo.GetComponent<TMPro.TMP_Text>();
            tmp.rectTransform.sizeDelta = new Vector2(392f, 180f);
            var logViewGo = new GameObject("CombatLogView", typeof(CombatLogTextView));
            logViewGo.transform.SetParent(canvas.transform, false);
            var logView = logViewGo.GetComponent<CombatLogTextView>();
            Set(logView, "_text", tmp);
            logView.BindHistorySource(_bootstrapper);

            try
            {
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetTextSize(
                    Project333.Runtime.Presentation.Settings.CombatLogTextSizeOption.Large);
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetBackgroundOpacity(
                    Project333.Runtime.Presentation.Settings.CombatLogOpacityOption.Dark);

                var entries = new[]
                {
                    new Project333.Runtime.Application.Online.BattleCombatLogEntryDto
                    {
                        Sequence = 1, TurnNumber = 1,
                        EntryType = Project333.Runtime.Application.Online.BattleCombatLogEntryType.TurnStarted,
                        SourceOwnerId = PlayerId.Player
                    },
                    new Project333.Runtime.Application.Online.BattleCombatLogEntryDto
                    {
                        Sequence = 2, TurnNumber = 1,
                        EntryType = Project333.Runtime.Application.Online.BattleCombatLogEntryType.UnitSummoned,
                        SourceOwnerId = PlayerId.Player, SourceCardId = "Goblin"
                    }
                };
                typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden)
                    .Invoke(_bootstrapper, new object[] { entries });

                foreach (var mode in new[]
                         {
                             (hidden: true, expanded: false, outcome: PlayerId.Player),
                             (hidden: true, expanded: true, outcome: PlayerId.AI),
                             (hidden: false, expanded: false, outcome: PlayerId.Player),
                             (hidden: false, expanded: true, outcome: PlayerId.AI),
                         })
                {
                    Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetWindowMode(mode.hidden, mode.expanded);
                    logView.SetLog(_bootstrapper.CombatLogText);
                    var scrollArea = tmp.GetComponentInParent<UnityEngine.UI.ScrollRect>(true);
                    var viewportRect = scrollArea.viewport != null ? scrollArea.viewport : (RectTransform)scrollArea.transform;
                    var preReviewHeight = viewportRect.sizeDelta.y;
                    Assert.That(logView.IsLogHidden, Is.EqualTo(mode.hidden));

                    // Append another entry while hidden to ensure hidden-mode updates stay synced for outcome review.
                    var latestEntries = new[]
                    {
                        entries[0],
                        entries[1],
                        new Project333.Runtime.Application.Online.BattleCombatLogEntryDto
                        {
                            Sequence = 3, TurnNumber = 2,
                            EntryType = Project333.Runtime.Application.Online.BattleCombatLogEntryType.UnitSummoned,
                            SourceOwnerId = PlayerId.AI, SourceCardId = "OrcWarrior"
                        }
                    };
                    typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden)
                        .Invoke(_bootstrapper, new object[] { latestEntries });
                    logView.SetLog(_bootstrapper.CombatLogText);

                    var state = NewState();
                    state.EndBattle(mode.outcome);
                    _flow.RestoreBattleState(state);
                    _outcome.Refresh();

                    var banner = _root.GetComponentInChildren<BattleOutcomeBannerView>(true);
                    Assert.That(banner, Is.Not.Null);

                    // Enter outcome combat-log review: must force visible + expanded regardless of hidden/compact setting.
                    banner.ReviewCombatLogButton.onClick.Invoke();
                    Assert.That(banner.IsReviewingCombatLog, Is.True);
                    Assert.That(logView.IsOutcomeReviewOverrideActive, Is.True);
                    Assert.That(logView.IsLogHidden, Is.False, "Outcome review must temporarily reveal hidden combat log.");
                    Assert.That(logView.IsExpanded, Is.True, "Outcome review must temporarily expand combat log.");
                    Assert.That(scrollArea.gameObject.activeInHierarchy, Is.True);
                    Assert.That(logView.OuterFrameBackdrop.gameObject.activeInHierarchy, Is.True);
                    Assert.That(logView.CompactRowContainer.gameObject.activeInHierarchy, Is.True);
                    Assert.That(logView.ActiveCompactRowCount, Is.GreaterThanOrEqualTo(3),
                        "Latest combat log entries recorded while hidden must appear immediately in outcome review.");
                    if (!mode.expanded)
                    {
                        Assert.That(viewportRect.sizeDelta.y, Is.GreaterThan(preReviewHeight),
                            "Default/hidden viewport must expand during outcome review.");
                    }

                    // Persistent settings & user font/opacity preferences must remain untouched.
                    Assert.That(Project333.Runtime.Presentation.Settings.After333CombatLogSettings.IsHidden, Is.EqualTo(mode.hidden));
                    Assert.That(Project333.Runtime.Presentation.Settings.After333CombatLogSettings.IsExpanded, Is.EqualTo(mode.expanded));
                    Assert.That(Project333.Runtime.Presentation.Settings.After333CombatLogSettings.TextSize,
                        Is.EqualTo(Project333.Runtime.Presentation.Settings.CombatLogTextSizeOption.Large));
                    Assert.That(Project333.Runtime.Presentation.Settings.After333CombatLogSettings.BackgroundOpacity,
                        Is.EqualTo(Project333.Runtime.Presentation.Settings.CombatLogOpacityOption.Dark));
                    Assert.That(PlayerPrefs.GetInt("After333.CombatLog.Hidden", -1), Is.EqualTo(mode.hidden ? 1 : 0));
                    Assert.That(PlayerPrefs.GetInt("After333.CombatLog.Expanded", -1), Is.EqualTo(mode.expanded ? 1 : 0));

                    // Pressing "Continue" clears the temporary override and restores the user's exact prior mode.
                    banner.ReviewCombatLogButton.onClick.Invoke();
                    Assert.That(banner.IsReviewingCombatLog, Is.False);
                    Assert.That(banner.HasRequestedContinue, Is.True);
                    Assert.That(logView.IsOutcomeReviewOverrideActive, Is.False);
                    Assert.That(logView.IsLogHidden, Is.EqualTo(mode.hidden));
                    Assert.That(logView.IsExpanded, Is.EqualTo(mode.expanded));
                    Assert.That(scrollArea.gameObject.activeInHierarchy, Is.EqualTo(!mode.hidden));
                    Assert.That(logView.OuterFrameBackdrop.gameObject.activeInHierarchy, Is.EqualTo(!mode.hidden));

                    // Starting the next battle leaves zero temporary review override behind.
                    _flow.RestoreBattleState(NewState());
                    _outcome.Refresh();
                    Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.False);
                    Assert.That(logView.IsOutcomeReviewOverrideActive, Is.False);
                    Assert.That(logView.IsLogHidden, Is.EqualTo(mode.hidden));
                }
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetWindowMode(prevHidden, prevExpanded);
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetTextSize(prevTextSize);
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetBackgroundOpacity(prevOpacity);
            }
        }

        private static readonly System.Collections.Generic.List<bool> s_reviewEvents = new System.Collections.Generic.List<bool>();
        private static void RecordReviewEvent(bool active) => s_reviewEvents.Add(active);

        [UnityTest]
        public IEnumerator OutcomeReview_DeactivationParentDisableComponentDisableDestroyAndMultiInstance_AlwaysRestoresCombatLogState()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var prevHidden = Project333.Runtime.Presentation.Settings.After333CombatLogSettings.IsHidden;
            var prevExpanded = Project333.Runtime.Presentation.Settings.After333CombatLogSettings.IsExpanded;
            var prevTextSize = Project333.Runtime.Presentation.Settings.After333CombatLogSettings.TextSize;
            var prevOpacity = Project333.Runtime.Presentation.Settings.After333CombatLogSettings.BackgroundOpacity;

            var playRoot = new GameObject("OutcomePlayRoot");
            playRoot.SetActive(false);
            var bootGo = new GameObject("InactiveTestBootstrapper");
            bootGo.SetActive(false);
            bootGo.transform.SetParent(playRoot.transform, false);
            var playBootstrapper = bootGo.AddComponent<BattleBootstrapper>();
            playBootstrapper.enabled = false;
            Set(playBootstrapper, "_startOnAwake", false);
            Set(playBootstrapper, "_startWithDraftBeforeBattle", false);
            Set(playBootstrapper, "_autoRunAiTurns", false);
            var playOutcome = playRoot.AddComponent<BattleOutcomeTextView>();
            var playFlow = new BattleFlowController();
            playFlow.RestoreBattleState(NewState());
            Set(playBootstrapper, "_battleGateway", new LocalBattleGateway(playFlow));
            Set(playBootstrapper, "_sendPlayerActionsToOnlineGateway", false);
            Set(playOutcome, "_battleBootstrapper", playBootstrapper);
            playRoot.SetActive(true);

            var canvas = new GameObject("OutcomeLogEdgeCanvas", typeof(RectTransform), typeof(UnityEngine.Canvas));
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920f, 1080f);
            var textGo = new GameObject("CombatLogText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            textGo.transform.SetParent(canvas.transform, false);
            var tmp = textGo.GetComponent<TMPro.TMP_Text>();
            tmp.rectTransform.sizeDelta = new Vector2(392f, 180f);
            var logViewGo = new GameObject("CombatLogView");
            logViewGo.SetActive(false);
            logViewGo.transform.SetParent(canvas.transform, false);
            var logView = logViewGo.AddComponent<CombatLogTextView>();
            Set(logView, "_text", tmp);
            logView.BindHistorySource(playBootstrapper);
            logViewGo.SetActive(true);

            s_reviewEvents.Clear();
            BattleOutcomeBannerView.CombatLogReviewStateChanged -= RecordReviewEvent;
            BattleOutcomeBannerView.CombatLogReviewStateChanged += RecordReviewEvent;

            try
            {
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetTextSize(
                    Project333.Runtime.Presentation.Settings.CombatLogTextSizeOption.Small);
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetBackgroundOpacity(
                    Project333.Runtime.Presentation.Settings.CombatLogOpacityOption.Light);

                var entries = new[]
                {
                    new Project333.Runtime.Application.Online.BattleCombatLogEntryDto
                    {
                        Sequence = 1, TurnNumber = 1,
                        EntryType = Project333.Runtime.Application.Online.BattleCombatLogEntryType.TurnStarted,
                        SourceOwnerId = PlayerId.Player
                    },
                    new Project333.Runtime.Application.Online.BattleCombatLogEntryDto
                    {
                        Sequence = 2, TurnNumber = 1,
                        EntryType = Project333.Runtime.Application.Online.BattleCombatLogEntryType.UnitSummoned,
                        SourceOwnerId = PlayerId.Player, SourceCardId = "Goblin"
                    }
                };
                typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden)
                    .Invoke(playBootstrapper, new object[] { entries });

                var modes = new[]
                {
                    (name: "Hidden", hidden: true, expanded: false),
                    (name: "Collapsed", hidden: false, expanded: false),
                    (name: "Expanded", hidden: false, expanded: true),
                };

                var exitPaths = new[]
                {
                    "ContinueButton",
                    "HideCall",
                    "DirectBannerSetActiveFalse",
                    "ParentSetActiveFalse",
                    "ComponentDisabled",
                    "BannerDestroyedImmediate",
                    "BannerDestroyedDeferred",
                };

                foreach (var mode in modes)
                {
                    Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetWindowMode(mode.hidden, mode.expanded);
                    logView.SetLog(playBootstrapper.CombatLogText);
                    var scrollArea = tmp.GetComponentInParent<UnityEngine.UI.ScrollRect>(true);
                    Assert.That(scrollArea, Is.Not.Null);

                    foreach (var exitPath in exitPaths)
                    {
                        s_reviewEvents.Clear();
                        var holder = new GameObject($"OutcomeHolder_{mode.name}_{exitPath}", typeof(RectTransform));
                        var bannerGo = new GameObject("ReviewProbe", typeof(RectTransform));
                        bannerGo.transform.SetParent(holder.transform, false);
                        var banner = bannerGo.AddComponent<BattleOutcomeBannerView>();

                        try
                        {
                            banner.Initialize();
                            banner.Show("Victory");
                            banner.ReviewCombatLogButton.onClick.Invoke();

                            Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.True, $"{mode.name}/{exitPath}: active review");
                            Assert.That(logView.IsOutcomeReviewOverrideActive, Is.True, $"{mode.name}/{exitPath}: override active");
                            Assert.That(logView.IsLogHidden, Is.False, $"{mode.name}/{exitPath}: visible during review");
                            Assert.That(logView.IsExpanded, Is.True, $"{mode.name}/{exitPath}: expanded during review");
                            Assert.That(scrollArea.gameObject.activeInHierarchy, Is.True, $"{mode.name}/{exitPath}: scroll active");
                            Assert.That(s_reviewEvents, Is.EqualTo(new[] { true }), $"{mode.name}/{exitPath}: single true event");

                            // A second unrelated banner disabling or being destroyed must NEVER break the owning banner's review.
                            var bystanderGo = new GameObject("BystanderBanner", typeof(RectTransform));
                            var bystander = bystanderGo.AddComponent<BattleOutcomeBannerView>();
                            bystander.Initialize();
                            bystanderGo.SetActive(false);
                            Object.DestroyImmediate(bystanderGo);
                            Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.True, $"{mode.name}/{exitPath}: bystander must not cancel owner");
                            Assert.That(logView.IsOutcomeReviewOverrideActive, Is.True, $"{mode.name}/{exitPath}: bystander must not cancel override");
                            Assert.That(s_reviewEvents.Count, Is.EqualTo(1), $"{mode.name}/{exitPath}: bystander emits no event");

                            switch (exitPath)
                            {
                                case "ContinueButton":
                                    banner.ReviewCombatLogButton.onClick.Invoke();
                                    break;
                                case "HideCall":
                                    banner.Hide();
                                    break;
                                case "DirectBannerSetActiveFalse":
                                    bannerGo.SetActive(false);
                                    break;
                                case "ParentSetActiveFalse":
                                    holder.SetActive(false);
                                    break;
                                case "ComponentDisabled":
                                    banner.enabled = false;
                                    break;
                                case "BannerDestroyedImmediate":
                                    Object.DestroyImmediate(bannerGo);
                                    break;
                                case "BannerDestroyedDeferred":
                                    Object.Destroy(bannerGo);
                                    yield return PlayerLoopFrames.Next();
                                    break;
                            }

                            Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.False, $"{mode.name}/{exitPath}: any reviewing cleared");
                            Assert.That(logView.IsOutcomeReviewOverrideActive, Is.False, $"{mode.name}/{exitPath}: override cleared");
                            Assert.That(logView.IsLogHidden, Is.EqualTo(mode.hidden), $"{mode.name}/{exitPath}: hidden restored");
                            Assert.That(logView.IsExpanded, Is.EqualTo(mode.expanded), $"{mode.name}/{exitPath}: expanded restored");
                            Assert.That(scrollArea.gameObject.activeInHierarchy, Is.EqualTo(!mode.hidden), $"{mode.name}/{exitPath}: panel visibility restored");
                            Assert.That(logView.OuterFrameBackdrop.gameObject.activeInHierarchy, Is.EqualTo(!mode.hidden), $"{mode.name}/{exitPath}: backdrop visibility restored");
                            Assert.That(s_reviewEvents, Is.EqualTo(new[] { true, false }), $"{mode.name}/{exitPath}: single false event without duplicates");

                            // Persistent settings and PlayerPrefs must stay completely untouched.
                            Assert.That(Project333.Runtime.Presentation.Settings.After333CombatLogSettings.IsHidden, Is.EqualTo(mode.hidden));
                            Assert.That(Project333.Runtime.Presentation.Settings.After333CombatLogSettings.IsExpanded, Is.EqualTo(mode.expanded));
                            Assert.That(Project333.Runtime.Presentation.Settings.After333CombatLogSettings.TextSize,
                                Is.EqualTo(Project333.Runtime.Presentation.Settings.CombatLogTextSizeOption.Small));
                            Assert.That(Project333.Runtime.Presentation.Settings.After333CombatLogSettings.BackgroundOpacity,
                                Is.EqualTo(Project333.Runtime.Presentation.Settings.CombatLogOpacityOption.Light));
                            Assert.That(PlayerPrefs.GetInt("After333.CombatLog.Hidden", -1), Is.EqualTo(mode.hidden ? 1 : 0));
                            Assert.That(PlayerPrefs.GetInt("After333.CombatLog.Expanded", -1), Is.EqualTo(mode.expanded ? 1 : 0));

                            // Reuse the same banner (when not destroyed) across repeated cycles.
                            if (exitPath != "BannerDestroyedImmediate" && exitPath != "BannerDestroyedDeferred")
                            {
                                holder.SetActive(true);
                                bannerGo.SetActive(true);
                                banner.enabled = true;
                                banner.Show("Defeat");
                                banner.ReviewCombatLogButton.onClick.Invoke();
                                Assert.That(logView.IsOutcomeReviewOverrideActive, Is.True, $"{mode.name}/{exitPath}: reuse open");
                                holder.SetActive(false);
                                Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.False, $"{mode.name}/{exitPath}: reuse parent-disable cleanup");
                                Assert.That(logView.IsOutcomeReviewOverrideActive, Is.False, $"{mode.name}/{exitPath}: reuse override cleanup");
                                Assert.That(logView.IsLogHidden, Is.EqualTo(mode.hidden), $"{mode.name}/{exitPath}: reuse hidden restored");
                            }
                        }
                        finally
                        {
                            Object.DestroyImmediate(holder);
                        }
                    }

                    // New battle start keeps settings intact with zero leftover override.
                    playFlow.RestoreBattleState(NewState());
                    playOutcome.Refresh();
                    Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.False);
                    Assert.That(logView.IsOutcomeReviewOverrideActive, Is.False);
                    Assert.That(logView.IsLogHidden, Is.EqualTo(mode.hidden));
                    Assert.That(logView.IsExpanded, Is.EqualTo(mode.expanded));
                }
            }
            finally
            {
                BattleOutcomeBannerView.CombatLogReviewStateChanged -= RecordReviewEvent;
                s_reviewEvents.Clear();
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(playRoot);
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetWindowMode(prevHidden, prevExpanded);
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetTextSize(prevTextSize);
                Project333.Runtime.Presentation.Settings.After333CombatLogSettings.SetBackgroundOpacity(prevOpacity);
            }
        }

        private IEnumerator ReturnSequence() => (IEnumerator)typeof(BattleBootstrapper)
            .GetMethod("ReturnToDraftSceneAfterDelay", Hidden).Invoke(_bootstrapper, null);

        private static BattleState NewState() => new BattleSetupService().CreateInitialState(
            new BattleSetupRequest(
                BattleDebugDeckFactory.CreateDeck("P", BattleDebugDeckFactory.MinimumDeckSize),
                BattleDebugDeckFactory.CreateDeck("A", BattleDebugDeckFactory.MinimumDeckSize), PlayerId.Player));

        private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Hidden).SetValue(owner, value);
        private static T Get<T>(object owner, string name) => (T)owner.GetType().GetField(name, Hidden).GetValue(owner);
    }
}
