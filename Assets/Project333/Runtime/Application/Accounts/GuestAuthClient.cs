using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Project333.Runtime.Application.Accounts
{
    public sealed partial class GuestAuthClient
    {
        private readonly string _baseUrl;

        public GuestAuthClient(string baseUrl)
        {
            _baseUrl = string.IsNullOrWhiteSpace(baseUrl)
                ? "http://127.0.0.1:7333"
                : baseUrl.TrimEnd('/');
        }
        public Task<GoogleAuthResponse> AuthenticateGoogleAsync(
            string idToken,
            string clientVersion,
            CancellationToken cancellationToken) =>
            AuthenticateGoogleAsync(idToken, clientVersion, null, cancellationToken);

        // consent: the login gate's terms/privacy/age agreement, stored by the server in the
        // same sign-in transaction (2026-12-09). Null when signing in without the gate.
        public async Task<GoogleAuthResponse> AuthenticateGoogleAsync(
            string idToken,
            string clientVersion,
            ConsentRequestDto consent,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(idToken))
            {
                throw new InvalidOperationException("Google ID token is missing.");
            }

            var request = new GoogleAuthRequest
            {
                IdToken = idToken,
                ClientVersion = clientVersion,
                consent = consent
            };
            var response = await PostJsonAsync<GoogleAuthRequest, GoogleAuthResponse>(
                "/auth/google",
                request,
                cancellationToken);
            if (response == null || string.IsNullOrWhiteSpace(response.ResolvedSessionToken))
            {
                throw new InvalidOperationException("Google auth response did not include a session token.");
            }

            return response;
        }

        public async Task<string> ExchangeGoogleDesktopCodeAsync(
            string clientId,
            string authorizationCode,
            string redirectUri,
            string codeVerifier,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(clientId) ||
                string.IsNullOrWhiteSpace(authorizationCode) ||
                string.IsNullOrWhiteSpace(redirectUri) ||
                string.IsNullOrWhiteSpace(codeVerifier))
            {
                throw new InvalidOperationException("Google desktop authorization data is incomplete.");
            }

            var request = new GoogleDesktopCodeExchangeRequest
            {
                ClientId = clientId,
                AuthorizationCode = authorizationCode,
                RedirectUri = redirectUri,
                CodeVerifier = codeVerifier
            };
            var response = await PostJsonAsync<GoogleDesktopCodeExchangeRequest, GoogleDesktopCodeExchangeResponse>(
                "/auth/google/desktop-token",
                request,
                cancellationToken);
            if (response == null || string.IsNullOrWhiteSpace(response.ResolvedIdToken))
            {
                throw new InvalidOperationException("After333 server did not return a Google ID token.");
            }

            return response.ResolvedIdToken;
        }

        public async Task<RefreshAuthResponse> RefreshSessionAsync(
            string refreshToken,
            string clientVersion,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new InvalidOperationException("Server refresh token is missing.");
            }

            var request = new RefreshAuthRequest
            {
                RefreshToken = refreshToken,
                ClientVersion = clientVersion
            };
            var response = await PostJsonAsync<RefreshAuthRequest, RefreshAuthResponse>(
                "/auth/refresh",
                request,
                cancellationToken);
            if (response == null ||
                string.IsNullOrWhiteSpace(response.ResolvedSessionToken) ||
                string.IsNullOrWhiteSpace(response.ResolvedRefreshToken))
            {
                throw new InvalidOperationException("Refresh response did not include a complete token pair.");
            }

            return response;
        }

        public async Task<LogoutAuthResponse> LogoutAsync(
            string sessionToken,
            string refreshToken,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken) && string.IsNullOrWhiteSpace(refreshToken))
            {
                return new LogoutAuthResponse { LoggedOut = true };
            }

            var request = new LogoutAuthRequest
            {
                RefreshToken = refreshToken
            };
            return await PostJsonAsync<LogoutAuthRequest, LogoutAuthResponse>(
                "/auth/logout",
                request,
                sessionToken,
                cancellationToken);
        }

        public async Task<ConsentStatusResponse> GetConsentStatusAsync(
            string sessionToken,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new InvalidOperationException("Server session token is missing.");
            }

            return await GetJsonAsync<ConsentStatusResponse>("/account/consent", sessionToken, cancellationToken);
        }

        public async Task<ConsentStatusResponse> RecordConsentAsync(
            string sessionToken,
            ConsentRequestDto consent,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new InvalidOperationException("Server session token is missing.");
            }

            return await PostJsonAsync<ConsentRequestDto, ConsentStatusResponse>(
                "/account/consent",
                consent,
                sessionToken,
                cancellationToken);
        }

        // 2026-12-10 (CC-20261210-01): nickname and permanent player code.
        public async Task<AccountProfileResponse> GetAccountProfileAsync(
            string sessionToken,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new InvalidOperationException("Server session token is missing.");
            }

            return await GetJsonAsync<AccountProfileResponse>("/account/profile", sessionToken, cancellationToken);
        }

        public async Task<AccountProfileResponse> SetNicknameAsync(
            string sessionToken,
            string nickname,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new InvalidOperationException("Server session token is missing.");
            }

            return await PostJsonAsync<NicknameRequestDto, AccountProfileResponse>(
                "/account/nickname",
                new NicknameRequestDto { nickname = nickname },
                sessionToken,
                cancellationToken);
        }

        // Deletes the signed-in account at once (user decision 2026-12-09). Not reversible.
        public async Task<AccountDeletionResponse> DeleteAccountAsync(
            string sessionToken,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new InvalidOperationException("Server session token is missing.");
            }

            return await PostJsonAsync<AccountDeletionRequestDto, AccountDeletionResponse>(
                "/account/delete",
                new AccountDeletionRequestDto { confirmation = AccountDeletionRequestDto.ConfirmationWord },
                sessionToken,
                cancellationToken);
        }

        public async Task<MeResponse> GetMeAsync(
            string sessionToken,
            CancellationToken cancellationToken,
            bool includeShop = false)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new InvalidOperationException("Server session token is missing.");
            }

            return await GetJsonAsync<MeResponse>(
                includeShop ? "/me?shop=1" : "/me",
                sessionToken,
                cancellationToken);
        }

        public async Task CheckSessionStatusAsync(string sessionToken, CancellationToken cancellationToken)
        {
            await GetJsonAsync<SessionStatusResponse>("/auth/session-status", sessionToken, cancellationToken);
        }

        [Serializable]
        private sealed class SessionStatusResponse { public string Status; public string status; }

        public async Task<ServerStatusResponse> GetServerStatusAsync(CancellationToken cancellationToken)
        {
            return await GetPublicJsonAsync<ServerStatusResponse>(
                "/server/status",
                cancellationToken);
        }

        public async Task<PvpReconnectStatusResponse> GetPvpReconnectStatusAsync(
            string sessionToken,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new InvalidOperationException("Server session token is missing.");
            }

            return await GetJsonAsync<PvpReconnectStatusResponse>(
                "/pvp/reconnect-status",
                sessionToken,
                cancellationToken);
        }

        public async Task<PvpReconnectStatusResponse> GetBattleReconnectStatusAsync(
            string sessionToken,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new InvalidOperationException("Server session token is missing.");
            }

            return await GetJsonAsync<PvpReconnectStatusResponse>(
                "/battle/reconnect-status",
                sessionToken,
                cancellationToken);
        }

        private async Task<TResponse> GetPublicJsonAsync<TResponse>(
            string path,
            CancellationToken cancellationToken)
        {
            using var webRequest = new UnityWebRequest($"{_baseUrl}{path}", UnityWebRequest.kHttpVerbGET)
            {
                downloadHandler = new DownloadHandlerBuffer()
            };
            webRequest.SetRequestHeader("Accept", "application/json");

            await SendAsync(webRequest, cancellationToken);
            return DeserializeResponse<TResponse>(webRequest);
        }

        private async Task<TResponse> GetJsonAsync<TResponse>(
            string path,
            string sessionToken,
            CancellationToken cancellationToken)
        {
            using var webRequest = new UnityWebRequest($"{_baseUrl}{path}", UnityWebRequest.kHttpVerbGET)
            {
                downloadHandler = new DownloadHandlerBuffer()
            };
            webRequest.SetRequestHeader("Accept", "application/json");
            webRequest.SetRequestHeader("Authorization", $"Bearer {sessionToken}");

            await SendAsync(webRequest, cancellationToken);
            return DeserializeResponse<TResponse>(webRequest);
        }

        private async Task<TResponse> PostJsonAsync<TRequest, TResponse>(
            string path,
            TRequest request,
            CancellationToken cancellationToken)
        {
            return await PostJsonAsync<TRequest, TResponse>(
                path,
                request,
                sessionToken: null,
                cancellationToken);
        }

        private async Task<TResponse> PostJsonAsync<TRequest, TResponse>(
            string path,
            TRequest request,
            string sessionToken,
            CancellationToken cancellationToken)
        {
            var json = JsonUtility.ToJson(request);
            var bodyRaw = Encoding.UTF8.GetBytes(json);
            using var webRequest = new UnityWebRequest($"{_baseUrl}{path}", UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(bodyRaw),
                downloadHandler = new DownloadHandlerBuffer()
            };
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.SetRequestHeader("Accept", "application/json");
            if (!string.IsNullOrWhiteSpace(sessionToken))
            {
                webRequest.SetRequestHeader("Authorization", $"Bearer {sessionToken}");
            }

            await SendAsync(webRequest, cancellationToken);
            return DeserializeResponse<TResponse>(webRequest);
        }

        private static async Task SendAsync(UnityWebRequest webRequest, CancellationToken cancellationToken)
        {
            await AccountHttpTransport.SendAsync(webRequest, cancellationToken);

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                var body = webRequest.downloadHandler?.text;
                throw AccountHttpException.FromRequest(
                    webRequest,
                    string.IsNullOrWhiteSpace(body)
                        ? $"HTTP request failed: {webRequest.responseCode} {webRequest.error}"
                        : $"HTTP request failed: {webRequest.responseCode} {webRequest.error} {body}");
            }
        }

        private static TResponse DeserializeResponse<TResponse>(UnityWebRequest webRequest)
        {
            var json = webRequest.downloadHandler?.text;
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidOperationException("Server returned an empty response.");
            }

            var response = JsonUtility.FromJson<TResponse>(json);
            if (response == null)
            {
                throw new InvalidOperationException("Failed to parse server response.");
            }

            return response;
        }
    }

    [Serializable]
    public sealed class GoogleAuthRequest
    {
        public string idToken;
        public string clientVersion;
        public ConsentRequestDto consent;

        public string IdToken
        {
            get => idToken;
            set => idToken = value;
        }

        public string ClientVersion
        {
            get => clientVersion;
            set => clientVersion = value;
        }
    }

    [Serializable]
    public sealed class GoogleDesktopCodeExchangeRequest
    {
        public string clientId;
        public string authorizationCode;
        public string redirectUri;
        public string codeVerifier;

        public string ClientId
        {
            get => clientId;
            set => clientId = value;
        }

        public string AuthorizationCode
        {
            get => authorizationCode;
            set => authorizationCode = value;
        }

        public string RedirectUri
        {
            get => redirectUri;
            set => redirectUri = value;
        }

        public string CodeVerifier
        {
            get => codeVerifier;
            set => codeVerifier = value;
        }
    }

    [Serializable]
    public sealed class GoogleDesktopCodeExchangeResponse
    {
        public string IdToken;
        public string idToken;

        public string ResolvedIdToken => string.IsNullOrWhiteSpace(IdToken) ? idToken : IdToken;
    }

    [Serializable]
    public sealed class RefreshAuthRequest
    {
        public string refreshToken;
        public string clientVersion;

        public string RefreshToken
        {
            get => refreshToken;
            set => refreshToken = value;
        }

        public string ClientVersion
        {
            get => clientVersion;
            set => clientVersion = value;
        }
    }

    [Serializable]
    public sealed class LogoutAuthRequest
    {
        public string refreshToken;

        public string RefreshToken
        {
            get => refreshToken;
            set => refreshToken = value;
        }
    }

    [Serializable]
    public sealed class GoogleAuthResponse
    {
        public string SessionToken;
        public string RefreshToken;
        public AuthAccountDto Account;
        public WalletDto Wallet;

        public string sessionToken;
        public string refreshToken;
        public AuthAccountDto account;
        public WalletDto wallet;

        public string ResolvedSessionToken => string.IsNullOrWhiteSpace(SessionToken) ? sessionToken : SessionToken;
        public string ResolvedRefreshToken => string.IsNullOrWhiteSpace(RefreshToken) ? refreshToken : RefreshToken;
        public AuthAccountDto ResolvedAccount => Account ?? account;
        public WalletDto ResolvedWallet => Wallet ?? wallet;
    }

    [Serializable]
    public sealed class RefreshAuthResponse
    {
        public string SessionToken;
        public string RefreshToken;
        public AuthAccountDto Account;
        public WalletDto Wallet;

        public string sessionToken;
        public string refreshToken;
        public AuthAccountDto account;
        public WalletDto wallet;

        public string ResolvedSessionToken => string.IsNullOrWhiteSpace(SessionToken) ? sessionToken : SessionToken;
        public string ResolvedRefreshToken => string.IsNullOrWhiteSpace(RefreshToken) ? refreshToken : RefreshToken;
        public AuthAccountDto ResolvedAccount => Account ?? account;
        public WalletDto ResolvedWallet => Wallet ?? wallet;
    }

    [Serializable]
    public sealed class LogoutAuthResponse
    {
        public bool LoggedOut;
        public bool loggedOut;

        public bool ResolvedLoggedOut => LoggedOut || loggedOut;
    }

    [Serializable]
    public sealed class PvpReconnectStatusResponse
    {
        public bool HasReconnectableBattle;
        public string MatchId;
        public string SeatId;
        public string OnlineSeatId;
        public int RemainingSeconds;
        public string ReconnectDeadlineUtc;
        public string BattleMode;
        public string GameMode;
        public string AiChallengeAttemptId;

        public bool hasReconnectableBattle;
        public string matchId;
        public string seatId;
        public string onlineSeatId;
        public int remainingSeconds;
        public string reconnectDeadlineUtc;
        public string battleMode;
        public string gameMode;
        public string aiChallengeAttemptId;

        public bool ResolvedHasReconnectableBattle => HasReconnectableBattle || hasReconnectableBattle;
        public string ResolvedBattleMode => string.IsNullOrWhiteSpace(BattleMode)
            ? (string.IsNullOrWhiteSpace(battleMode) ? "pvp" : battleMode)
            : BattleMode;
        public string ResolvedGameMode => string.IsNullOrWhiteSpace(GameMode)
            ? (string.IsNullOrWhiteSpace(gameMode) ? "run" : gameMode) : GameMode;
        public string ResolvedAiChallengeAttemptId => string.IsNullOrWhiteSpace(AiChallengeAttemptId)
            ? aiChallengeAttemptId : AiChallengeAttemptId;
        public bool ResolvedIsAiChallenge => string.Equals(ResolvedGameMode, "ai_challenge", StringComparison.OrdinalIgnoreCase);
        public bool ResolvedIsServerAiBattle => string.Equals(ResolvedBattleMode, "pve", StringComparison.OrdinalIgnoreCase);
        public string ResolvedMatchId => string.IsNullOrWhiteSpace(MatchId) ? matchId : MatchId;
        public string ResolvedSeatId => string.IsNullOrWhiteSpace(SeatId) ? seatId : SeatId;
        public string ResolvedOnlineSeatId => string.IsNullOrWhiteSpace(OnlineSeatId) ? onlineSeatId : OnlineSeatId;
        public int ResolvedRemainingSeconds => RemainingSeconds != 0 ? RemainingSeconds : remainingSeconds;
        public string ResolvedReconnectDeadlineUtc => string.IsNullOrWhiteSpace(ReconnectDeadlineUtc)
            ? reconnectDeadlineUtc
            : ReconnectDeadlineUtc;
    }

    [Serializable]
    public sealed class ServerStatusResponse
    {
        public string Name;
        public string Status;
        public string ServerTimeUtc;
        public string Version;
        public string Environment;
        public string ListenUrl;
        public string PublicUrl;
        public ServerDatabaseStatusDto Database;
        public ServerCardDatabaseStatusDto Cards;
        public ServerDeploymentStatusDto Deployment;
        public ServerPvpStatusDto PvP;
        public ServerClientCompatibilityDto ClientCompatibility;
        public ServerAuthenticationStatusDto Authentication;
        public ServerAppIntegrityStatusDto AppIntegrity;
        public ServerNoticeDto Notice;
        public ServerLegalDto Legal;

        public string name;
        public string status;
        public string serverTimeUtc;
        public string version;
        public string environment;
        public string listenUrl;
        public string publicUrl;
        public ServerDatabaseStatusDto database;
        public ServerCardDatabaseStatusDto cards;
        public ServerDeploymentStatusDto deployment;
        public ServerPvpStatusDto pvp;
        public ServerClientCompatibilityDto clientCompatibility;
        public ServerAuthenticationStatusDto authentication;
        public ServerAppIntegrityStatusDto appIntegrity;
        public ServerNoticeDto notice;
        public ServerLegalDto legal;

        public string ResolvedStatus => string.IsNullOrWhiteSpace(Status) ? status : Status;
        public string ResolvedPublicUrl => string.IsNullOrWhiteSpace(PublicUrl) ? publicUrl : PublicUrl;
        public ServerDatabaseStatusDto ResolvedDatabase => Database ?? database;
        public ServerCardDatabaseStatusDto ResolvedCards => Cards ?? cards;
        public ServerDeploymentStatusDto ResolvedDeployment => Deployment ?? deployment;
        public ServerPvpStatusDto ResolvedPvP => PvP ?? pvp;
        public ServerClientCompatibilityDto ResolvedClientCompatibility => ClientCompatibility ?? clientCompatibility;
        public ServerAuthenticationStatusDto ResolvedAuthentication => Authentication ?? authentication;
        public ServerAppIntegrityStatusDto ResolvedAppIntegrity =>
            (AppIntegrity != null && (AppIntegrity.ResolvedEnabled || !string.IsNullOrWhiteSpace(AppIntegrity.ResolvedProvider)))
                ? AppIntegrity
                : (appIntegrity != null && (appIntegrity.ResolvedEnabled || !string.IsNullOrWhiteSpace(appIntegrity.ResolvedProvider))
                    ? appIntegrity
                    : null);
        // JsonUtility materializes an empty object for an absent field: check the message.
        public ServerLegalDto ResolvedLegal =>
            !string.IsNullOrWhiteSpace(Legal?.ResolvedTermsVersion) ? Legal :
            !string.IsNullOrWhiteSpace(legal?.ResolvedTermsVersion) ? legal : null;
        public ServerNoticeDto ResolvedNotice =>
            !string.IsNullOrWhiteSpace(Notice?.ResolvedMessage) ? Notice :
            !string.IsNullOrWhiteSpace(notice?.ResolvedMessage) ? notice : null;
    }

    // Terms / privacy versions and public page addresses from /server/status (2026-12-09).
    [Serializable]
    public sealed class ServerLegalDto
    {
        public string TermsVersion;
        public string PrivacyVersion;
        public string TermsUrl;
        public string PrivacyUrl;
        public string AccountDeletionUrl;

        public string termsVersion;
        public string privacyVersion;
        public string termsUrl;
        public string privacyUrl;
        public string accountDeletionUrl;

        public string ResolvedTermsVersion => string.IsNullOrWhiteSpace(TermsVersion) ? termsVersion : TermsVersion;
        public string ResolvedPrivacyVersion => string.IsNullOrWhiteSpace(PrivacyVersion) ? privacyVersion : PrivacyVersion;
        public string ResolvedTermsUrl => string.IsNullOrWhiteSpace(TermsUrl) ? termsUrl : TermsUrl;
        public string ResolvedPrivacyUrl => string.IsNullOrWhiteSpace(PrivacyUrl) ? privacyUrl : PrivacyUrl;
        public string ResolvedAccountDeletionUrl =>
            string.IsNullOrWhiteSpace(AccountDeletionUrl) ? accountDeletionUrl : AccountDeletionUrl;
    }

    [Serializable]
    public sealed class ConsentRequestDto
    {
        public string termsVersion;
        public string privacyVersion;
        public bool ageConfirmed;
        public string clientVersion;
    }

    [Serializable]
    public sealed class ConsentStatusResponse
    {
        public string RequiredTermsVersion;
        public string RequiredPrivacyVersion;
        public string AcceptedTermsVersion;
        public string AcceptedPrivacyVersion;
        public bool AgeConfirmed;
        public string AgreedAtUtc;
        public bool IsCurrent;
        public string TermsUrl;
        public string PrivacyUrl;
        public string AccountDeletionUrl;

        public string requiredTermsVersion;
        public string requiredPrivacyVersion;
        public string acceptedTermsVersion;
        public string acceptedPrivacyVersion;
        public bool ageConfirmed;
        public string agreedAtUtc;
        public bool isCurrent;

        public bool ResolvedIsCurrent => IsCurrent || isCurrent;
        public string ResolvedRequiredTermsVersion =>
            string.IsNullOrWhiteSpace(RequiredTermsVersion) ? requiredTermsVersion : RequiredTermsVersion;
        public string ResolvedRequiredPrivacyVersion =>
            string.IsNullOrWhiteSpace(RequiredPrivacyVersion) ? requiredPrivacyVersion : RequiredPrivacyVersion;
    }

    [Serializable]
    public sealed class NicknameRequestDto
    {
        public string nickname;
    }

    [Serializable]
    public sealed class AccountProfileResponse
    {
        public string Nickname;
        public bool NicknameRequired;
        public string PlayerCode;
        public string NicknameChangeAvailableAtUtc;
        public int NicknameChangeCooldownDays;
        public bool NicknameEnforced;

        public string nickname;
        public bool nicknameRequired;
        public string playerCode;
        public string nicknameChangeAvailableAtUtc;
        public int nicknameChangeCooldownDays;

        public string ResolvedNickname => string.IsNullOrWhiteSpace(Nickname) ? nickname ?? string.Empty : Nickname;
        public bool ResolvedNicknameRequired => NicknameRequired || nicknameRequired;
        public string ResolvedPlayerCode => string.IsNullOrWhiteSpace(PlayerCode) ? playerCode ?? string.Empty : PlayerCode;
        public string ResolvedNicknameChangeAvailableAtUtc =>
            string.IsNullOrWhiteSpace(NicknameChangeAvailableAtUtc)
                ? nicknameChangeAvailableAtUtc ?? string.Empty
                : NicknameChangeAvailableAtUtc;
    }

    [Serializable]
    public sealed class AccountDeletionRequestDto
    {
        public const string ConfirmationWord = "DELETE";
        public string confirmation;
    }

    [Serializable]
    public sealed class AccountDeletionResponse
    {
        public bool Deleted;
        public bool deleted;

        public bool ResolvedDeleted => Deleted || deleted;
    }

    // Operator notice from /server/status (2026-12-08). Plain text only.
    [Serializable]
    public sealed class ServerNoticeDto
    {
        public string Message;
        public string EndsAtUtc;

        public string message;
        public string endsAtUtc;

        public string ResolvedMessage => string.IsNullOrWhiteSpace(Message) ? message : Message;
        public string ResolvedEndsAtUtc => string.IsNullOrWhiteSpace(EndsAtUtc) ? endsAtUtc : EndsAtUtc;
    }

    [Serializable]
    public sealed class ServerAppIntegrityStatusDto
    {
        public bool Enabled;
        public string Mode;
        public string Provider;
        public string CloudProjectNumber;

        public bool enabled;
        public string mode;
        public string provider;
        public string cloudProjectNumber;

        public bool ResolvedEnabled => Enabled || enabled;
        public string ResolvedMode => string.IsNullOrWhiteSpace(Mode) ? mode : Mode;
        public string ResolvedProvider => string.IsNullOrWhiteSpace(Provider) ? provider : Provider;
        public string ResolvedCloudProjectNumber => string.IsNullOrWhiteSpace(CloudProjectNumber)
            ? cloudProjectNumber
            : CloudProjectNumber;
    }

    [Serializable]
    public sealed class ServerAuthenticationStatusDto
    {
        public ServerGoogleAuthStatusDto Google;
        public ServerGoogleAuthStatusDto google;

        public ServerGoogleAuthStatusDto ResolvedGoogle => Google ?? google;
    }

    [Serializable]
    public sealed class ServerGoogleAuthStatusDto
    {
        public bool Configured;
        public int AcceptedClientIdCount;
        public bool DesktopCodeExchangeConfigured;

        public bool configured;
        public int acceptedClientIdCount;
        public bool desktopCodeExchangeConfigured;

        public bool ResolvedConfigured => Configured || configured;
        public int ResolvedAcceptedClientIdCount => AcceptedClientIdCount != 0
            ? AcceptedClientIdCount
            : acceptedClientIdCount;
        public bool ResolvedDesktopCodeExchangeConfigured =>
            DesktopCodeExchangeConfigured || desktopCodeExchangeConfigured;
    }

    [Serializable]
    public sealed class ServerDatabaseStatusDto
    {
        public string Status;
        public bool Configured;
        public bool Reachable;
        public int AppliedMigrationCount;
        public string LatestMigration;
        public string Message;

        public string status;
        public bool configured;
        public bool reachable;
        public int appliedMigrationCount;
        public string latestMigration;
        public string message;

        public string ResolvedStatus => string.IsNullOrWhiteSpace(Status) ? status : Status;
        public bool ResolvedConfigured => Configured || configured;
        public bool ResolvedReachable => Reachable || reachable;
        public int ResolvedAppliedMigrationCount => AppliedMigrationCount != 0 ? AppliedMigrationCount : appliedMigrationCount;
    }

    [Serializable]
    public sealed class ServerCardDatabaseStatusDto
    {
        public string Status;
        public int SchemaVersion;
        public int CardCount;
        public string Message;

        public string status;
        public int schemaVersion;
        public int cardCount;
        public string message;

        public string ResolvedStatus => string.IsNullOrWhiteSpace(Status) ? status : Status;
        public int ResolvedSchemaVersion => SchemaVersion != 0 ? SchemaVersion : schemaVersion;
        public int ResolvedCardCount => CardCount != 0 ? CardCount : cardCount;
    }

    [Serializable]
    public sealed class ServerDeploymentStatusDto
    {
        public string Status;
        public string Mode;
        public bool Ready;
        public string[] Warnings;
        public string Message;

        public string status;
        public string mode;
        public bool ready;
        public string[] warnings;
        public string message;

        public string ResolvedStatus => string.IsNullOrWhiteSpace(Status) ? status : Status;
        public string ResolvedMode => string.IsNullOrWhiteSpace(Mode) ? mode : Mode;
        public bool ResolvedReady => Ready || ready;
        public IReadOnlyList<string> ResolvedWarnings => Warnings ?? warnings ?? Array.Empty<string>();
        public string ResolvedMessage => string.IsNullOrWhiteSpace(Message) ? message : Message;
    }

    [Serializable]
    public sealed class ServerPvpStatusDto
    {
        public int ReconnectGraceSeconds;
        public bool StartupRecoveryEnabled;
        public bool VerboseTransportLogsEnabled;

        public int reconnectGraceSeconds;
        public bool startupRecoveryEnabled;
        public bool verboseTransportLogsEnabled;

        public int ResolvedReconnectGraceSeconds => ReconnectGraceSeconds != 0 ? ReconnectGraceSeconds : reconnectGraceSeconds;
        public bool ResolvedStartupRecoveryEnabled => StartupRecoveryEnabled || startupRecoveryEnabled;
        public bool ResolvedVerboseTransportLogsEnabled => VerboseTransportLogsEnabled || verboseTransportLogsEnabled;
    }

    [Serializable]
    public sealed class ServerClientCompatibilityDto
    {
        public string RequiredClientVersion;
        public string RecommendedClientVersion;
        public string CardDefinitionVersion;

        public string requiredClientVersion;
        public string recommendedClientVersion;
        public string cardDefinitionVersion;

        public string ResolvedRequiredClientVersion => string.IsNullOrWhiteSpace(RequiredClientVersion)
            ? requiredClientVersion
            : RequiredClientVersion;
        public string ResolvedRecommendedClientVersion => string.IsNullOrWhiteSpace(RecommendedClientVersion)
            ? recommendedClientVersion
            : RecommendedClientVersion;
        public string ResolvedCardDefinitionVersion => string.IsNullOrWhiteSpace(CardDefinitionVersion)
            ? cardDefinitionVersion
            : CardDefinitionVersion;
    }

    [Serializable]
    public sealed class ShopStatusDto
    {
        public int DailyLimit, RemainingDailyRewards, SecondsUntilReset, MaxPackPurchaseCount;
        public int dailyLimit, remainingDailyRewards, secondsUntilReset, maxPackPurchaseCount;
        public int Limit => DailyLimit > 0 ? DailyLimit : dailyLimit;
        public int Remaining => DailyLimit > 0 ? RemainingDailyRewards : remainingDailyRewards;
        public int ResetSeconds => DailyLimit > 0 ? SecondsUntilReset : secondsUntilReset;
        public int PackLimit => MaxPackPurchaseCount > 0 ? MaxPackPurchaseCount : maxPackPurchaseCount;
    }

    [Serializable]
    public sealed class MeResponse
    {
        public ShopStatusDto ShopStatus, shopStatus;
        public ShopStatusDto ResolvedShopStatus =>
            ShopStatus != null && (ShopStatus.Limit > 0 || ShopStatus.PackLimit > 0) ? ShopStatus : shopStatus;
        public AuthAccountDto Account;
        public WalletDto Wallet;
        public CollectionSummaryDto CollectionSummary;
        public RunSummaryDto ActiveRun;
        public DeckSummaryDto ActiveDeck;
        public string[] ActiveDeckCardIds;
        public string[] ActiveDraftPickCardIds;
        public string[] ActiveDraftOfferCardIds;
        public RunSummaryDto LatestRun;
        public DeckSummaryDto LatestDeck;
        public string[] LatestDeckCardIds;
        public string[] LatestDraftPickCardIds;
        public string[] LatestDraftOfferCardIds;

        public AuthAccountDto account;
        public WalletDto wallet;
        public CollectionSummaryDto collectionSummary;
        public RunSummaryDto activeRun;
        public DeckSummaryDto activeDeck;
        public string[] activeDeckCardIds;
        public string[] activeDraftPickCardIds;
        public string[] activeDraftOfferCardIds;
        public RunSummaryDto latestRun;
        public DeckSummaryDto latestDeck;
        public string[] latestDeckCardIds;
        public string[] latestDraftPickCardIds;
        public string[] latestDraftOfferCardIds;
        // CC-20261213-02: server economy numbers (prices, upgrade costs, rewards) shown by the app.
        public EconomyConfigDto Economy;
        public EconomyConfigDto economy;
        // AG-20261213-02: unopened card packs in user_pack_inventory.
        public PackInventoryItemDto[] PackInventory;
        public PackInventoryItemDto[] packInventory;

        public AuthAccountDto ResolvedAccount => Account ?? account;
        public WalletDto ResolvedWallet => Wallet ?? wallet;
        public CollectionSummaryDto ResolvedCollectionSummary => CollectionSummary ?? collectionSummary;
        public RunSummaryDto ResolvedActiveRun => ActiveRun ?? activeRun;
        public DeckSummaryDto ResolvedActiveDeck => ActiveDeck ?? activeDeck;
        public IReadOnlyList<string> ResolvedActiveDeckCardIds => ActiveDeckCardIds ?? activeDeckCardIds ?? Array.Empty<string>();
        public IReadOnlyList<string> ResolvedActiveDraftPickCardIds => ActiveDraftPickCardIds ?? activeDraftPickCardIds ?? Array.Empty<string>();
        public IReadOnlyList<string> ResolvedActiveDraftOfferCardIds => ActiveDraftOfferCardIds ?? activeDraftOfferCardIds ?? Array.Empty<string>();
        public RunSummaryDto ResolvedLatestRun => LatestRun ?? latestRun;
        public DeckSummaryDto ResolvedLatestDeck => LatestDeck ?? latestDeck;
        public IReadOnlyList<string> ResolvedLatestDeckCardIds => LatestDeckCardIds ?? latestDeckCardIds ?? Array.Empty<string>();
        public IReadOnlyList<string> ResolvedLatestDraftPickCardIds => LatestDraftPickCardIds ?? latestDraftPickCardIds ?? Array.Empty<string>();
        public IReadOnlyList<string> ResolvedLatestDraftOfferCardIds => LatestDraftOfferCardIds ?? latestDraftOfferCardIds ?? Array.Empty<string>();
        public EconomyConfigDto ResolvedEconomy => Economy != null && Economy.ResolvedVersion > 0 ? Economy : economy;
        public IReadOnlyList<PackInventoryItemDto> ResolvedPackInventory =>
            PackInventory != null && PackInventory.Length > 0 ? PackInventory : (packInventory ?? Array.Empty<PackInventoryItemDto>());
    }

    [Serializable]
    public sealed class AuthAccountDto
    {
        public string Id;
        public string DisplayName;
        public string AccountKind;

        public string id;
        public string displayName;
        public string accountKind;

        public string ResolvedId => string.IsNullOrWhiteSpace(Id) ? id : Id;
        public string ResolvedDisplayName => string.IsNullOrWhiteSpace(DisplayName) ? displayName : DisplayName;
        public string ResolvedAccountKind => string.IsNullOrWhiteSpace(AccountKind) ? accountKind : AccountKind;
    }

    [Serializable]
    public sealed class WalletDto
    {
        public long ResourceGold;
        public int Tickets;
        public long Stardust;

        public long resourceGold;
        public int tickets;
        public long stardust;

        public long ResolvedResourceGold => ResourceGold != 0 ? ResourceGold : resourceGold;
        public int ResolvedTickets => Tickets != 0 ? Tickets : tickets;
        public long ResolvedStardust => Stardust != 0 ? Stardust : stardust;
    }

    [Serializable]
    public sealed class CollectionSummaryDto
    {
        public int OwnedCardKinds;
        public OwnedCardDto[] OwnedCards;

        public int ownedCardKinds;
        public OwnedCardDto[] ownedCards;

        public int ResolvedOwnedCardKinds => OwnedCardKinds != 0 ? OwnedCardKinds : ownedCardKinds;
        public IReadOnlyList<OwnedCardDto> ResolvedOwnedCards => OwnedCards ?? ownedCards ?? Array.Empty<OwnedCardDto>();
    }

    [Serializable]
    public sealed class OwnedCardDto
    {
        public string CardId;
        public int CopyCount;
        public int UpgradeLevel;

        public string cardId;
        public int copyCount;
        public int upgradeLevel;

        public string ResolvedCardId => string.IsNullOrWhiteSpace(CardId) ? cardId : CardId;
        public int ResolvedCopyCount => CopyCount != 0 ? CopyCount : copyCount;
        public int ResolvedUpgradeLevel => UpgradeLevel != 0 ? UpgradeLevel : upgradeLevel;
    }
}
