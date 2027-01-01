using System.Globalization;

namespace Project333.PvpServer.Observability;

public sealed record AnomalyObservationSettings(
    bool Enabled,
    string LogDirectory,
    int RetentionDays,
    int WindowSeconds,
    int FlushIntervalSeconds,
    int MaxTrackedAccounts,
    int MaxTrackedPairs,
    int MaxEventsPerMinute,
    int AutomationMinSamples,
    int AutomationMinSpanSeconds,
    double AutomationMaxCv,
    int CollusionWindowHours,
    int CollusionMinPairMatches,
    double CollusionMinWinRatio,
    int CollusionSmallPoolAccounts,
    int BattleRejectionSummaryThreshold,
    int ReconnectGraceWindowSeconds,
    string? HashSalt = null)
{
    public const int DefaultRetentionDays = 30;
    public const int DefaultWindowSeconds = 300;
    public const int DefaultFlushIntervalSeconds = 60;
    public const int DefaultMaxTrackedAccounts = 2048;
    public const int DefaultMaxTrackedPairs = 2048;
    public const int DefaultMaxEventsPerMinute = 120;
    public const int DefaultAutomationMinSamples = 30;
    public const int DefaultAutomationMinSpanSeconds = 180;
    public const double DefaultAutomationMaxCv = 0.15;
    public const int DefaultCollusionWindowHours = 24;
    public const int DefaultCollusionMinPairMatches = 6;
    public const double DefaultCollusionMinWinRatio = 0.85;
    public const int DefaultCollusionSmallPoolAccounts = 10;
    public const int DefaultBattleRejectionSummaryThreshold = 5;
    public const int DefaultReconnectGraceWindowSeconds = 5;

    public static AnomalyObservationSettings FromConfiguration(
        IConfiguration configuration,
        string? defaultAuditLogDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var enabled = ResolveBool(configuration, "PROJECT333_ANOMALY_OBSERVATION_ENABLED", defaultValue: true);
        var logDirectory = ResolveLogDirectory(configuration, defaultAuditLogDirectory);
        var retentionDays = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_RETENTION_DAYS", DefaultRetentionDays, 1, 365);
        var windowSeconds = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_WINDOW_SECONDS", DefaultWindowSeconds, 10, 3600);
        var flushIntervalSeconds = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_FLUSH_INTERVAL_SECONDS", DefaultFlushIntervalSeconds, 5, 3600);
        var maxTrackedAccounts = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_MAX_TRACKED_ACCOUNTS", DefaultMaxTrackedAccounts, 16, 50000);
        var maxTrackedPairs = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_MAX_TRACKED_PAIRS", DefaultMaxTrackedPairs, 16, 50000);
        var maxEventsPerMinute = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_MAX_EVENTS_PER_MINUTE", DefaultMaxEventsPerMinute, 1, 10000);
        var automationMinSamples = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_AUTOMATION_MIN_SAMPLES", DefaultAutomationMinSamples, 5, 500);
        var automationMinSpanSeconds = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_AUTOMATION_MIN_SPAN_SECONDS", DefaultAutomationMinSpanSeconds, 10, 7200);
        var automationMaxCv = ResolveBoundedDouble(configuration, "PROJECT333_ANOMALY_AUTOMATION_MAX_CV", DefaultAutomationMaxCv, 0.01, 1.0);
        var collusionWindowHours = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_COLLUSION_WINDOW_HOURS", DefaultCollusionWindowHours, 1, 168);
        var collusionMinPairMatches = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_COLLUSION_MIN_PAIR_MATCHES", DefaultCollusionMinPairMatches, 2, 100);
        var collusionMinWinRatio = ResolveBoundedDouble(configuration, "PROJECT333_ANOMALY_COLLUSION_MIN_WIN_RATIO", DefaultCollusionMinWinRatio, 0.55, 1.0);
        var collusionSmallPoolAccounts = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_COLLUSION_SMALL_POOL_ACCOUNTS", DefaultCollusionSmallPoolAccounts, 2, 1000);
        var battleRejectThreshold = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_BATTLE_REJECT_THRESHOLD", DefaultBattleRejectionSummaryThreshold, 1, 1000);
        var reconnectGraceSeconds = ResolveBoundedInt(configuration, "PROJECT333_ANOMALY_RECONNECT_WINDOW_SECONDS", DefaultReconnectGraceWindowSeconds, 1, 60);
        var hashSalt = ReadValue(configuration, "PROJECT333_ANOMALY_HASH_SALT");

        return new AnomalyObservationSettings(
            enabled,
            logDirectory,
            retentionDays,
            windowSeconds,
            flushIntervalSeconds,
            maxTrackedAccounts,
            maxTrackedPairs,
            maxEventsPerMinute,
            automationMinSamples,
            automationMinSpanSeconds,
            automationMaxCv,
            collusionWindowHours,
            collusionMinPairMatches,
            collusionMinWinRatio,
            collusionSmallPoolAccounts,
            battleRejectThreshold,
            reconnectGraceSeconds,
            string.IsNullOrWhiteSpace(hashSalt) ? null : hashSalt);
    }

    private static string? ReadValue(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        return string.IsNullOrWhiteSpace(value) ? Environment.GetEnvironmentVariable(key) : value;
    }

    private static bool ResolveBool(IConfiguration configuration, string key, bool defaultValue)
    {
        var raw = ReadValue(configuration, key)?.Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        if (raw is "0" or "false" or "False" or "FALSE" or "off" or "Off" or "OFF" or "no" or "No" or "NO")
        {
            return false;
        }

        if (raw is "1" or "true" or "True" or "TRUE" or "on" or "On" or "ON" or "yes" or "Yes" or "YES")
        {
            return true;
        }

        return defaultValue;
    }

    private static int ResolveBoundedInt(IConfiguration configuration, string key, int defaultValue, int min, int max)
    {
        var raw = ReadValue(configuration, key)?.Trim();
        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            return Math.Clamp(parsed, min, max);
        }

        return defaultValue;
    }

    private static double ResolveBoundedDouble(IConfiguration configuration, string key, double defaultValue, double min, double max)
    {
        var raw = ReadValue(configuration, key)?.Trim();
        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) &&
            !double.IsNaN(parsed) && !double.IsInfinity(parsed))
        {
            return Math.Clamp(parsed, min, max);
        }

        return defaultValue;
    }

    private static string ResolveLogDirectory(IConfiguration configuration, string? defaultAuditLogDirectory)
    {
        var configured = ReadValue(configuration, "PROJECT333_ANOMALY_LOG_DIR");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim();
        }

        if (!string.IsNullOrWhiteSpace(defaultAuditLogDirectory))
        {
            return Path.Combine(defaultAuditLogDirectory, "Anomaly");
        }

        const string projectAnomalyDirectory = @"C:\Project_333\Logs\Server\Audit\Anomaly";
        if (Directory.Exists(@"C:\Project_333"))
        {
            return projectAnomalyDirectory;
        }

        return Path.Combine(AppContext.BaseDirectory, "Logs", "Audit", "Anomaly");
    }
}
