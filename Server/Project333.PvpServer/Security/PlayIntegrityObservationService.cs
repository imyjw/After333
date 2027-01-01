using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Project333.PvpServer.Observability;

namespace Project333.PvpServer.Security;

// Stage 4 observe-only server Play Integrity verification for the single bounded action:
// first real run start after login ("runs.start").
// Never blocks login or run start, never mutates currency/tickets/runs, never stores raw tokens.
public sealed class PlayIntegrityObservationService : BackgroundService
{
    public const string RunStartAction = "runs.start";
    private const int MaxFutureSkewSeconds = 60;
    private const int MaxNonceLength = 128;
    private const int MaxTokenLength = 16384;

    private readonly PlayIntegritySettings _settings;
    private readonly IPlayIntegrityTokenVerifier _verifier;
    private readonly AnomalyObservationService _anomalyObserver;
    private readonly TimeProvider _timeProvider;

    public PlayIntegrityObservationService(
        PlayIntegritySettings settings,
        IPlayIntegrityTokenVerifier verifier,
        AnomalyObservationService anomalyObserver,
        TimeProvider? timeProvider = null)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _verifier = verifier ?? throw new ArgumentNullException(nameof(verifier));
        _anomalyObserver = anomalyObserver ?? throw new ArgumentNullException(nameof(anomalyObserver));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public bool IsEnabled => _settings.Enabled;
    public PlayIntegritySettings Settings => _settings;

