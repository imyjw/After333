using System;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Draft;

namespace Project333.Tests.EditMode
{
    // CC-20261219-04: a Daily Dungeon can be played without any main-run deck. Its result screen must still
    // queue the return to the deck screen, otherwise tapping the victory/defeat banner does nothing.
    public sealed class ChallengeBattleReturnTests
    {
        [SetUp]
        public void Reset()
        {
            DraftRunSessionState.ResetSessionState();
            DailyDungeonSessionState.EnsureAccountScope("challenge-return-test-" + Guid.NewGuid());
        }

        [TearDown]
        public void Cleanup()
        {
            DraftRunSessionState.ResetSessionState();
            DailyDungeonSessionState.EnsureAccountScope(string.Empty);
        }

        private static bool HasReturnContext() =>
            (bool)typeof(BattleBootstrapper)
                .GetMethod("HasDraftRunContextForSceneReturn", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, null);

        [Test]
        public void DailyDungeonBattleWithoutAMainRunDeck_StillReturnsToTheDeckScreen()
        {
            Assume.That(DraftRunSessionState.HasDraftedDeckReady || AccountSessionState.HasSavedDraftDeck, Is.False,
                "No main-run deck in this fixture.");
            Assert.That(HasReturnContext(), Is.False, "An ordinary battle with no run deck has nothing to return to.");

            DailyDungeonSessionState.Enter(AccountSessionState.AccountId);
            DailyDungeonSessionState.SetBattleBinding("daily-attempt", "daily-draft", "daily-deck");
            DraftRunSessionState.QueueAiChallengeBattleStart("daily-match", "daily-attempt");
            Assert.That(DraftRunSessionState.TryConsumePendingBattleStart(out _, out var mode), Is.True,
                "The Daily Dungeon battle itself starts without a main-run deck.");
            Assert.That(mode, Is.EqualTo(DraftBattleLaunchMode.OnlineAiChallenge));
            Assert.That(DraftRunSessionState.ActiveBattleGameMode, Is.EqualTo("ai_challenge"));

            Assert.That(HasReturnContext(), Is.True, "The finished challenge battle queues the return.");
        }

        [Test]
        public void AnOrdinaryBattleAfterAChallenge_NoLongerCountsAsAChallenge()
        {
            DraftRunSessionState.QueueAiChallengeBattleStart("daily-match", "daily-attempt");
            DraftRunSessionState.TryConsumePendingBattleStart(out _, out _);
            Assert.That(HasReturnContext(), Is.True);

            DraftRunSessionState.ApplyAuthoritativeBattleMode("run", null);
            Assert.That(HasReturnContext(), Is.False, "Back to the main-run rule: it needs the run deck.");
        }
    }
}
