using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261218-05: draws into a full hand are discarded publicly; last-10-second tick; turn-start vibration.
    public sealed class HandFullDiscardAndHapticsTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private bool _savedHaptics;

        [SetUp]
        public void SetUp() => _savedHaptics = After333HapticsSettings.IsEnabled;

        [TearDown]
        public void TearDown()
        {
            After333HapticsSettings.SetEnabled(_savedHaptics);
            foreach (var view in HandFullDiscardView.Active.ToArray()) if (view != null) Object.DestroyImmediate(view.gameObject);
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
        }

        [Test]
        public void DrawIntoFullHand_RecordsTheDiscardInsteadOfADraw()
        {
            var deck = Enumerable.Repeat("Goblin", 20).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            while (state.Player.Hand.Count < state.Player.MaxHandSize) state.Player.Hand.Add("Goblin");
            state.ClearCardDrawEvents();
            var hand = state.Player.Hand.Count;
            var deckCount = state.Player.Deck.Count;

            BattleDrawService.DrawCards(state.Player, state, 2, "JarOfGreed");

            Assert.That(state.Player.Hand.Count, Is.EqualTo(hand));
            Assert.That(state.Player.Deck.Count, Is.EqualTo(deckCount - 2));
            Assert.That(state.CardDrawEvents, Is.Empty, "No draw animation for a discarded card.");
            Assert.That(state.DiscardedDrawEvents.Count, Is.EqualTo(2));
            Assert.That(state.DiscardedDrawEvents.All(e => e.OwnerId == PlayerId.Player && e.DrawnCardId == "Goblin" &&
                e.SourceCardId == "JarOfGreed"), Is.True);
        }

        [Test]
        public void DiscardLogRow_NamesTheCardForBothSides()
        {
            var entry = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.HandFullDiscarded,
                SourceOwnerId = PlayerId.AI,
                TargetOwnerId = PlayerId.AI,
                SourceCardId = "Goblin",
                SourcePreview = new BattleCombatLogCardSnapshotDto { CardId = "Goblin" },
                Amount = 1,
            };
            var text = BattleCombatLogEntryFormatter.Format(entry, id => id == "Goblin" ? "고블린" : id);
            Assert.That(text, Is.EqualTo("상대방의 손패가 가득 차 고블린 버려짐"));
            Assert.That(BattleCombatLogEntryDto.IsSingleCardPreviewType(entry.EntryType), Is.True);
            Assert.That(entry.TryGetSingleCardPreview(out var preview, out var owner), Is.True);
            Assert.That(preview.CardId, Is.EqualTo("Goblin"));
            Assert.That(owner, Is.EqualTo(PlayerId.AI));
            Assert.That(CombatLogCompactRowModel.CollectLocateRuntimeIds(entry), Is.Empty, "Not a board occupant.");

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(BattleCombatLogEntryFormatter.Format(entry, id => "Goblin"), Is.EqualTo("Opponent's hand was full: Goblin was discarded"));
        }

        [Test]
        public void DiscardView_ShowsTheCardThenBurnsAway()
        {
            var mine = HandFullDiscardView.Show("Goblin", isLocalPlayer: true);
            var theirs = HandFullDiscardView.Show("Goblin", isLocalPlayer: false);
            Assert.That(HandFullDiscardView.Active.Count, Is.EqualTo(2));
            Assert.That(mine.LabelText, Is.EqualTo("손패가 가득 차 버려졌습니다"));
            Assert.That(theirs.LabelText, Is.EqualTo("상대 손패가 가득 차 버려졌습니다"));
            Assert.That(mine.GetComponent<CanvasGroup>().blocksRaycasts, Is.False, "Never blocks input.");
            // CC-20261219-17: both above the centre, 30% larger, side by side when shown together.
            var myCard = (RectTransform)mine.transform.Find("Card");
            var theirCard = (RectTransform)theirs.transform.Find("Card");
            Assert.That(myCard.anchorMin.y, Is.EqualTo(HandFullDiscardView.AnchorY).And.GreaterThan(0.5f), "Mine shows above the centre, clear of the turn banner.");
            Assert.That(theirCard.anchorMin.y, Is.EqualTo(HandFullDiscardView.AnchorY));
            Assert.That(myCard.sizeDelta.x, Is.EqualTo(225f * 1.3f).Within(1f));
            Assert.That(Mathf.Abs(myCard.anchoredPosition.x - theirCard.anchoredPosition.x), Is.GreaterThan(myCard.sizeDelta.x), "No overlap.");

            mine.Advance(HandFullDiscardView.FadeInSeconds + 0.1f);
            Assert.That(mine.Alpha, Is.EqualTo(1f));
            mine.Advance(HandFullDiscardView.HoldSeconds + HandFullDiscardView.BurnSeconds * 0.5f - 0.1f);
            Assert.That(mine.Alpha, Is.InRange(0.3f, 0.7f));
            mine.Advance(HandFullDiscardView.BurnSeconds);
            Assert.That(HandFullDiscardView.Active.Count, Is.EqualTo(1), "Removed after burning away.");
        }

        [Test]
        public void TurnStartVibration_FollowsTheSetting()
        {
            After333HapticsSettings.SetEnabled(true);
            var before = After333Haptics.RequestedPulseCount;
            After333Haptics.PulseTurnStart();
            Assert.That(After333Haptics.RequestedPulseCount, Is.EqualTo(before + 1));

            After333HapticsSettings.SetEnabled(false);
            After333Haptics.PulseTurnStart();
            Assert.That(After333Haptics.RequestedPulseCount, Is.EqualTo(before + 1));
            Assert.That(PlayerPrefs.GetInt(After333HapticsSettings.EnabledKey, 1), Is.EqualTo(0));

            PlayerPrefs.DeleteKey(After333HapticsSettings.EnabledKey);
            After333HapticsSettings.Load();
            Assert.That(After333HapticsSettings.IsEnabled, Is.True, "On by default (user decision).");
        }

        [Test]
        public void TimerTick_OncePerSecondInMyLastTenSecondsOnly()
        {
            var owner = new GameObject("TickBootstrapper");
            owner.SetActive(false);
            try
            {
                var bootstrapper = owner.AddComponent<BattleBootstrapper>();
                bootstrapper.enabled = false;
                var apply = typeof(BattleBootstrapper).GetMethod("ApplyTurnTimerTick", Hidden);
                void Tick(bool mulligan, bool mine, int seconds) => apply.Invoke(bootstrapper, new object[] { mulligan, mine, seconds });

                Tick(false, true, 30); Tick(false, true, 11);
                Assert.That(bootstrapper.TurnTimerTickCount, Is.EqualTo(0));
                Tick(false, true, 10); Tick(false, true, 10); Tick(false, true, 9);
                Assert.That(bootstrapper.TurnTimerTickCount, Is.EqualTo(2), "Repeated updates of one second tick once.");
                Tick(false, true, 0);
                Assert.That(bootstrapper.TurnTimerTickCount, Is.EqualTo(2), "No tick at zero.");

                Tick(false, false, 8); Tick(true, false, 5);
                Assert.That(bootstrapper.TurnTimerTickCount, Is.EqualTo(2), "Opponent's turn and mulligan stay silent.");
                Tick(false, true, 73); Tick(false, true, 10);
                Assert.That(bootstrapper.TurnTimerTickCount, Is.EqualTo(3), "The next own turn ticks again.");
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }
    }
}
