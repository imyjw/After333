using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation.Online
{
    // Automatic return to an interrupted battle (user decision 2026-12-12, CC-20261212-05).
    // The start screen no longer shows a reconnect button: when the server says this account still has
    // a battle it may rejoin, every menu screen sends the player straight back to it.

    // A menu screen the player can be taken away from for an automatic battle return.
    public interface IBattleAutoReturnHost
    {
        // False while the screen is signing in, has a state-changing request in flight (purchase,
        // upgrade, pick save, matchmaking) or is already leaving. The return waits until it is true.
        bool CanLeaveForBattleAutoReturn { get; }

        // True for a screen that already polls /battle/reconnect-status itself (the deck screen) and
        // reports what it finds through BattleAutoReturnCoordinator.TryStart; the coordinator then does
        // not poll on that screen as well.
        bool ReportsBattleReconnectStatus { get; }
    }

    public enum BattleAutoReturnKind
    {
        Pvp,
        ServerAi,
        AiChallenge,
        // A Bonus Dungeon attempt the server reserved (attempt already used) before its battle started.
        ReservedAiChallenge
    }

    public enum BattleAutoReturnDecision
    {
        Allowed,
        Invalid,
        CoolingDown,
        Exhausted
    }

    public sealed class BattleAutoReturnTarget
    {
        public string AccountId = string.Empty;
        public string MatchId = string.Empty;
        public int RemainingSeconds;
        public BattleAutoReturnKind Kind;
        public string AiChallengeAttemptId = string.Empty;
        // A Daily Dungeon battle (CC-20261212-08): it joins with the daily deck and returns to the Daily Dungeon screen.
        public bool IsDailyDungeon;
        public string DailyDraftId = string.Empty;
        public string DailyDeckId = string.Empty;
        // The server answer (or, for a reserved Bonus Dungeon, the equivalent) the battle launch uses.
        public PvpReconnectStatusResponse Status;

        public string Key => BattleAutoReturnAttempts.Key(AccountId, MatchId);
    }

    public static class BattleAutoReturnRules
    {
        // Reserved Bonus Dungeon attempts have no server reconnect deadline; this matches the time the
        // battle launch has always been given for them.
        public const int ReservedAiChallengeLaunchSeconds = 60;

        // The server is the only source: a live reconnect reservation for this account first, then a
        // reserved (not yet started) Bonus Dungeon attempt of the account's current run.
        public static bool TryResolve(
            string accountId,
            string activeRunId,
            PvpReconnectStatusResponse status,
            AiChallengeStatusResponse challenge,
            out BattleAutoReturnTarget target)
        {
            target = null;
            var account = accountId?.Trim() ?? string.Empty;
            if (account.Length == 0)
            {
                return false;
            }

            if (status != null && status.ResolvedHasReconnectableBattle)
            {
                var matchId = status.ResolvedMatchId?.Trim() ?? string.Empty;
                var remainingSeconds = status.ResolvedRemainingSeconds;
                if (matchId.Length == 0 || remainingSeconds <= 0)
                {
                    return false;
                }

                target = new BattleAutoReturnTarget
                {
                    AccountId = account,
                    MatchId = matchId,
                    RemainingSeconds = remainingSeconds,
                    Kind = status.ResolvedIsAiChallenge
                        ? BattleAutoReturnKind.AiChallenge
                        : status.ResolvedIsServerAiBattle
                            ? BattleAutoReturnKind.ServerAi
                            : BattleAutoReturnKind.Pvp,
                    AiChallengeAttemptId = status.ResolvedAiChallengeAttemptId ?? string.Empty,
                    Status = status
                };
                return true;
            }

            var runId = activeRunId?.Trim() ?? string.Empty;
            var pending = challenge != null && challenge.IsForRun(runId) ? challenge.PendingAttempt : null;
            if (pending == null ||
                !string.Equals(pending.Status, "reserved", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(pending.RunId, runId, StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(pending.MatchId) ||
                string.IsNullOrWhiteSpace(pending.AttemptId))
            {
                return false;
            }

            target = new BattleAutoReturnTarget
            {
                AccountId = account,
                MatchId = pending.MatchId.Trim(),
                RemainingSeconds = ReservedAiChallengeLaunchSeconds,
                Kind = BattleAutoReturnKind.ReservedAiChallenge,
                AiChallengeAttemptId = pending.AttemptId.Trim(),
                Status = new PvpReconnectStatusResponse
                {
                    HasReconnectableBattle = true,
                    MatchId = pending.MatchId.Trim(),
                    RemainingSeconds = ReservedAiChallengeLaunchSeconds,
                    BattleMode = "pve",
                    GameMode = "ai_challenge",
                    AiChallengeAttemptId = pending.AttemptId.Trim()
                }
            };
            return true;
        }

        // Queues the same battle start the former reconnect button queued. The battle scene then joins
        // the original match with the authenticated account; the server restores seat, run and deck.
        public static void QueueBattleLaunch(BattleAutoReturnTarget target)
        {
            if (target == null || target.Status == null)
            {
                throw new ArgumentException("A resolved battle return target is required.", nameof(target));
            }

            DraftRunSessionState.EnsureAccountScope(target.AccountId);
            if (target.IsDailyDungeon && target.DailyDraftId.Length > 0 && target.DailyDeckId.Length > 0)
            {
                DailyDungeonSessionState.Enter(target.AccountId);
                DailyDungeonSessionState.SetBattleBinding(target.AiChallengeAttemptId, target.DailyDraftId, target.DailyDeckId);
            }
            else
            {
                DailyDungeonSessionState.Exit();
            }

            if (target.Kind == BattleAutoReturnKind.ReservedAiChallenge)
            {
                DraftRunSessionState.QueueAiChallengeBattleStart(target.MatchId, target.AiChallengeAttemptId);
                return;
            }

            DraftRunSessionState.QueueBattleReconnect(target.Status);
        }

        // A reserved (not yet started) Daily Dungeon attempt from /daily-dungeon/status (CC-20261212-08).
        public static bool TryResolveDailyReserved(string accountId, DailyDungeonStatusResponse daily,
            out BattleAutoReturnTarget target)
        {
            target = null;
            var account = accountId?.Trim() ?? string.Empty;
            var pending = daily?.PendingAttempt;
            if (account.Length == 0 || pending == null ||
                !string.Equals(pending.Status, "reserved", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(pending.MatchId) || string.IsNullOrWhiteSpace(pending.AttemptId) ||
                string.IsNullOrWhiteSpace(pending.RunId) || string.IsNullOrWhiteSpace(pending.DeckId))
            {
                return false;
            }

            target = new BattleAutoReturnTarget
            {
                AccountId = account,
                MatchId = pending.MatchId.Trim(),
                RemainingSeconds = ReservedAiChallengeLaunchSeconds,
                Kind = BattleAutoReturnKind.ReservedAiChallenge,
                AiChallengeAttemptId = pending.AttemptId.Trim(),
                IsDailyDungeon = true,
                Status = new PvpReconnectStatusResponse
                {
                    HasReconnectableBattle = true,
                    MatchId = pending.MatchId.Trim(),
                    RemainingSeconds = ReservedAiChallengeLaunchSeconds,
                    BattleMode = "pve",
                    GameMode = "ai_challenge",
                    AiChallengeAttemptId = pending.AttemptId.Trim()
                }
            };
            return true;
        }

        // Marks the target as a Daily Dungeon battle when the server attempt says so (the launch then joins with
        // the daily deck and returns to the Daily Dungeon screen). Session state changes only at launch.
        public static void ApplyDailyDungeonBinding(BattleAutoReturnTarget target, AiChallengeAttemptResponse attempt)
        {
            if (target == null || attempt == null || !attempt.IsDaily) return;
            if (string.IsNullOrWhiteSpace(attempt.RunId) || string.IsNullOrWhiteSpace(attempt.DeckId)) return;
            if (!string.Equals(attempt.AttemptId?.Trim(), target.AiChallengeAttemptId, StringComparison.OrdinalIgnoreCase)) return;
            target.IsDailyDungeon = true;
            target.DailyDraftId = attempt.RunId.Trim();
            target.DailyDeckId = attempt.DeckId.Trim();
        }

        public static string BuildNoticeDetail(BattleAutoReturnTarget target) =>
            target != null && target.IsDailyDungeon && target.Kind == BattleAutoReturnKind.ReservedAiChallenge
                ? After333Localization.T("battle.auto_return_daily")
                : BuildNoticeDetail(target?.Kind ?? BattleAutoReturnKind.Pvp);

        public static string BuildNoticeDetail(BattleAutoReturnKind kind)
        {
            return kind == BattleAutoReturnKind.ReservedAiChallenge
                ? After333Localization.T("battle.auto_return_bonus")
                : After333Localization.T("battle.auto_return_reconnect");
        }
    }

    // Stops an automatic return from repeating forever, e.g. a server that keeps reporting a battle the
    // battle screen cannot join. Counts consecutive automatic launches per account and match; a battle
    // that is actually joined clears its count, so a later disconnect in the same match returns again.
    public static class BattleAutoReturnAttempts
    {
        public const int MaxConsecutiveAttempts = 3;
        public const double RetryCooldownSeconds = 10d;
        public const double AttemptMemorySeconds = 600d;

        private static readonly Dictionary<string, List<double>> s_attempts =
            new Dictionary<string, List<double>>(StringComparer.Ordinal);

        public static string Key(string accountId, string matchId) =>
            (accountId?.Trim() ?? string.Empty) + "\n" + (matchId?.Trim() ?? string.Empty);

        public static BattleAutoReturnDecision Evaluate(string accountId, string matchId, double nowSeconds)
        {
            if (string.IsNullOrWhiteSpace(accountId) || string.IsNullOrWhiteSpace(matchId))
            {
                return BattleAutoReturnDecision.Invalid;
            }

            if (!s_attempts.TryGetValue(Key(accountId, matchId), out var attempts))
            {
                return BattleAutoReturnDecision.Allowed;
            }

            Prune(attempts, nowSeconds);
            if (attempts.Count >= MaxConsecutiveAttempts)
            {
                return BattleAutoReturnDecision.Exhausted;
            }

            return attempts.Count > 0 && nowSeconds - attempts[attempts.Count - 1] < RetryCooldownSeconds
                ? BattleAutoReturnDecision.CoolingDown
                : BattleAutoReturnDecision.Allowed;
        }

        public static void Record(string accountId, string matchId, double nowSeconds)
        {
            if (string.IsNullOrWhiteSpace(accountId) || string.IsNullOrWhiteSpace(matchId))
            {
                return;
            }

            var key = Key(accountId, matchId);
            if (!s_attempts.TryGetValue(key, out var attempts))
            {
                attempts = new List<double>();
                s_attempts.Add(key, attempts);
            }

            Prune(attempts, nowSeconds);
            attempts.Add(nowSeconds);
        }

        public static int CountFor(string accountId, string matchId) =>
            s_attempts.TryGetValue(Key(accountId, matchId), out var attempts) ? attempts.Count : 0;

        // The battle screen received the battle's first state: the return worked.
        public static void NotifyBattleJoined(string accountId, string matchId)
        {
            s_attempts.Remove(Key(accountId, matchId));
        }

        public static void Reset()
        {
            s_attempts.Clear();
        }

        private static void Prune(List<double> attempts, double nowSeconds)
        {
            attempts.RemoveAll(time => nowSeconds - time >= AttemptMemorySeconds || time > nowSeconds);
        }
    }
}
