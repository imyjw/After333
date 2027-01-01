using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Project333.PvpServer.Observability;
using Project333.PvpServer.Security;

internal static class PlayIntegrityObservationChecks
{
    public static async Task Run(CancellationToken ct)
    {
        CheckDefaultSettingsAndDisabledZeroWork();
        CheckSecurityPolicyGuards();
        CheckGoogleDecodeJsonParser();
        await CheckVerificationRulesAndVerdicts(ct);
        await CheckPlatformFallbackErrorHandlingAndNoRawTokenPersistence(ct);
        Console.WriteLine("PASS: Stage 4 Play Integrity observe-only synthetic suite (all 5 groups)");
    }

    public static async Task CheckHttpStatusAndRunStartCompatibilityAsync(
        HttpClient http,
        string sessionToken,
        Action<string> pass,
        CancellationToken ct)
    {
        // 1) /server/status must report AppIntegrity disabled by default with null CloudProjectNumber.
        using (var statusResponse = await http.GetAsync("/server/status", ct))
        {
            Require(statusResponse.IsSuccessStatusCode, "/server/status must succeed.");
            var statusJson = await statusResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
            var appIntegrity = GetField(statusJson, "AppIntegrity");
            Require(GetField(appIntegrity, "Enabled").GetBoolean() == false, "AppIntegrity must default to OFF.");
            Require(GetField(appIntegrity, "Mode").GetString() == "observe_only", "AppIntegrity mode must be observe_only.");
            Require(GetField(appIntegrity, "Provider").GetString() == "google_play_integrity_standard", "Provider name mismatch.");
            Require(!TryGetField(appIntegrity, "CloudProjectNumber", out var proj) || proj.ValueKind == JsonValueKind.Null,
                "CloudProjectNumber must not be exposed when AppIntegrity is disabled.");
        }

        // 2) POST /runs/start must accept an optional Integrity payload without altering ticket deduction or run creation.
        using var req = new HttpRequestMessage(HttpMethod.Post, "/runs/start")
        {
            Content = JsonContent.Create(new
            {
                mode = "pve",
                integrity = new
                {
                    platform = "android",
                    clientStatus = "unsupported",
                    requestNonce = "synthetic_nonce_12345678",
                    integrityToken = "",
                    clientErrorCode = "sdk_not_installed"
                }
            })
        };
        req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", sessionToken);
        using var runResp = await http.SendAsync(req, ct);
        Require(runResp.IsSuccessStatusCode, $"POST /runs/start with optional Integrity payload must succeed (status={(int)runResp.StatusCode}).");
        var runJson = await runResp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        var activeRun = GetField(runJson, "ActiveRun");
        Require(activeRun.ValueKind == JsonValueKind.Object,
            "POST /runs/start must return activeRun cleanly when Integrity payload is present.");
        pass("Play Integrity defaults OFF in /server/status and optional Integrity payload never blocks /runs/start");
    }

