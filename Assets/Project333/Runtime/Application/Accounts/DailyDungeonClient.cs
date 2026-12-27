using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Presentation.Localization;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Project333.Runtime.Application.Accounts
{
    // Daily Dungeon (요일 던전, CC-20261212-08). Rules: docs/daily_dungeon.md. The server decides the day, the
    // reward kind, the deck offers and every admission; the client only shows the answers.
    [Serializable]
    public sealed class DailyDungeonDraftResponseDto
    {
        public string DraftId;
        public string DungeonDay;
        public string Status;
        public string[] PickCardIds;
        public string[] CurrentOfferCardIds;
        public int RerollsUsed;
        public int RerollLimit = 3;
        public string DeckId;

        public IReadOnlyList<string> Picks => PickCardIds ?? Array.Empty<string>();
        public IReadOnlyList<string> Offer => CurrentOfferCardIds ?? Array.Empty<string>();
        public bool IsReady => string.Equals(Status, "ready", StringComparison.OrdinalIgnoreCase) &&
                               !string.IsNullOrWhiteSpace(DeckId);
    }

    [Serializable]
    public sealed class DailyOutcomeDto
    {
        public string AttemptId;
        public string Outcome;
        public string RewardKind;
        public long Amount;
    }

    [Serializable]
    public sealed class DailyDungeonStatusResponse
    {
        public string DungeonDay;
        public string DayOfWeek;
        public string RewardKind;
        public int RewardAmount;
        public DateTimeOffset NextResetUtc;
        public DateTimeOffset ServerNowUtc;
        public int AttemptLimit = 3;
        public int RemainingAttempts;
        public DailyDungeonDraftResponseDto Draft;
        public AiChallengeAttemptResponse PendingAttempt;
        public DailyOutcomeDto[] History;
        public string[] Week;
    }

    [Serializable]
    public sealed class DailyDungeonDraftResponse
    {
        public DailyDungeonDraftResponseDto Draft;
        public bool Replayed;
    }

    [Serializable]
    public sealed class DailyDungeonStartResponse
    {
        public string AttemptId;
        public string MatchId;
        public string DraftId;
        public string DeckId;
        public string Status;
        public string RewardKind;
        public int RemainingAttempts;
        public bool Replayed;
    }

    public sealed class DailyDungeonClientException : InvalidOperationException
    {
        public string Code { get; }
        public bool Retryable { get; }
        public bool RequiresLogin { get; }
        public DailyDungeonClientException(string code, string message, bool retryable = false, bool requiresLogin = false) : base(message)
        {
            Code = code ?? string.Empty;
            Retryable = retryable;
            RequiresLogin = requiresLogin;
        }
    }

    public sealed class DailyDungeonClient
    {
        public const string RewardGold = "gold";
        public const string RewardCardPack = "card_pack";
        public const string RewardStardust = "stardust";
        public const string RewardTickets = "tickets";

        [Serializable]
        private sealed class StartRequest
        {
            public string RequestId;
            public string DraftId;
            public string DeckId;
        }

        private readonly string _baseUrl;
        public DailyDungeonClient(string baseUrl) => _baseUrl = (baseUrl ?? string.Empty).TrimEnd('/');

        public Task<DailyDungeonStatusResponse> GetStatusAsync(string token, CancellationToken ct) =>
            SendAsync<DailyDungeonStatusResponse>("/daily-dungeon/status", token, null, ct);

        public Task<DailyDungeonDraftResponse> StartDraftAsync(string token, CancellationToken ct) =>
            SendAsync<DailyDungeonDraftResponse>("/daily-dungeon/draft/start", token, "{}", ct);

        public Task<DailyDungeonDraftResponse> SelectAsync(string token, string draftId, string cardId, int pickIndex,
            CancellationToken ct) =>
            SendAsync<DailyDungeonDraftResponse>("/daily-dungeon/draft/select", token,
                JsonConvert.SerializeObject(new { DraftId = draftId, CardId = cardId, PickIndex = pickIndex }), ct);

        public Task<DailyDungeonDraftResponse> RerollAsync(string token, string draftId, int pickIndex, int rerollsUsed,
            CancellationToken ct) =>
            SendAsync<DailyDungeonDraftResponse>("/daily-dungeon/draft/reroll", token,
                JsonConvert.SerializeObject(new
                {
                    DraftId = draftId, PickIndex = pickIndex, RerollsUsed = rerollsUsed,
                    RequestId = Guid.NewGuid().ToString("D")
                }), ct);

        public Task<DailyDungeonStartResponse> StartAsync(string token, string draftId, string deckId, CancellationToken ct) =>
            StartCoreAsync(token, draftId, deckId, ct, false);

        public void AcknowledgePendingAttempt()
        {
            PlayerPrefs.DeleteKey(PendingKey(AccountSessionState.AccountId));
            PlayerPrefs.Save();
        }

        private async Task<DailyDungeonStartResponse> StartCoreAsync(string token, string draftId, string deckId,
            CancellationToken ct, bool retriedAfterFinishedReplay)
        {
            var accountId = AccountSessionState.AccountId;
            if (string.IsNullOrWhiteSpace(accountId)) throw new InvalidOperationException(After333Localization.T("error.server_login_required"));
            var key = PendingKey(accountId);
            var intent = PlayerPrefs.HasKey(key)
                ? JsonConvert.DeserializeObject<StartRequest>(PlayerPrefs.GetString(key)) : null;
            if (intent == null || !string.Equals(intent.DraftId, draftId, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(intent.DeckId, deckId, StringComparison.OrdinalIgnoreCase))
            {
                intent = new StartRequest { RequestId = Guid.NewGuid().ToString("D"), DraftId = draftId, DeckId = deckId };
                PlayerPrefs.SetString(key, JsonConvert.SerializeObject(intent));
                PlayerPrefs.Save();
            }

            // The same request survives an uncertain response, a scene change or an app restart: no double charge.
            var response = await SendAsync<DailyDungeonStartResponse>("/daily-dungeon/start", token,
                JsonConvert.SerializeObject(intent), ct, () => { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); });
            if (response == null || string.IsNullOrWhiteSpace(response.AttemptId) || string.IsNullOrWhiteSpace(response.MatchId))
                throw new InvalidOperationException(After333Localization.T("error.daily_start_unconfirmed"));
            // A saved request from an earlier, already finished entry replays that entry: start a new one once.
            if (response.Replayed && !string.Equals(response.Status, "reserved", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(response.Status, "active", StringComparison.OrdinalIgnoreCase) && !retriedAfterFinishedReplay)
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                return await StartCoreAsync(token, draftId, deckId, ct, true);
            }
            if (!string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase))
                throw new OperationCanceledException("The signed-in account changed.");
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            return response;
        }

        public static string DescribeError(string code)
        {
            switch (code)
            {
                case "daily_dungeon_limit": return After333Localization.T("error.daily_limit");
                case "daily_dungeon_deck_invalid": return After333Localization.T("error.daily_deck_invalid");
                case "daily_dungeon_day_changed": return After333Localization.T("error.daily_day_changed");
                case "draft_reroll_limit_reached": return After333Localization.T("error.daily_reroll_limit");
                case "stale_draft_pick_index":
                case "stale_draft_reroll":
                case "card_not_in_draft_offer": return After333Localization.T("error.daily_stale_draft");
                case "ai_challenge_pending": return After333Localization.T("error.daily_other_pending");
                case "battle_already_active":
                case "battle_reconnect_required": return After333Localization.T("error.daily_battle_active");
                case "nickname_required": return After333Localization.T("error.nickname_required");
                default: return null;
            }
        }

        private static bool IsAdmissionRejection(string code) => code is
            "daily_dungeon_limit" or "daily_dungeon_deck_invalid" or "daily_dungeon_day_changed" or
            "daily_dungeon_request_invalid" or "ai_challenge_request_conflict" or "ai_challenge_pending" or
            "battle_already_active" or "battle_reconnect_required" or "nickname_required" or
            "invalid_json" or "invalid_request";

        private string PendingKey(string accountId)
        {
            using var hash = SHA256.Create();
            return "Project333.PendingDailyDungeon." + BitConverter.ToString(hash.ComputeHash(
                Encoding.UTF8.GetBytes(_baseUrl + "\n" + accountId))).Replace("-", string.Empty);
        }

        private async Task<T> SendAsync<T>(string path, string token, string body, CancellationToken ct,
            Action definitiveRejection = null)
        {
            if (string.IsNullOrWhiteSpace(token)) throw new InvalidOperationException(After333Localization.T("error.server_login_required"));
            using var request = new UnityWebRequest(_baseUrl + path,
                body == null ? UnityWebRequest.kHttpVerbGET : UnityWebRequest.kHttpVerbPOST)
            {
                downloadHandler = new DownloadHandlerBuffer()
            };
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            await AccountHttpTransport.SendAsync(request, ct);
            if (request.result != UnityWebRequest.Result.Success)
            {
                ApiErrorEnvelope error = null;
                try { error = JsonUtility.FromJson<ApiErrorEnvelope>(request.downloadHandler.text); }
                catch { }
                var code = error?.ResolvedError?.ResolvedCode ?? string.Empty;
                long status = request.responseCode;
                bool retryable = status == 0 || status >= 500 || status == 408 || status == 429;
                bool requiresLogin = status == 401 || status == 403;
                // A timeout, throttle or auth challenge does not settle a saved admission.
                if ((status == 400 || status == 409) && IsAdmissionRejection(code))
                    definitiveRejection?.Invoke();
                var message = requiresLogin ? After333Localization.T("error.server_login_required") :
                    DescribeError(code) ?? After333Localization.T(retryable ? "error.server_connect_failed" : "error.daily_request_failed");
                throw new DailyDungeonClientException(code, message, retryable, requiresLogin);
            }
            return JsonConvert.DeserializeObject<T>(request.downloadHandler.text);
        }
    }
}
