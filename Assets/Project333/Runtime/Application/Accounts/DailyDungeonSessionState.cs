using System;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Application.Accounts
{
    // Client-side Daily Dungeon state (CC-20261212-08). Holds only what the screens need between scene loads:
    // whether the borrowed deck/deck-building/battle scenes run in Daily Dungeon mode, the last server status,
    // and the daily deck a Daily Dungeon battle joins with. The server stays authoritative for all of it.
    public static class DailyDungeonSessionState
    {
        private static string s_accountId = string.Empty;

        // True after the start screen's Daily Dungeon button, until the player returns to the start screen.
        public static bool IsActive { get; private set; }
        public static DailyDungeonStatusResponse LastStatus { get; private set; }

        // The admission the next/current Daily Dungeon battle joins: the battle binds the daily draft in the RunId slot.
        public static string BattleAttemptId { get; private set; } = string.Empty;
        public static string BattleDraftId { get; private set; } = string.Empty;
        public static string BattleDeckId { get; private set; } = string.Empty;

        // A finished Daily Dungeon battle whose receipt the deck screen still has to show (card pack reveal etc.).
        public static string PendingResultAttemptId { get; private set; } = string.Empty;

        public static void Enter(string accountId)
        {
            EnsureAccountScope(accountId);
            IsActive = true;
        }

        public static void Exit()
        {
            IsActive = false;
        }

        public static void EnsureAccountScope(string accountId)
        {
            var account = accountId?.Trim() ?? string.Empty;
            if (string.Equals(account, s_accountId, StringComparison.OrdinalIgnoreCase)) return;
            s_accountId = account;
            IsActive = false;
            LastStatus = null;
            ClearBattleBinding();
            PendingResultAttemptId = string.Empty;
        }

        public static void ApplyStatus(DailyDungeonStatusResponse status)
        {
            LastStatus = status;
        }

        public static void ApplyDraft(DailyDungeonDraftResponseDto draft)
        {
            if (LastStatus != null) LastStatus.Draft = draft;
        }

        public static void SetBattleBinding(string attemptId, string draftId, string deckId)
        {
            if (string.IsNullOrWhiteSpace(attemptId) || string.IsNullOrWhiteSpace(draftId) || string.IsNullOrWhiteSpace(deckId))
                throw new ArgumentException("A Daily Dungeon attempt, draft and deck are required.");
            BattleAttemptId = attemptId.Trim();
            BattleDraftId = draftId.Trim();
            BattleDeckId = deckId.Trim();
            PendingResultAttemptId = BattleAttemptId;
        }

        public static void ClearBattleBinding()
        {
            BattleAttemptId = string.Empty;
            BattleDraftId = string.Empty;
            BattleDeckId = string.Empty;
        }

        public static bool IsDailyAttempt(string attemptId) =>
            !string.IsNullOrWhiteSpace(attemptId) && !string.IsNullOrWhiteSpace(BattleAttemptId) &&
            string.Equals(attemptId.Trim(), BattleAttemptId, StringComparison.OrdinalIgnoreCase);

        public static bool TryGetBattleBinding(string attemptId, out string draftId, out string deckId)
        {
            draftId = string.Empty;
            deckId = string.Empty;
            if (!IsDailyAttempt(attemptId)) return false;
            draftId = BattleDraftId;
            deckId = BattleDeckId;
            return true;
        }

        public static void ClearPendingResult(string attemptId)
        {
            if (string.Equals(attemptId, PendingResultAttemptId, StringComparison.OrdinalIgnoreCase))
                PendingResultAttemptId = string.Empty;
        }

        // Shared texts (current UI language). Day names follow the server's Korean calendar day.
        public static string DayName(string dayOfWeek)
        {
            switch (dayOfWeek)
            {
                case "Monday": return After333Localization.T("daily.day_monday");
                case "Tuesday": return After333Localization.T("daily.day_tuesday");
                case "Wednesday": return After333Localization.T("daily.day_wednesday");
                case "Thursday": return After333Localization.T("daily.day_thursday");
                case "Friday": return After333Localization.T("daily.day_friday");
                case "Saturday": return After333Localization.T("daily.day_saturday");
                case "Sunday": return After333Localization.T("daily.day_sunday");
                default: return string.Empty;
            }
        }

        public static string DungeonName(string rewardKind)
        {
            switch (rewardKind)
            {
                case DailyDungeonClient.RewardGold: return After333Localization.T("daily.dungeon_gold");
                case DailyDungeonClient.RewardCardPack: return After333Localization.T("daily.dungeon_card");
                case DailyDungeonClient.RewardStardust: return After333Localization.T("daily.dungeon_stardust");
                case DailyDungeonClient.RewardTickets: return After333Localization.T("daily.dungeon_ticket");
                default: return After333Localization.T("start.daily_dungeon");
            }
        }

        public static string ShortKind(string rewardKind)
        {
            switch (rewardKind)
            {
                case DailyDungeonClient.RewardGold: return After333Localization.T("start.daily_kind_gold");
                case DailyDungeonClient.RewardCardPack: return After333Localization.T("start.daily_kind_card");
                case DailyDungeonClient.RewardStardust: return After333Localization.T("start.daily_kind_stardust");
                case DailyDungeonClient.RewardTickets: return After333Localization.T("start.daily_kind_ticket");
                default: return string.Empty;
            }
        }

        public static string RewardText(string rewardKind, int amount)
        {
            switch (rewardKind)
            {
                case DailyDungeonClient.RewardGold: return After333Localization.Tf("common.gold_amount", amount);
                case DailyDungeonClient.RewardCardPack: return After333Localization.Tf("daily.reward_card_pack", Math.Max(1, amount), EconomyConfigState.DailyDungeonPackCards);
                case DailyDungeonClient.RewardStardust: return After333Localization.Tf("gift.reward_stardust", amount);
                case DailyDungeonClient.RewardTickets: return After333Localization.Tf("daily.reward_tickets", amount);
                default: return string.Empty;
            }
        }

        // "요일 던전 · 골드 (3/3)" for the start screen button; just the title while the status is unknown.
        public static string BuildStartButtonLabel(DailyDungeonStatusResponse status)
        {
            if (status == null) return After333Localization.T("start.daily_dungeon");
            var kind = ShortKind(status.RewardKind);
            var limit = Math.Max(0, status.AttemptLimit);
            var remaining = Math.Min(limit, Math.Max(0, status.RemainingAttempts));
            return kind.Length == 0
                ? After333Localization.Tf("start.daily_dungeon_count", remaining, limit)
                : After333Localization.Tf("start.daily_dungeon_kind_count", kind, remaining, limit);
        }

        public static string FormatTimeUntil(DateTimeOffset nextResetUtc, DateTimeOffset nowUtc)
        {
            var left = nextResetUtc - nowUtc;
            if (left < TimeSpan.Zero) left = TimeSpan.Zero;
            return $"{(int)left.TotalHours:00}:{left.Minutes:00}:{left.Seconds:00}";
        }
    }
}
