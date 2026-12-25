using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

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
        public void TearDown() => Object.DestroyImmediate(_root);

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
