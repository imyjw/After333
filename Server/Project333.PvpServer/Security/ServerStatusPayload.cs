using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Project333.PvpServer.Security;

public sealed record ServerStatusInput(
    bool IsOk,
    DateTimeOffset ServerTimeUtc,
    string AssemblyVersion,
    string EnvironmentName,
    string ListenUrl,
    string PublicUrl,
    ServerDatabaseStatus Database,
    ServerCardDatabaseStatus Cards,
    object? Notice,
    object? Legal,
    ServerDeploymentStatus Deployment,
    bool AuditEnabled,
    string? AuditLogDirectory,
    int AuditRetentionDays,
    bool AnomalyObservationEnabled,
    int AnomalyObservationRetentionDays,
    bool AppIntegrityEnabled,
    string AppIntegrityMode,
    long? AppIntegrityCloudProjectNumber,
    int PvpReconnectGraceSeconds,
    bool VerboseTransportLogsEnabled,
    int MatchmakingAiWaitSeconds,
    int AiChallengeRunLimit,
    int AiChallengeWinResourceGold,
    string RequiredClientVersion,
    string RecommendedClientVersion,
    string CardDefinitionVersion,
    bool VersionEnforcementEnabled,
    bool GoogleAuthConfigured,
    int GoogleAcceptedClientIdCount,
    bool GoogleDesktopCodeExchangeConfigured,
    string RewardedAdProvider,
    bool RewardedAdCallbackConfigured,
    bool RewardedAdAppKeyConfigured,
    string RewardedAdPlacementName,
    int RewardedAdTicketCount,
    int RewardedAdDailyLimit,
    int RewardedAdCooldownSeconds,
    Project333RateLimitSettings RateLimits);

public static class ServerStatusPayloadBuilder
{
    public static object Build(ServerStatusInput input, bool includeLocalDiagnostics)
    {
        ArgumentNullException.ThrowIfNull(input);

        return new
        {
            Name = "33OR3 PvP Server",
            Status = input.IsOk ? "Ok" : "Degraded",
            ServerTimeUtc = input.ServerTimeUtc.ToString("O"),
            Version = includeLocalDiagnostics ? input.AssemblyVersion : null,
            Environment = includeLocalDiagnostics ? input.EnvironmentName : null,
            ListenUrl = includeLocalDiagnostics ? input.ListenUrl : null,
            PublicUrl = input.PublicUrl,
            Endpoints = includeLocalDiagnostics
                ? new
                {
                    Health = "/health",
                    ServerStatus = "/server/status",
                    BattleWebSocket = "/battle",
                    Sessions = "/sessions",
                    DatabaseHealth = "/health/db",
                    GameIdRegister = "/auth/register",
                    GameIdLogin = "/auth/login",
                    RefreshLogin = "/auth/refresh",
                    Logout = "/auth/logout",
                    GoogleDesktopTokenExchange = "/auth/google/desktop-token",
                    GoogleLogin = "/auth/google",
                    RewardedAdAttempt = "/ads/rewarded-ticket/attempt",
                    LevelPlayRewardCallback = "/ads/levelplay/rewarded-callback"
                }
                : null,
            Database = new
            {
                input.Database.Status,
                input.Database.Configured,
                input.Database.Reachable,
                AppliedMigrationCount = includeLocalDiagnostics ? (int?)input.Database.AppliedMigrationCount : null,
                LatestMigration = includeLocalDiagnostics ? input.Database.LatestMigration : null,
                Message = includeLocalDiagnostics ? input.Database.Message : null
            },
            Cards = new
            {
                input.Cards.Status,
                SchemaVersion = includeLocalDiagnostics ? (int?)input.Cards.SchemaVersion : null,
                input.Cards.CardCount,
                Message = includeLocalDiagnostics ? input.Cards.Message : null
            },
            input.Notice,
            input.Legal,
            Deployment = new
            {
                input.Deployment.Status,
                Mode = includeLocalDiagnostics ? input.Deployment.Mode : null,
                input.Deployment.Ready,
                Warnings = includeLocalDiagnostics ? input.Deployment.Warnings : null,
                Message = includeLocalDiagnostics ? input.Deployment.Message : null
            },
            Audit = includeLocalDiagnostics
                ? new
                {
                    Enabled = input.AuditEnabled,
                    LogDirectory = input.AuditLogDirectory,
                    RetentionDays = input.AuditRetentionDays
                }
                : null,
            AnomalyObservation = includeLocalDiagnostics
                ? new
                {
                    Enabled = input.AnomalyObservationEnabled,
                    RetentionDays = input.AnomalyObservationRetentionDays,
                    Mode = "observe_only"
                }
                : null,
            AppIntegrity = new
            {
                Enabled = input.AppIntegrityEnabled,
                Mode = input.AppIntegrityMode,
                Provider = "google_play_integrity_standard",
                CloudProjectNumber = input.AppIntegrityEnabled && input.AppIntegrityCloudProjectNumber.HasValue
                    ? input.AppIntegrityCloudProjectNumber.Value.ToString(CultureInfo.InvariantCulture)
                    : null
            },
            PvP = new
            {
                ReconnectGraceSeconds = input.PvpReconnectGraceSeconds,
                StartupRecoveryEnabled = includeLocalDiagnostics ? (bool?)false : null,
                InterruptedBattlePolicy = "cancel_without_result",
                VerboseTransportLogsEnabled = includeLocalDiagnostics ? (bool?)input.VerboseTransportLogsEnabled : null
            },
            BattleModes = new
            {
                input.MatchmakingAiWaitSeconds,
                input.AiChallengeRunLimit,
                input.AiChallengeWinResourceGold,
                AiChallengeAttemptScope = "run",
                AiChallengeRefundOnServerCancellation = true
            },
            ClientCompatibility = new
            {
                input.RequiredClientVersion,
                input.RecommendedClientVersion,
                input.CardDefinitionVersion,
                input.VersionEnforcementEnabled
            },
            Authentication = new
            {
                Google = new
                {
                    Configured = input.GoogleAuthConfigured,
                    AcceptedClientIdCount = includeLocalDiagnostics ? (int?)input.GoogleAcceptedClientIdCount : null,
                    DesktopCodeExchangeConfigured = input.GoogleDesktopCodeExchangeConfigured
                }
            },
            RewardedAds = new
            {
                Provider = input.RewardedAdProvider,
                CallbackConfigured = input.RewardedAdCallbackConfigured,
                AppKeyConfigured = input.RewardedAdAppKeyConfigured,
                PlacementName = input.RewardedAdPlacementName,
                RewardTicketCount = input.RewardedAdTicketCount,
                DailyLimit = input.RewardedAdDailyLimit,
                CooldownSeconds = input.RewardedAdCooldownSeconds
            },
            RateLimits = new
            {
                input.RateLimits.Enabled,
                WindowSeconds = includeLocalDiagnostics ? (int?)input.RateLimits.WindowSeconds : null,
                AuthPermitLimit = includeLocalDiagnostics ? (int?)input.RateLimits.AuthPermitLimit : null,
                AccountApiPermitLimit = includeLocalDiagnostics ? (int?)input.RateLimits.AccountApiPermitLimit : null,
                BattleConnectPermitLimit = includeLocalDiagnostics ? (int?)input.RateLimits.BattleConnectPermitLimit : null,
                PartitionKey = includeLocalDiagnostics ? "client_ip_and_verified_account" : null
            }
        };
    }

    public static string SerializeToJson(ServerStatusInput input, bool includeLocalDiagnostics)
    {
        var options = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false
        };
        return JsonSerializer.Serialize(Build(input, includeLocalDiagnostics), options);
    }
}