    private static bool TryGetField(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in element.EnumerateObject())
            {
                if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = prop.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static JsonElement GetField(JsonElement element, string name)
    {
        return TryGetField(element, name, out var value)
            ? value
            : throw new KeyNotFoundException($"Missing JSON property '{name}'.");
    }

    private static void CheckDefaultSettingsAndDisabledZeroWork()
    {
        var emptyConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
        var settings = PlayIntegritySettings.FromConfiguration(emptyConfig);
        Require(!settings.Enabled, "Play Integrity MUST default to OFF.");
        Require(settings.Mode == PlayIntegritySettings.ObserveOnlyMode, "Mode must be observe_only.");
        Require(settings.ExpectedPackageName == PlayIntegritySettings.DefaultPackageName, "Default package must be com.after333.game.");
        Require(!settings.UsesMockVerifier, "Default verifier must be Google, never mock.");
        Require(!settings.HasGoogleCredentialsConfigured, "Credentials must be absent by default.");

        var sink = new CapturingAnomalySink();
        var anomaly = new AnomalyObservationService(BuildAnomalySettings(enabled: true), sink);
        var verifier = new FakeTokenVerifier { IsConfigured = true };
        var observer = new PlayIntegrityObservationService(settings, verifier, anomaly);

        var result = observer.ObserveRunStartAsync(
            Guid.NewGuid(),
            new AppIntegrityAttestationDto("android", "available", "nonce_12345678", "fake-token"),
            CancellationToken.None).GetAwaiter().GetResult();
        anomaly.FlushAsync().GetAwaiter().GetResult();

        Require(result.Outcome == "disabled" && result.StatusBucket == "disabled", "Disabled service must report disabled.");
        Require(verifier.CallCount == 0, "Disabled service must make ZERO external/verifier calls.");
        Require(sink.Events.Count == 0, "Disabled service must emit ZERO observation events.");

        // Cross-platform golden vector check (must match Unity AppIntegrityRequestHash.Compute byte-for-byte).
        var fixedAccount = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var hash = PlayIntegrityObservationService.ComputeExpectedRequestHash(fixedAccount, "runs.start", "nonce_abc_12345");
        Require(hash == "s4k3WFpLpskYQZxoYwTzA5gsTa3JCAjl19MS9kh-8Bw",
            $"Expected cross-platform golden hash, got '{hash}'.");
    }

    private static void CheckSecurityPolicyGuards()
    {
        static IConfiguration BuildProdConfig(Dictionary<string, string?> extra)
        {
            var dict = new Dictionary<string, string?>
            {
                ["PROJECT333_DB_CONNECTION"] = "Host=127.0.0.1;Port=5432;Database=project333_live;Username=app",
                ["PROJECT333_GOOGLE_CLIENT_IDS"] = "synthetic-client-id.apps.googleusercontent.com",
                ["PROJECT333_DEV_MIN_TICKETS"] = "-1"
            };
            foreach (var kv in extra) dict[kv.Key] = kv.Value;
            return new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
        }

        // Default OFF passes Production preflight without any Play Integrity credentials.
        ServerSecurityPolicy.Validate(BuildProdConfig(new()), "Production", "http://127.0.0.1:7333", "https://api.after333.com");

        // Mock verifier MUST be rejected in Production and Staging even when ENABLED=false.
        foreach (var env in new[] { "Production", "Staging" })
        {
            var rejected = false;
            try
            {
                ServerSecurityPolicy.Validate(
                    BuildProdConfig(new() { [PlayIntegritySettings.VerifierProviderKey] = "mock" }),
                    env,
                    "http://127.0.0.1:7333",
                    "https://api.after333.com");
            }
            catch (InvalidOperationException ex)
            {
                rejected = ex.Message.Contains(PlayIntegritySettings.VerifierProviderKey, StringComparison.Ordinal);
            }
            Require(rejected, $"Mock Play Integrity verifier must be rejected in {env}.");
        }

        // ENABLED=1 in Production without credentials/project number MUST fail closed without leaking secrets.
        var missingCredsRejected = false;
        try
        {
            ServerSecurityPolicy.Validate(
                BuildProdConfig(new()
                {
                    [PlayIntegritySettings.EnabledKey] = "1",
                    [PlayIntegritySettings.ServiceAccountJsonPathKey] = @"C:\nonexistent\secret-sa-key-should-not-leak.json"
                }),
                "Production",
                "http://127.0.0.1:7333",
                "https://api.after333.com");
        }
        catch (InvalidOperationException ex)
        {
            missingCredsRejected = ex.Message.Contains("credentials", StringComparison.OrdinalIgnoreCase) &&
                                   !ex.Message.Contains("secret-sa-key-should-not-leak", StringComparison.Ordinal);
        }
        Require(missingCredsRejected, "Enabled Play Integrity without credentials must fail closed without leaking path values.");

        // ENABLED=1 in Production WITH valid CloudProjectNumber and configured service account JSON passes preflight.
        ServerSecurityPolicy.Validate(
            BuildProdConfig(new()
            {
                [PlayIntegritySettings.EnabledKey] = "1",
                [PlayIntegritySettings.CloudProjectNumberKey] = "123456789012",
                [PlayIntegritySettings.ServiceAccountJsonKey] = "{\"type\":\"service_account\"}"
            }),
            "Production",
            "http://127.0.0.1:7333",
            "https://api.after333.com");

        // Local Development/IsolatedChecks still allow mock verifier for local tests.
        ServerSecurityPolicy.Validate(
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [PlayIntegritySettings.VerifierProviderKey] = "mock"
            }).Build(),
            "Development",
            "http://127.0.0.1:7333",
            "http://127.0.0.1:7333");
    }

    private static void CheckGoogleDecodeJsonParser()
    {
        const string sampleJson = """
        {
          "tokenPayloadExternal": {
            "requestDetails": {
              "requestPackageName": "com.after333.game",
              "requestHash": "abc123hash",
              "timestampMillis": "1798718400000"
            },
            "appIntegrity": {
              "appRecognitionVerdict": "PLAY_RECOGNIZED",
              "packageName": "com.after333.game",
              "certificateSha256Digest": ["CERT_DIGEST_A"],
              "versionCode": "12"
            },
            "deviceIntegrity": {
              "deviceRecognitionVerdict": ["MEETS_DEVICE_INTEGRITY", "MEETS_BASIC_INTEGRITY"]
            },
            "accountDetails": {
              "appLicensingVerdict": "LICENSED"
            }
          }
        }
        """;

        using var doc = JsonDocument.Parse(sampleJson);
        var decoded = GooglePlayIntegrityTokenVerifier.ParseDecodeResponse(doc.RootElement);
        Require(decoded != null, "Valid tokenPayloadExternal must parse.");
        Require(decoded!.RequestPackageName == "com.after333.game");
        Require(decoded.RequestHash == "abc123hash");
        Require(decoded.TimestampMillis == 1798718400000L);
        Require(decoded.AppRecognitionVerdict == "PLAY_RECOGNIZED");
        Require(decoded.AppVersionCode == 12L);
        Require(decoded.CertificateSha256Digests.Contains("CERT_DIGEST_A"));
        Require(decoded.DeviceRecognitionVerdicts.Contains("MEETS_DEVICE_INTEGRITY"));
        Require(decoded.AppLicensingVerdict == "LICENSED");

        using var badDoc = JsonDocument.Parse("{}");
        Require(GooglePlayIntegrityTokenVerifier.ParseDecodeResponse(badDoc.RootElement) == null,
            "Missing tokenPayloadExternal must return null.");
    }

    private static async Task CheckVerificationRulesAndVerdicts(CancellationToken ct)
    {
        var fixedNow = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
        var time = new FixedTimeProvider(fixedNow);
        var accountId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        const string nonce = "valid_nonce_abcdef1234";
        var expectedHash = PlayIntegrityObservationService.ComputeExpectedRequestHash(accountId, "runs.start", nonce);

        var settings = new PlayIntegritySettings(
            Enabled: true,
            Mode: PlayIntegritySettings.ObserveOnlyMode,
            ExpectedPackageName: "com.after333.game",
            CloudProjectNumber: 987654321L,
            AllowedCertificateSha256Digests: new[] { "CERT_PROD_SHA256" },
            ServiceAccountJsonPath: null,
            ServiceAccountJson: null,
            MaxTokenAgeSeconds: 300,
            VerifyTimeoutMilliseconds: 1000,
            VerifierProvider: PlayIntegritySettings.MockVerifierName);

        var sink = new CapturingAnomalySink();
        var anomaly = new AnomalyObservationService(BuildAnomalySettings(enabled: true), sink, time);
        var verifier = new FakeTokenVerifier { IsConfigured = true };
        var service = new PlayIntegrityObservationService(settings, verifier, anomaly, time);

        // 1) Valid PLAY_RECOGNIZED + MEETS_STRONG_INTEGRITY
        verifier.NextResult = new PlayIntegrityDecodeResult(
            PlayIntegrityDecodeStatus.Success,
            new PlayIntegrityDecodedToken(
                "com.after333.game", expectedHash, fixedNow.AddSeconds(-15).ToUnixTimeMilliseconds(),
                "PLAY_RECOGNIZED", "com.after333.game", new[] { "CERT_PROD_SHA256" }, 1,
                new[] { "MEETS_STRONG_INTEGRITY", "MEETS_DEVICE_INTEGRITY" }, "LICENSED"));
        var ok = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", nonce, "tok_ok"), ct);
        Require(ok.Outcome == "verified_recognized" && ok.StatusBucket == "verified" && ok.DeviceVerdict == "MEETS_STRONG_INTEGRITY");

        // 2) Friend sideloaded APK (UNRECOGNIZED_VERSION) -> unverified, observe-only!
        var sideloadSettings = settings with { AllowedCertificateSha256Digests = Array.Empty<string>() };
        var sideloadService = new PlayIntegrityObservationService(sideloadSettings, verifier, anomaly, time);
        verifier.NextResult = new PlayIntegrityDecodeResult(
            PlayIntegrityDecodeStatus.Success,
            new PlayIntegrityDecodedToken(
                "com.after333.game", expectedHash, fixedNow.AddSeconds(-5).ToUnixTimeMilliseconds(),
                "UNRECOGNIZED_VERSION", "com.after333.game", new[] { "CERT_DEV_SIDELOAD" }, 1,
                new[] { "MEETS_DEVICE_INTEGRITY" }, "UNEVALUATED"));
        var sideload = await sideloadService.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", nonce, "tok_side"), ct);
        Require(sideload.Outcome == "verified_unrecognized_or_sideload" && sideload.StatusBucket == "unverified");

        // 3) Request hash mismatch
        verifier.NextResult = new PlayIntegrityDecodeResult(
            PlayIntegrityDecodeStatus.Success,
            new PlayIntegrityDecodedToken(
                "com.after333.game", "WRONG_HASH_VALUE_000000000000000000000000000", fixedNow.ToUnixTimeMilliseconds(),
                "PLAY_RECOGNIZED", "com.after333.game", new[] { "CERT_PROD_SHA256" }, 1,
                new[] { "MEETS_DEVICE_INTEGRITY" }, "LICENSED"));
        var badHash = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", nonce, "tok_hash"), ct);
        Require(badHash.Outcome == "request_hash_mismatch" && badHash.StatusBucket == "failed");

        // 4) Package mismatch
        verifier.NextResult = new PlayIntegrityDecodeResult(
            PlayIntegrityDecodeStatus.Success,
            new PlayIntegrityDecodedToken(
                "com.cloned.fakeapp", expectedHash, fixedNow.ToUnixTimeMilliseconds(),
                "PLAY_RECOGNIZED", "com.cloned.fakeapp", new[] { "CERT_PROD_SHA256" }, 1,
                new[] { "MEETS_DEVICE_INTEGRITY" }, "LICENSED"));
        var badPkg = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", nonce, "tok_pkg"), ct);
        Require(badPkg.Outcome == "package_mismatch" && badPkg.StatusBucket == "failed");

        // 5) Expired token (> 300s old) and future skew (> 60s ahead)
        verifier.NextResult = new PlayIntegrityDecodeResult(
            PlayIntegrityDecodeStatus.Success,
            new PlayIntegrityDecodedToken(
                "com.after333.game", expectedHash, fixedNow.AddSeconds(-305).ToUnixTimeMilliseconds(),
                "PLAY_RECOGNIZED", "com.after333.game", new[] { "CERT_PROD_SHA256" }, 1,
                new[] { "MEETS_DEVICE_INTEGRITY" }, "LICENSED"));
        var expired = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", nonce, "tok_exp"), ct);
        Require(expired.Outcome == "token_expired" && expired.StatusBucket == "failed");

        verifier.NextResult = new PlayIntegrityDecodeResult(
            PlayIntegrityDecodeStatus.Success,
            new PlayIntegrityDecodedToken(
                "com.after333.game", expectedHash, fixedNow.AddSeconds(120).ToUnixTimeMilliseconds(),
                "PLAY_RECOGNIZED", "com.after333.game", new[] { "CERT_PROD_SHA256" }, 1,
                new[] { "MEETS_DEVICE_INTEGRITY" }, "LICENSED"));
        var future = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", nonce, "tok_fut"), ct);
        Require(future.Outcome == "token_future_skew" && future.StatusBucket == "failed");

        // 6) Signing certificate mismatch
        verifier.NextResult = new PlayIntegrityDecodeResult(
            PlayIntegrityDecodeStatus.Success,
            new PlayIntegrityDecodedToken(
                "com.after333.game", expectedHash, fixedNow.ToUnixTimeMilliseconds(),
                "PLAY_RECOGNIZED", "com.after333.game", new[] { "CERT_ROGUE_REPACKAGED" }, 1,
                new[] { "MEETS_DEVICE_INTEGRITY" }, "LICENSED"));
        var badCert = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", nonce, "tok_cert"), ct);
        Require(badCert.Outcome == "certificate_mismatch" && badCert.StatusBucket == "failed");
    }

    private static async Task CheckPlatformFallbackErrorHandlingAndNoRawTokenPersistence(CancellationToken ct)
    {
        var fixedNow = new DateTimeOffset(2026, 12, 31, 15, 0, 0, TimeSpan.Zero);
        var time = new FixedTimeProvider(fixedNow);
        var tempDir = Path.Combine(Path.GetTempPath(), "after333_play_integrity_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var fileSink = new FileAnomalyLogSink(tempDir, retentionDays: 30, time);
            var anomaly = new AnomalyObservationService(BuildAnomalySettings(enabled: true, logDir: tempDir), fileSink, time);
            var verifier = new FakeTokenVerifier { IsConfigured = true };
            var settings = new PlayIntegritySettings(
                Enabled: true,
                Mode: PlayIntegritySettings.ObserveOnlyMode,
                ExpectedPackageName: "com.after333.game",
                CloudProjectNumber: 555111222L,
                AllowedCertificateSha256Digests: Array.Empty<string>(),
                ServiceAccountJsonPath: null,
                ServiceAccountJson: null,
                MaxTokenAgeSeconds: 300,
                VerifyTimeoutMilliseconds: 500,
                VerifierProvider: PlayIntegritySettings.MockVerifierName);
            var service = new PlayIntegrityObservationService(settings, verifier, anomaly, time);
            var accountId = Guid.Parse("22222222-3333-4444-5555-666666666666");

            // Legacy client (null attestation) -> unverified, zero verifier calls
            var legacy = await service.ObserveRunStartAsync(accountId, null, ct);
            Require(legacy.Outcome == "legacy_client_unprovided" && legacy.StatusBucket == "unverified");

            // Windows / Editor / iOS -> unsupported, zero verifier calls
            var win = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("windows", "unsupported", "nonce_win_123", "", "non_android_platform"), ct);
            var ios = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("ios", "unsupported", "nonce_ios_123", "", "non_android_platform"), ct);
            Require(win.Outcome == "unsupported_platform" && win.StatusBucket == "unsupported");
            Require(ios.Outcome == "unsupported_platform" && ios.StatusBucket == "unsupported");

            // Android without SDK -> unsupported
            var noSdk = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "unavailable", "nonce_sdk_123", "", "sdk_not_installed"), ct);
            Require(noSdk.Outcome == "client_sdk_not_installed" && noSdk.StatusBucket == "unsupported");

            // Android timeout & offline/quota -> unverified
            var cTimeout = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "timed_out", "nonce_to_123", "", "client_timeout"), ct);
            var cOffline = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "quota_or_offline", "nonce_off_123", "", "network_error"), ct);
            Require(cTimeout.Outcome == "client_timeout" && cTimeout.StatusBucket == "unverified");
            Require(cOffline.Outcome == "client_quota_or_offline" && cOffline.StatusBucket == "unverified");
            Require(verifier.CallCount == 0, "Non-token/unsupported cases must not call Google verifier.");

            // Server verifier timeout & quota & exception never throw
            const string rawTokenSecret = "RAW_INTEGRITY_JWT_SECRET_TOKEN_99999";
            const string rawNonceSecret = "NONCE_SECRET_88888_XYZ";

            verifier.NextResult = new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.Timeout, null, "verify_timeout");
            var sTimeout = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", rawNonceSecret, rawTokenSecret), ct);
            Require(sTimeout.Outcome == "server_timeout" && sTimeout.StatusBucket == "unverified");

            verifier.NextResult = new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.QuotaOrUnavailable, null, "http_429");
            var sQuota = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", rawNonceSecret, rawTokenSecret), ct);
            Require(sQuota.Outcome == "server_quota_or_unavailable" && sQuota.StatusBucket == "unverified");

            verifier.ThrowOnDecode = true;
            var sEx = await service.ObserveRunStartAsync(accountId, new AppIntegrityAttestationDto("android", "available", rawNonceSecret, rawTokenSecret), ct);
            Require(sEx.Outcome == "server_verify_error" && sEx.StatusBucket == "unverified");
            verifier.ThrowOnDecode = false;

            await service.ObserveRunStartAsync(accountId,
                new AppIntegrityAttestationDto("android", "failed", null, null, "private_marker_1234"), ct);
            using (var queued = new PlayIntegrityObservationService(settings, verifier, anomaly, time))
            {
                // No hosted reader yet. A burst must not spawn tasks or wait for capacity.
                var before = verifier.CallCount;
                var proof = new AppIntegrityAttestationDto("android", "available", rawNonceSecret, rawTokenSecret);
                for (var i = 0; i < 65; i++) queued.ScheduleRunStartObservation(accountId, proof);
                queued.ScheduleRunStartObservation(accountId, proof with { IntegrityToken = new string('a', 16385) });
                Require(queued.DroppedObservations == 2 && verifier.CallCount == before);
                await queued.StartAsync(ct);
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
                deadline.CancelAfter(TimeSpan.FromSeconds(5));
                while (verifier.CallCount < before + 64) await Task.Delay(10, deadline.Token);
                await queued.StopAsync(deadline.Token);
                Require(verifier.CallCount == before + 64);
            }

            await anomaly.FlushAsync(ct);
            var logFile = Path.Combine(tempDir, "anomaly_20261231.jsonl");
            Require(File.Exists(logFile), "Expected Stage 4 events in anomaly_YYYYMMDD.jsonl.");
            var content = await File.ReadAllTextAsync(logFile, ct);
            Require(!content.Contains("private_marker_1234", StringComparison.OrdinalIgnoreCase));
            Require(!content.Contains(rawTokenSecret, StringComparison.Ordinal), "Raw integrity token must NEVER be logged or persisted!");
            Require(!content.Contains(rawNonceSecret, StringComparison.Ordinal), "Raw request nonce must NEVER be logged or persisted!");
            Require(!content.Contains(accountId.ToString("D"), StringComparison.OrdinalIgnoreCase), "Raw account UUID must NEVER appear in anomaly log!");
            Require(content.Contains("\"Category\":\"app_integrity\"", StringComparison.Ordinal));
            Require(content.Contains("\"EventName\":\"app_integrity_observed\"", StringComparison.Ordinal));
            Require(content.Contains("\"status_bucket\":\"unsupported\"", StringComparison.Ordinal));
            Require(content.Contains("\"status_bucket\":\"unverified\"", StringComparison.Ordinal));
            Require(content.Contains("\"ObservationOnly\":true", StringComparison.Ordinal));
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    private static AnomalyObservationSettings BuildAnomalySettings(bool enabled, string? logDir = null) =>
        new(
            Enabled: enabled,
            LogDirectory: logDir ?? Path.GetTempPath(),
            RetentionDays: 30,
            WindowSeconds: 300,
            FlushIntervalSeconds: 60,
            MaxTrackedAccounts: 128,
            MaxTrackedPairs: 128,
            MaxEventsPerMinute: 120,
            AutomationMinSamples: 30,
            AutomationMinSpanSeconds: 180,
            AutomationMaxCv: 0.15,
            CollusionWindowHours: 24,
            CollusionMinPairMatches: 6,
            CollusionMinWinRatio: 0.85,
            CollusionSmallPoolAccounts: 10,
            BattleRejectionSummaryThreshold: 5,
            ReconnectGraceWindowSeconds: 5,
            HashSalt: "synthetic-play-integrity-test-salt");

    private static void Require(bool condition, string? message = null)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message ?? "Play Integrity observation check failed.");
        }
    }

    private sealed class FakeTokenVerifier : IPlayIntegrityTokenVerifier
    {
        public bool IsConfigured { get; set; }
        private int _callCount;
        public int CallCount => Volatile.Read(ref _callCount);
        public bool ThrowOnDecode { get; set; }
        public PlayIntegrityDecodeResult NextResult { get; set; } =
            new(PlayIntegrityDecodeStatus.NotConfigured, null, "not_set");

        public Task<PlayIntegrityDecodeResult> DecodeTokenAsync(
            string packageName,
            string integrityToken,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _callCount);
            if (ThrowOnDecode)
            {
                throw new InvalidOperationException("Simulated verifier crash");
            }

            return Task.FromResult(NextResult);
        }
    }

    private sealed class CapturingAnomalySink : IAnomalyLogSink
    {
        private readonly List<AnomalyObservationEvent> _events = new();
        public IReadOnlyList<AnomalyObservationEvent> Events => _events;

        public Task WriteAsync(AnomalyObservationEvent entry, CancellationToken cancellationToken)
        {
            lock (_events) _events.Add(entry);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }
}