    public static string ComputeExpectedRequestHash(Guid accountId, string action, string requestNonce)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Action is required.", nameof(action));
        }

        if (string.IsNullOrWhiteSpace(requestNonce))
        {
            throw new ArgumentException("Request nonce is required.", nameof(requestNonce));
        }

        var canonical = $"33or3:play_integrity:v1:{action.Trim().ToLowerInvariant()}:{accountId.ToString("D").ToLowerInvariant()}:{requestNonce.Trim()}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    // Best effort, after commit. Never queue an HTTP context or wait for capacity.
    private readonly Channel<(Guid AccountId, AppIntegrityAttestationDto? Proof)> _pending =
        Channel.CreateBounded<(Guid, AppIntegrityAttestationDto?)>(64);
    private long _dropped;
    public long DroppedObservations => Interlocked.Read(ref _dropped);

    public void ScheduleRunStartObservation(Guid accountId, AppIntegrityAttestationDto? attestation)
    {
        if (!_settings.Enabled) return;
        if (attestation is { IntegrityToken.Length: > MaxTokenLength } or { RequestNonce.Length: > MaxNonceLength }
            or { Platform.Length: > 32 } or { ClientStatus.Length: > 32 } or { ClientErrorCode.Length: > 64 }
            || !_pending.Writer.TryWrite((accountId, attestation)))
            Interlocked.Increment(ref _dropped);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        _settings.Enabled ? Task.WhenAll(ConsumeAsync(stoppingToken), ConsumeAsync(stoppingToken)) : Task.CompletedTask;

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        await foreach (var item in _pending.Reader.ReadAllAsync(stoppingToken))
        {
            if (stoppingToken.IsCancellationRequested) break;
            try
            {
                await ObserveRunStartAsync(item.AccountId, item.Proof, stoppingToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[play-integrity] background observe skipped: {ex.GetType().Name}");
            }
        }
    }

    public async Task<PlayIntegrityObservationResult> ObserveRunStartAsync(
        Guid accountId,
        AppIntegrityAttestationDto? attestation,
        CancellationToken cancellationToken)
    {
        if (!_settings.Enabled)
        {
            return new PlayIntegrityObservationResult("disabled", "disabled", "unknown");
        }

        var platform = NormalizePlatform(attestation?.Platform);
        if (attestation == null)
        {
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult(
                    "legacy_client_unprovided",
                    "unverified",
                    "unknown",
                    ErrorCode: "attestation_missing"));
        }

        var clientStatus = NormalizeClientStatus(attestation.ClientStatus);
        // Never persist arbitrary client text, even if it looks like a valid error code.
        var clientError = attestation.ClientErrorCode switch
        {
            "sdk_not_installed" or "api_not_available" or "network_error" or "play_store_not_found"
            or "play_services_not_found" or "too_many_requests" or "google_server_unavailable"
            or "play_store_version_outdated" or "play_services_version_outdated" or "android_version_unsupported"
            or "cloud_project_number_invalid" or "app_not_installed" or "app_uid_mismatch" or "cannot_bind_to_service"
            or "request_hash_too_long" or "client_transient_error" or "integrity_token_provider_invalid"
            or "native_exception" or "internal_error" or "activity_unavailable" => attestation.ClientErrorCode,
            _ => null
        };

        if (clientStatus == "disabled")
        {
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult("disabled", "disabled", platform, ErrorCode: clientError));
        }

        if (clientStatus == "unsupported" || !string.Equals(platform, "android", StringComparison.Ordinal))
        {
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult(
                    "unsupported_platform",
                    "unsupported",
                    platform,
                    ErrorCode: clientError ?? (platform == "android" ? "device_unsupported" : "non_android")));
        }

        if (clientStatus == "timed_out")
        {
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult("client_timeout", "unverified", platform, ErrorCode: clientError ?? "client_timeout"));
        }

        if (clientStatus == "quota_or_offline")
        {
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult("client_quota_or_offline", "unverified", platform, ErrorCode: clientError ?? "quota_or_offline"));
        }

        if (clientStatus == "unavailable")
        {
            var isSdkMissing = string.Equals(clientError, "sdk_not_installed", StringComparison.Ordinal);
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult(
                    isSdkMissing ? "client_sdk_not_installed" : "client_unavailable",
                    isSdkMissing ? "unsupported" : "unverified",
                    platform,
                    ErrorCode: clientError ?? "client_unavailable"));
        }

        if (clientStatus == "failed")
        {
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult("client_error", "failed", platform, ErrorCode: clientError ?? "client_failed"));
        }

        var nonce = attestation.RequestNonce?.Trim();
        var token = attestation.IntegrityToken?.Trim();
        if (string.IsNullOrWhiteSpace(nonce) || nonce.Length > MaxNonceLength || !IsSafeNonce(nonce))
        {
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult("client_error", "failed", platform, ErrorCode: "invalid_request_nonce"));
        }

        if (string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength)
        {
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult("client_error", "failed", platform, ErrorCode: "missing_or_oversized_token"));
        }

        if (!_verifier.IsConfigured)
        {
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult("server_not_configured", "unverified", platform, ErrorCode: "verifier_not_configured"));
        }

        PlayIntegrityDecodeResult decodeResult;
        using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeoutCts.CancelAfter(_settings.VerifyTimeoutMilliseconds);
            try
            {
                decodeResult = await _verifier.DecodeTokenAsync(_settings.ExpectedPackageName, token, timeoutCts.Token);
            }
            catch (OperationCanceledException)
            {
                decodeResult = new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.Timeout, null, "verify_timeout");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[play-integrity] verifier threw unexpectedly: {ex.GetType().Name}");
                decodeResult = new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.HttpError, null, "verifier_exception");
            }
        }

        if (decodeResult.Status != PlayIntegrityDecodeStatus.Success || decodeResult.Token == null)
        {
            var (outcome, bucket) = decodeResult.Status switch
            {
                PlayIntegrityDecodeStatus.NotConfigured => ("server_not_configured", "unverified"),
                PlayIntegrityDecodeStatus.Timeout => ("server_timeout", "unverified"),
                PlayIntegrityDecodeStatus.QuotaOrUnavailable => ("server_quota_or_unavailable", "unverified"),
                PlayIntegrityDecodeStatus.NetworkError => ("server_network_error", "unverified"),
                PlayIntegrityDecodeStatus.InvalidToken => ("server_invalid_token", "failed"),
                _ => ("server_verify_error", "unverified")
            };
            return RecordAndReturn(
                accountId,
                new PlayIntegrityObservationResult(outcome, bucket, platform, ErrorCode: NormalizeErrorCode(decodeResult.ErrorCode) ?? outcome));
        }

        return RecordAndReturn(accountId, EvaluateDecodedToken(accountId, platform, nonce, decodeResult.Token));
    }

    private PlayIntegrityObservationResult EvaluateDecodedToken(
        Guid accountId,
        string platform,
        string requestNonce,
        PlayIntegrityDecodedToken decoded)
    {
        var appVerdict = NormalizeVerdict(decoded.AppRecognitionVerdict);
        var deviceVerdict = ResolveHighestDeviceVerdict(decoded.DeviceRecognitionVerdicts);
        var licensingVerdict = NormalizeVerdict(decoded.AppLicensingVerdict);

        // 1) Package name binding
        if (!string.Equals(decoded.RequestPackageName, _settings.ExpectedPackageName, StringComparison.Ordinal) ||
            !string.Equals(decoded.AppPackageName, _settings.ExpectedPackageName, StringComparison.Ordinal))
        {
            return new PlayIntegrityObservationResult(
                "package_mismatch",
                "failed",
                platform,
                appVerdict,
                deviceVerdict,
                licensingVerdict,
                "package_name_mismatch");
        }

        // 2) Request hash binding (constant-time comparison against server-recomputed SHA-256)
        var expectedHash = ComputeExpectedRequestHash(accountId, RunStartAction, requestNonce);
        if (!FixedTimeStringEquals(decoded.RequestHash, expectedHash))
        {
            return new PlayIntegrityObservationResult(
                "request_hash_mismatch",
                "failed",
                platform,
                appVerdict,
                deviceVerdict,
                licensingVerdict,
                "request_hash_mismatch");
        }

        // 3) Issuance timestamp freshness
        if (!decoded.TimestampMillis.HasValue)
        {
            return new PlayIntegrityObservationResult(
                "token_expired",
                "failed",
                platform,
                appVerdict,
                deviceVerdict,
                licensingVerdict,
                "timestamp_missing");
        }

        var nowMillis = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
        var ageSeconds = (nowMillis - decoded.TimestampMillis.Value) / 1000.0;
        if (ageSeconds > _settings.MaxTokenAgeSeconds)
        {
            return new PlayIntegrityObservationResult(
                "token_expired",
                "failed",
                platform,
                appVerdict,
                deviceVerdict,
                licensingVerdict,
                "token_too_old");
        }

        if (ageSeconds < -MaxFutureSkewSeconds)
        {
            return new PlayIntegrityObservationResult(
                "token_future_skew",
                "failed",
                platform,
                appVerdict,
                deviceVerdict,
                licensingVerdict,
                "timestamp_in_future");
        }

        // 4) Optional signing certificate digest match (when configured on server)
        if (_settings.AllowedCertificateSha256Digests.Count > 0)
        {
            var matchedCert = decoded.CertificateSha256Digests.Any(cert =>
                _settings.AllowedCertificateSha256Digests.Contains(cert, StringComparer.Ordinal));
            if (!matchedCert)
            {
                return new PlayIntegrityObservationResult(
                    "certificate_mismatch",
                    "failed",
                    platform,
                    appVerdict,
                    deviceVerdict,
                    licensingVerdict,
                    "signing_certificate_mismatch");
            }
        }

        // 5) App & device recognition verdict classification (observe-only: sideloaded APKs stay unverified, never blocked)
        if (string.Equals(appVerdict, "PLAY_RECOGNIZED", StringComparison.Ordinal))
        {
            return new PlayIntegrityObservationResult(
                "verified_recognized",
                "verified",
                platform,
                appVerdict,
                deviceVerdict,
                licensingVerdict);
        }

        if (string.Equals(appVerdict, "UNRECOGNIZED_VERSION", StringComparison.Ordinal))
        {
            return new PlayIntegrityObservationResult(
                "verified_unrecognized_or_sideload",
                "unverified",
                platform,
                appVerdict,
                deviceVerdict,
                licensingVerdict);
        }

        return new PlayIntegrityObservationResult(
            "app_unevaluated",
            "unverified",
            platform,
            appVerdict,
            deviceVerdict,
            licensingVerdict);
    }

    private PlayIntegrityObservationResult RecordAndReturn(Guid accountId, PlayIntegrityObservationResult result)
    {
        _anomalyObserver.RecordAppIntegrityObservation(
            accountId,
            RunStartAction,
            result.Outcome,
            result.ErrorCode,
            result.AppVerdict,
            result.DeviceVerdict,
            result.LicensingVerdict,
            result.Platform,
            result.StatusBucket);

        return result;
    }

    private static string ResolveHighestDeviceVerdict(IReadOnlyList<string> verdicts)
    {
        if (verdicts == null || verdicts.Count == 0)
        {
            return "NONE";
        }

        if (verdicts.Contains("MEETS_STRONG_INTEGRITY", StringComparer.Ordinal)) return "MEETS_STRONG_INTEGRITY";
        if (verdicts.Contains("MEETS_DEVICE_INTEGRITY", StringComparer.Ordinal)) return "MEETS_DEVICE_INTEGRITY";
        if (verdicts.Contains("MEETS_BASIC_INTEGRITY", StringComparer.Ordinal)) return "MEETS_BASIC_INTEGRITY";
        if (verdicts.Contains("MEETS_VIRTUAL_INTEGRITY", StringComparer.Ordinal)) return "MEETS_VIRTUAL_INTEGRITY";
        return NormalizeVerdict(verdicts[0]) ?? "UNKNOWN";
    }

    private static bool FixedTimeStringEquals(string? actual, string expected)
    {
        if (string.IsNullOrEmpty(actual))
        {
            return false;
        }

        var actualBytes = Encoding.UTF8.GetBytes(actual);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        return actualBytes.Length == expectedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes);
    }

    private static bool IsSafeNonce(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_'))
            {
                return false;
            }
        }

        return value.Length >= 8;
    }

    private static string NormalizePlatform(string? raw)
    {
        var normalized = raw?.Trim().ToLowerInvariant();
        return normalized switch
        {
            "android" => "android",
            "ios" => "ios",
            "windows" => "windows",
            "editor" => "editor",
            "macos" => "macos",
            "linux" => "linux",
            _ => "unknown"
        };
    }

    private static string NormalizeClientStatus(string? raw)
    {
        var normalized = raw?.Trim().ToLowerInvariant();
        return normalized switch
        {
            "available" => "available",
            "disabled" => "disabled",
            "unsupported" => "unsupported",
            "timed_out" => "timed_out",
            "quota_or_offline" => "quota_or_offline",
            "unavailable" => "unavailable",
            "failed" => "failed",
            _ => "failed"
        };
    }

    private static string? NormalizeVerdict(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var trimmed = raw.Trim();
        return trimmed switch
        {
            "PLAY_RECOGNIZED" => "PLAY_RECOGNIZED",
            "UNRECOGNIZED_VERSION" => "UNRECOGNIZED_VERSION",
            "UNEVALUATED" => "UNEVALUATED",
            "LICENSED" => "LICENSED",
            "UNLICENSED" => "UNLICENSED",
            "MEETS_STRONG_INTEGRITY" => "MEETS_STRONG_INTEGRITY",
            "MEETS_DEVICE_INTEGRITY" => "MEETS_DEVICE_INTEGRITY",
            "MEETS_BASIC_INTEGRITY" => "MEETS_BASIC_INTEGRITY",
            "MEETS_VIRTUAL_INTEGRITY" => "MEETS_VIRTUAL_INTEGRITY",
            _ => "OTHER"
        };
    }

    private static string? NormalizeErrorCode(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var trimmed = raw.Trim();
        var sb = new StringBuilder(Math.Min(trimmed.Length, 48));
        for (var i = 0; i < trimmed.Length && sb.Length < 48; i++)
        {
            var c = trimmed[i];
            if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }

        return sb.Length > 0 ? sb.ToString() : null;
    }
}
