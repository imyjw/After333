using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Draft;

namespace Project333.Tests.EditMode
{
    // 2026-12-10 (CC-20261210-03): after logging out of account B (5W 2L run) and into account A,
    // the Draft scene showed B's "5 Wins 2 Losses" because the static local run record was never bound
    // to an account, and A's lower server record looked "behind" the local one.
    public sealed class AccountSwitchRunStateTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private readonly Dictionary<PropertyInfo, object> _savedAccountState =
            new Dictionary<PropertyInfo, object>();

        [SetUp]
        public void SetUp()
        {
            // In-memory account state only: no login, credential storage or HTTP requests.
            foreach (var property in typeof(AccountSessionState).GetProperties(BindingFlags.Public | BindingFlags.Static))
            {
                if (property.GetSetMethod(nonPublic: true) != null)
                {
                    _savedAccountState[property] = property.GetValue(null);
                }
            }

            DraftRunSessionState.ResetSessionState();
        }

        [TearDown]
        public void TearDown()
        {
            DraftRunSessionState.ResetSessionState();
            foreach (var pair in _savedAccountState)
            {
                pair.Key.SetValue(null, pair.Value);
            }

            _savedAccountState.Clear();
        }

        [Test]
        public void SwitchingAccount_DiscardsPreviousAccountRecordDeckAndRunIds()
        {
            PlayAccountBRun();

            Assert.That(DraftRunSessionState.EnsureAccountScope("account-a"), Is.True);

            Assert.That(DraftRunSessionState.OwnerAccountId, Is.EqualTo("account-a"));
            Assert.That(DraftRunSessionState.Wins, Is.Zero);
            Assert.That(DraftRunSessionState.Losses, Is.Zero);
            Assert.That(DraftRunSessionState.ServerRunId, Is.Empty);
            Assert.That(DraftRunSessionState.ServerDeckId, Is.Empty);
            Assert.That(DraftRunSessionState.HasDraftedDeckReady, Is.False);
            Assert.That(DraftRunSessionState.CurrentDraftDeckCardIds, Is.Empty);
            Assert.That(DraftRunSessionState.LastCompletedDraftDeckCardIds, Is.Empty);
            Assert.That(DraftRunSessionState.LastBattleOutcomeText, Is.Empty);
        }

        [Test]
        public void SameAccount_KeepsLocalRecordForBattleToDraftReturn()
        {
            PlayAccountBRun();

            Assert.That(DraftRunSessionState.EnsureAccountScope("account-b"), Is.False);

            Assert.That(DraftRunSessionState.Wins, Is.EqualTo(5));
            Assert.That(DraftRunSessionState.Losses, Is.EqualTo(2));
            Assert.That(DraftRunSessionState.ServerRunId, Is.EqualTo("run-b"));
            Assert.That(DraftRunSessionState.HasDraftedDeckReady, Is.True);
        }

        [Test]
        public void SignedOutScope_DiscardsRecordAndNextAccountStartsClean()
        {
            PlayAccountBRun();

            Assert.That(DraftRunSessionState.EnsureAccountScope(string.Empty), Is.True);
            Assert.That(DraftRunSessionState.OwnerAccountId, Is.Empty);
            Assert.That(DraftRunSessionState.Wins, Is.Zero);

            Assert.That(DraftRunSessionState.EnsureAccountScope("account-a"), Is.False);
            Assert.That(DraftRunSessionState.OwnerAccountId, Is.EqualTo("account-a"));
            Assert.That(DraftRunSessionState.Losses, Is.Zero);
        }

        [Test]
        public void LogoutReset_ClearsOwnerAndRecord()
        {
            PlayAccountBRun();

            DraftRunSessionState.ResetSessionState();

            Assert.That(DraftRunSessionState.OwnerAccountId, Is.Empty);
            Assert.That(DraftRunSessionState.Wins, Is.Zero);
            Assert.That(DraftRunSessionState.Losses, Is.Zero);
            Assert.That(DraftRunSessionState.ServerRunId, Is.Empty);
        }

        [Test]
        public void DraftEntryAfterSwitch_ShowsAndAbandonsOnlyTheNewAccountsRun()
        {
            PlayAccountBRun();
            SignInAccountAWithServerRun(wins: 1, losses: 1);

            // Draft scene entry (Awake), then the first UI refresh before /me returns.
            DraftRunSessionState.EnsureAccountScope(AccountSessionState.AccountId);
            InvokeDraftStatic("ReconcileLocalRunRecordFromAccountState");

            Assert.That(DraftRunSessionState.Wins, Is.EqualTo(1));
            Assert.That(DraftRunSessionState.Losses, Is.EqualTo(1));
            Assert.That(DraftRunSessionState.ServerRunId, Is.EqualTo("run-a"));
            Assert.That(InvokeDraftStatic("ResolveAbandonableRunId"), Is.EqualTo("run-a"));
        }

        [Test]
        public void LegacyUnscopedRecord_FromAnotherRun_IsNotTreatedAsAheadOfServer()
        {
            Assert.That(DraftSceneController.ShouldDiscardLocalRunRecord("run-b", "run-a"), Is.True);
            Assert.That(DraftSceneController.ShouldDiscardLocalRunRecord("RUN-A", "run-a"), Is.False);
            Assert.That(DraftSceneController.ShouldDiscardLocalRunRecord(string.Empty, "run-a"), Is.False);
            Assert.That(DraftSceneController.ShouldDiscardLocalRunRecord("run-b", string.Empty), Is.False);
        }

        private static void PlayAccountBRun()
        {
            DraftRunSessionState.EnsureAccountScope("account-b");
            DraftRunSessionState.SetDraftDeck(CreateDeck(33));
            DraftRunSessionState.SetServerRunDeckMetadata("run-b", "deck-b");
            DraftRunSessionState.ApplyServerRunRecord(5, 1);
            DraftRunSessionState.RecordBattleResult(playerWon: false);
        }

        private static void SignInAccountAWithServerRun(int wins, int losses)
        {
            SetAccountProperty("AccountId", "account-a");
            SetAccountProperty("SessionToken", "account-switch-test-session");
            SetAccountProperty("ActiveRunId", "run-a");
            SetAccountProperty("ActiveDeckId", "deck-a");
            SetAccountProperty("ActiveRunStatus", "in_progress");
            SetAccountProperty("ActiveRunWins", wins);
            SetAccountProperty("ActiveRunLosses", losses);
            SetAccountProperty("LatestRunId", "run-a");
            SetAccountProperty("LatestDeckId", "deck-a");
            SetAccountProperty("LatestRunStatus", "in_progress");
            SetAccountProperty("LatestRunWins", wins);
            SetAccountProperty("LatestRunLosses", losses);
            SetAccountProperty("LatestRunRewardClaimedAt", string.Empty);
        }

        private static void SetAccountProperty(string name, object value)
        {
            var property = typeof(AccountSessionState).GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            Assert.That(property, Is.Not.Null, name);
            property.SetValue(null, value);
        }

        private static object InvokeDraftStatic(string name)
        {
            var method = typeof(DraftSceneController).GetMethod(name, PrivateStatic);
            Assert.That(method, Is.Not.Null, name);
            return method.Invoke(null, null);
        }

        private static List<string> CreateDeck(int count)
        {
            var deck = new List<string>(count);
            for (var i = 0; i < count; i++)
            {
                deck.Add($"card-{i}");
            }

            return deck;
        }
    }
}
