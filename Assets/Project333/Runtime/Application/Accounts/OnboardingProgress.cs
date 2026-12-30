using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Project333.Runtime.Application.Accounts
{
    [Serializable]
    public sealed class OnboardingResponse
    {
        public string Status;
        public bool GuideSeen;
        public bool HasUnclaimedGift;
        public bool IsFinal => Status == "Completed" || Status == "Skipped";
        public bool RequiresIntro => Status == "NotStarted" || Status == "InProgress";
    }

    public sealed partial class GuestAuthClient
    {
        [Serializable]
        private sealed class OnboardingRequest { public string action; }

        public Task<OnboardingResponse> OnboardingAsync(string token, string action, CancellationToken cancellation)
        {
            if (string.IsNullOrWhiteSpace(token)) throw new InvalidOperationException("Session required.");
            const string path = "/account/onboarding";
            if (action == "Read") return GetJsonAsync<OnboardingResponse>(path, token, cancellation);
            return PostJsonAsync<OnboardingRequest, OnboardingResponse>(path,
                new OnboardingRequest { action = action }, token, cancellation);
        }
    }

    // Only unacknowledged writes live on disk. Never persist a session token or a gift snapshot.
    public sealed class OnboardingProgress
    {
        private readonly string _origin;
        private readonly string _account;
        private readonly string _resultKey;
        private readonly string _guideKey;

        public OnboardingProgress(string origin, string account)
        {
            if (string.IsNullOrWhiteSpace(origin) || string.IsNullOrWhiteSpace(account))
                throw new ArgumentException("Missing account scope.");
            _origin = origin;
            _account = account;
            var prefix = Project333ClientProfile.ToScopedPlayerPrefsKey("After333.Onboarding." + origin + "." + account);
            _resultKey = prefix + ".Result";
            _guideKey = prefix + ".Guide";
        }

        public bool IsCurrent => AccountSessionState.IsAuthenticated && !AccountSessionState.WasSessionReplaced &&
            _account == AccountSessionState.AccountId && _origin == AccountSessionState.ServerUrl;
        public bool GuidePending => PlayerPrefs.GetInt(_guideKey, 0) == 1;
        public string PendingResult => PlayerPrefs.GetString(_resultKey, "");

        public void QueueResult(string result)
        {
            if (result != "Completed" && result != "Skipped") throw new ArgumentOutOfRangeException(nameof(result));
            PlayerPrefs.SetString(_resultKey, result);
            PlayerPrefs.Save();
        }

        public void QueueGuide()
        {
            PlayerPrefs.SetInt(_guideKey, 1);
            PlayerPrefs.Save();
        }

        public void Acknowledge(OnboardingResponse state)
        {
            if (state == null) return;
            var changed = false;
            if (state.IsFinal && PlayerPrefs.HasKey(_resultKey))
            {
                PlayerPrefs.DeleteKey(_resultKey);
                changed = true;
            }
            if (state.GuideSeen && GuidePending)
            {
                PlayerPrefs.DeleteKey(_guideKey);
                changed = true;
            }
            if (changed) PlayerPrefs.Save();
        }

        // Capture the token once. An account change must not replay old writes against the new account.
        public async Task<OnboardingResponse> SyncAsync(GuestAuthClient client, CancellationToken cancellation)
        {
            if (!IsCurrent) return null;
            var token = AccountSessionState.SessionToken;
            var result = PendingResult;
            OnboardingResponse state = null;
            if (result == "Completed" || result == "Skipped")
            {
                state = await client.OnboardingAsync(token, result, cancellation);
                Acknowledge(state);
            }
            if (GuidePending || state == null)
            {
                state = await client.OnboardingAsync(token, GuidePending ? "GuideSeen" : "Read", cancellation);
                Acknowledge(state);
            }
            return IsCurrent && token == AccountSessionState.SessionToken ? state : null;
        }
    }
}
