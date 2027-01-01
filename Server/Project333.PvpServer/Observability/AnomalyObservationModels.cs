using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Project333.PvpServer.Observability;

public enum BattleCommandRejectionCategory
{
    StaleTurn,
    ReconnectWindow,
    DuplicateSequence,
    SessionReplaced,
    ProtocolOrIdentity,
    RuleViolation
}

public enum EconomyOperationKind
{
    TicketPurchase,
    StardustPurchase,
    CardPackPurchase,
    CardPackOpen,
    CardCopyPurchase,
    CardUpgrade,
    GiftClaim,
    RunRewardClaim,
    BonusDungeonReward,
    DailyDungeonReward
}

public enum EconomyObservationOutcome
{
    NormalApplied,
    IdempotentReplay,
    Cancelled,
    ExpectedRejection,
    PriceOrStateMismatch,
    BalanceInvariantAnomaly
}

public enum RewardedAdObservationCategory
{
    Granted,
    DuplicateOrRetry,
    DailyLimitOrCooldown,
    ValidationRejected,
    BindingRejected
}

/// <summary>
/// Strictly privacy-filtered observation event written separately from regular AuditLogService entries.
/// Never stores raw tokens, auth headers, ad signatures, raw requests, emails, nicknames, raw IPs,
/// device IDs, or private battle state (opponent hands/traps).
/// </summary>
public sealed record AnomalyObservationEvent(
    int SchemaVersion,
    DateTimeOffset TimeUtc,
    string Category,
    string EventName,
    bool ObservationOnly,
    string? AccountRef,
    string? PeerAccountRef,
    int WindowSeconds,
    IReadOnlyDictionary<string, long>? Counts,
    IReadOnlyDictionary<string, object>? Metrics);

public sealed record AnomalyObservationDiagnostics(
    bool Enabled,
    long EnqueuedEvents,
    long WrittenEvents,
    long WriteFailures,
    long RateLimitedEvents,
    long DroppedEvents,
    long EvictedAccounts,
    long EvictedPairs,
    int TrackedAccounts,
    int TrackedPairs);

public interface IAnomalyLogSink
{
    Task WriteAsync(AnomalyObservationEvent entry, CancellationToken cancellationToken);
}

public sealed class FileAnomalyLogSink : IAnomalyLogSink
{
    private readonly string _logDirectory;
    private readonly int _retentionDays;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private DateTime _lastRetentionCleanupUtcDate = DateTime.MinValue;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public FileAnomalyLogSink(string logDirectory, int retentionDays, TimeProvider? timeProvider = null)
    {
        _logDirectory = logDirectory ?? throw new ArgumentNullException(nameof(logDirectory));
        _retentionDays = retentionDays;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _jsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    public async Task WriteAsync(AnomalyObservationEvent entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Directory.CreateDirectory(_logDirectory);
        var nowUtc = _timeProvider.GetUtcNow();
        var filePath = Path.Combine(_logDirectory, $"anomaly_{nowUtc:yyyyMMdd}.jsonl");
        var line = JsonSerializer.Serialize(entry, _jsonOptions);

        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            CleanupExpiredLogsIfNeeded(nowUtc.UtcDateTime);
            await File.AppendAllTextAsync(
                filePath,
                line + Environment.NewLine,
                Encoding.UTF8,
                cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private void CleanupExpiredLogsIfNeeded(DateTime nowUtc)
    {
        if (_retentionDays <= 0)
        {
            return;
        }

        var today = nowUtc.Date;
        if (_lastRetentionCleanupUtcDate == today)
        {
            return;
        }

        _lastRetentionCleanupUtcDate = today;
        var cutoffUtc = nowUtc.AddDays(-_retentionDays);
        foreach (var filePath in Directory.EnumerateFiles(_logDirectory, "anomaly_*.jsonl", SearchOption.TopDirectoryOnly))
        {
            try
            {
                if (File.GetLastWriteTimeUtc(filePath) < cutoffUtc)
                {
                    File.Delete(filePath);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[anomaly] retention cleanup skipped {Path.GetFileName(filePath)}: {ex.GetType().Name}");
            }
        }
    }
}
