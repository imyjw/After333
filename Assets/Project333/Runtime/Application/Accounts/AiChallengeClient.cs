using System;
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
    [Serializable]
    public sealed class AiChallengeAttemptResponse
    {
        public string AttemptId;
        public string MatchId;
        public string RunId;
        public string DeckId;
        public string Status;
        public int RemainingAttempts;
        public bool Replayed;
        public int RewardGold;
        public bool? Won;
        public bool IsDraw;
        public string DungeonDay;
        public bool RunWinAwarded;
        // Daily Dungeon receipts (CC-20261212-08): kind "daily", reward kind and paid amounts or opened pack cards.
        public string Kind;
        public string DailyRewardKind;
        public int RewardTickets;
        public long RewardStardust;
        public string[] RewardCardIds;
        // CC-20261213-03: card-pack copies that became gold (the card already had every copy for Lv.3).
        public long SurplusGold;
        public CardCopyConversionDto[] SurplusConversions;
        // AG-20261213-02: unopened card pack credited into user_pack_inventory on Tuesday/Friday card dungeon wins.
        public string RewardPackId;
        public bool IsDaily => string.Equals(Kind, "daily", StringComparison.OrdinalIgnoreCase);
        public bool IsFinished => string.Equals(Status, "completed", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(Status, "canceled", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(Status, "cancelled", StringComparison.OrdinalIgnoreCase);
    }

    [Serializable]
    public sealed class AiChallengeStatusResponse
    {
        public int RunLimit = 1;
        public int RemainingAttempts;
        public string RunId;
        public AiChallengeAttemptResponse PendingAttempt;

        public bool IsForRun(string runId) => !string.IsNullOrWhiteSpace(runId) &&
            !string.IsNullOrWhiteSpace(RunId) &&
            string.Equals(RunId, runId, StringComparison.OrdinalIgnoreCase);
    }

    public sealed class AiAttemptUnavailableException : InvalidOperationException
    {
        public bool Missing { get; }
        public AiAttemptUnavailableException(bool missing) : base(After333Localization.T(
            missing ? "daily.unknown" : "error.server_login_required")) => Missing = missing;
    }

    public sealed class AiChallengeClient
    {
        [Serializable]
        private sealed class StartRequest
        {
            public string RequestId;
            public string RunId;
            public string DeckId;
        }

        private readonly string _baseUrl;
        public AiChallengeClient(string baseUrl) => _baseUrl = baseUrl.TrimEnd('/');

        public Task<AiChallengeStatusResponse> GetStatusAsync(string token, CancellationToken ct) =>
            SendAsync<AiChallengeStatusResponse>("/ai-challenge/status", token, null, ct);

        public Task<AiChallengeAttemptResponse> GetAttemptAsync(string token, string attemptId, CancellationToken ct) =>
            SendAsync<AiChallengeAttemptResponse>("/ai-challenge/attempts/" + Uri.EscapeDataString(attemptId), token, null, ct);

        public async Task<AiChallengeAttemptResponse> StartAsync(string token, string runId, string deckId, CancellationToken ct)
        {
            var accountId = AccountSessionState.AccountId;
            if (string.IsNullOrWhiteSpace(accountId)) throw new InvalidOperationException(After333Localization.T("error.server_login_required"));
            var key = PendingKey(accountId);
            var intent = PlayerPrefs.HasKey(key)
                ? JsonConvert.DeserializeObject<StartRequest>(PlayerPrefs.GetString(key)) : null;
            if (intent == null)
            {
                intent = new StartRequest { RequestId = Guid.NewGuid().ToString("D"), RunId = runId, DeckId = deckId };
                PlayerPrefs.SetString(key, JsonConvert.SerializeObject(intent));
                PlayerPrefs.Save();
            }

            // Preserve the exact request across uncertain responses, scene changes and app restarts.
            var response = await SendAsync<AiChallengeAttemptResponse>(
                "/ai-challenge/start", token, JsonConvert.SerializeObject(intent), ct,
                () => { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); });
            if (response == null || string.IsNullOrWhiteSpace(response.AttemptId) ||
                string.IsNullOrWhiteSpace(response.MatchId))
                throw new InvalidOperationException(After333Localization.T("error.bonus_unconfirmed"));
            if (!string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase))
                throw new OperationCanceledException("The signed-in account changed.");
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            return response;
        }

        public void AcknowledgePendingAttempt()
        {
            PlayerPrefs.DeleteKey(PendingKey(AccountSessionState.AccountId));
            PlayerPrefs.Save();
        }

        private string PendingKey(string accountId)
        {
            using var hash = SHA256.Create();
            return "Project333.PendingAiChallenge." + BitConverter.ToString(hash.ComputeHash(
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
                var code = error?.ResolvedError?.ResolvedCode;
                if (path.StartsWith("/ai-challenge/attempts/", StringComparison.Ordinal))
                {
                    if (request.responseCode == 404 && code == "ai_challenge_not_found")
                        throw new AiAttemptUnavailableException(true);
                    if (request.responseCode == 401 || request.responseCode == 403)
                        throw new AiAttemptUnavailableException(false);
                }
                if (request.responseCode >= 400 && request.responseCode < 500 &&
                    (code == "ai_challenge_run_limit" || code == "ai_challenge_daily_limit" ||
                     code == "ai_challenge_limit_reached" ||
                     code == "active_run_not_found" || code == "run_not_found" ||
                     code == "run_not_active" || code == "deck_not_found" ||
                     code == "draft_not_complete" || code == "ai_challenge_deck_invalid" ||
                     code == "ai_challenge_request_invalid" || code == "ai_challenge_request_conflict" ||
                     code == "battle_already_active" || code == "battle_reconnect_required" ||
                     code == "ai_challenge_pending" || code == "ai_challenge_not_available"))
                    definitiveRejection?.Invoke();
                throw new InvalidOperationException(After333Localization.LocalizeKoreanMessage(error?.ResolvedError?.ResolvedMessage, "error.") ??
                    After333Localization.T("error.server_connect_failed"));
            }
            return JsonConvert.DeserializeObject<T>(request.downloadHandler.text);
        }
    }
}
