using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Project333.PvpServer.Security;

internal static class SecurityPolicyChecks
{
    private const string Local = "http://127.0.0.1:7333";
    private const string Public = "https://example.invalid";
    private const string Marker = "synthetic-private-value";

    public static async Task Run()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["PROJECT333_DB_CONNECTION"] = "Host=localhost;Database=test;Password=" + Marker;
        config["PROJECT333_GOOGLE_CLIENT_IDS"] = "test.apps.googleusercontent.com";
        Require(!ServerSecurityPolicy.Validate(config, "Production", Local, Public).LocalTools);
        var forwarding = new Microsoft.AspNetCore.Builder.ForwardedHeadersOptions();
        IngressGate.ConfigureProxy(forwarding);
        Require(forwarding.ForwardLimit == 1 && forwarding.KnownIPNetworks.Count == 0 &&
            forwarding.KnownProxies.Count == 2 && forwarding.KnownProxies.Contains(System.Net.IPAddress.Loopback) &&
            forwarding.KnownProxies.Contains(System.Net.IPAddress.IPv6Loopback));
        var production = ServerSecurityPolicy.Validate(config, "Production", Local, Public);
        Require(!production.AllowsBattleJoin(false, false));
        Require(production.AllowsBattleJoin(true, false) && production.AllowsBattleJoin(false, true));
        Require(ServerSecurityPolicy.Validate(config, "IsolatedChecks", Local, Local).AllowsBattleJoin(false, false));
        Require(!ServerSecurityPolicy.Validate(config, "Staging", Local, Public).LocalTools);
        Require(ServerSecurityPolicy.Validate(config, "IsolatedChecks", Local, Local).LocalTools);
        Require(ServerSecurityPolicy.Validate(config, "Development", Local, Local).LocalTools);
        Require(!ServerSecurityPolicy.Validate(config, "LanTest", Local, Local).LocalTools);
        config["PROJECT333_DB_SCHEMA_MODE"] = "verify";
        Require(!ServerSecurityPolicy.Validate(config, "Production", Local, Public).LocalTools);
        config["PROJECT333_DB_SCHEMA_MODE"] = "typo";
        Reject("Production", Local, Public);
        config["PROJECT333_DB_SCHEMA_MODE"] = null;
        Reject("Production", Local, "http://example.invalid");
        Reject("Production", "http://0.0.0.0:7333", Public);
        Reject("IsolatedChecks", Local, Public);
        Reject("Development", "http://0.0.0.0:7333", Local);
        Reject("ProductionX", Local, Public);
        foreach (var (key, value) in new[]
        {
            ("DB_CONNECTION", ""), ("DB_CONNECTION", "Host=localhost;Include Error Detail=true"),
            ("DB_CONNECTION", Marker), ("GOOGLE_CLIENT_IDS", ""),
            ("AUDIT_LOG_ENABLED", "false"), ("RATE_LIMIT_ENABLED", "0"), ("VERBOSE_TRANSPORT_LOGS", "true"), ("DEV_MIN_TICKETS", "3"),
            ("SESSION_TOKEN_DAYS", "8"), ("REFRESH_TOKEN_DAYS", "31"), ("REFRESH_TOKEN_DAYS", "1")
        })
        {
            var full = "PROJECT333_" + key;
            var previous = config[full];
            config[full] = value;
            Reject("Production", Local, Public);
            config[full] = previous;
        }
        Console.WriteLine("PASS: deployment checks, local-only tools and secret-safe diagnostics");

        var accessor = new HttpContextAccessor();
        using var gate = new AccountRequestGate(accessor, new Project333RateLimitSettings(true, 60, 1, 1, 1));
        var account = Guid.NewGuid();
        var first = NewContext();
        gate.Check(account);
        gate.Check(account); // Two service calls in one request cost one permit.
        var again = NewContext();
        again.Connection.RemoteIpAddress = System.Net.IPAddress.IPv6Loopback;
        await HttpProtection.InvokeAsync(again, _ =>
        {
            gate.Check(account);
            return Task.CompletedTask;
        });
        Require(again.Response.StatusCode == 429 && again.Response.Headers.RetryAfter.Count > 0);
        Require((await Body(again)).Contains("rate_limited"));
        NewContext();
        gate.Check(Guid.NewGuid());
        NewContext();
        gate.Check(account, refresh: true);
        Console.WriteLine("PASS: account budget, independent refresh, account isolation and Retry-After");

        foreach (var error in new Exception[]
        {
            new InvalidOperationException(Marker), new System.Text.Json.JsonException(Marker),
            new BadHttpRequestException(Marker, 413)
        })
        {
            var ctx = NewContext();
            await HttpProtection.InvokeAsync(ctx, _ => throw error);
            Require(ctx.Response.StatusCode == (error is BadHttpRequestException ? 413 :
                error is System.Text.Json.JsonException ? 400 : 500));
            var body = await Body(ctx);
            using var document = System.Text.Json.JsonDocument.Parse(body);
            var envelope = document.RootElement.GetProperty("error");
            Require(!body.Contains(Marker) && !string.IsNullOrEmpty(envelope.GetProperty("code").GetString()));
        }
        Console.WriteLine("PASS: HTTP status and redacted error responses");

        VerifyServerStatusContracts();
        Console.WriteLine("PASS: /server/status public redaction preserves client/ops contracts and exposes full diagnostics only in LocalTools");

        DefaultHttpContext NewContext()
        {
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            accessor.HttpContext = context;
            return context;
        }

        static async Task<string> Body(HttpContext context)
        {
            context.Response.Body.Position = 0;
            using var reader = new StreamReader(context.Response.Body);
            return await reader.ReadToEndAsync();
        }

        void Reject(string environment, string listen, string url)
        {
            try { ServerSecurityPolicy.Validate(config, environment, listen, url); }
            catch (InvalidOperationException error)
            {
                Require(!error.Message.Contains(Marker));
                return;
            }
            throw new Exception("Expected a configuration error.");
        }
    }

    private static void VerifyServerStatusContracts()
    {
        var input = new ServerStatusInput(
            IsOk: true,
            ServerTimeUtc: DateTimeOffset.Parse("2027-01-01T12:00:00Z"),
            AssemblyVersion: "1.2.3.4",
            EnvironmentName: "Production",
            ListenUrl: "http://127.0.0.1:7333",
            PublicUrl: "https://api.after333.com",
            Database: new ServerDatabaseStatus("Ok", true, true, 39, "0039_intro_tutorial", "PostgreSQL connection is reachable."),
            Cards: new ServerCardDatabaseStatus("Ok", 2, 129, "cards.json loaded and validated."),
            Notice: new { Message = "Maintenance notice", EndsAtUtc = "2027-01-02T00:00:00Z" },
            Legal: new { TermsVersion = "2026-12-09", PrivacyVersion = "2026-12-09", TermsUrl = "https://after333.com/terms" },
            Deployment: new ServerDeploymentStatus("Ok", "ReverseProxy", true, new[] { "PROJECT333_INTERNAL_WARNING" }, "Deployment message"),
            AuditEnabled: true,
            AuditLogDirectory: "/var/log/after333/audit",
            AuditRetentionDays: 30,
            AnomalyObservationEnabled: true,
            AnomalyObservationRetentionDays: 14,
            AppIntegrityEnabled: true,
            AppIntegrityMode: "observe_only",
            AppIntegrityCloudProjectNumber: 987654321012L,
            PvpReconnectGraceSeconds: 70,
            VerboseTransportLogsEnabled: false,
            MatchmakingAiWaitSeconds: 20,
            AiChallengeRunLimit: 1,
            AiChallengeWinResourceGold: 10,
            RequiredClientVersion: "0.1.0-dev",
            RecommendedClientVersion: "0.1.0-dev",
            CardDefinitionVersion: "2027-01-01",
            VersionEnforcementEnabled: true,
            GoogleAuthConfigured: true,
            GoogleAcceptedClientIdCount: 2,
            GoogleDesktopCodeExchangeConfigured: true,
            RewardedAdProvider: "levelplay",
            RewardedAdCallbackConfigured: true,
            RewardedAdAppKeyConfigured: true,
            RewardedAdPlacementName: "start_ticket_reward",
            RewardedAdTicketCount: 1,
            RewardedAdDailyLimit: 10,
            RewardedAdCooldownSeconds: 0,
            RateLimits: new Project333RateLimitSettings(true, 60, 12, 120, 20));

        // 1) Public (non-LocalTools) status must keep client + ops contracts while omitting internal diagnostics.
        var publicJson = ServerStatusPayloadBuilder.SerializeToJson(input, includeLocalDiagnostics: false);
        using (var doc = System.Text.Json.JsonDocument.Parse(publicJson))
        {
            var root = doc.RootElement;
            Require(root.GetProperty("Status").GetString() == "Ok");
            Require(root.GetProperty("PublicUrl").GetString() == "https://api.after333.com");
            Require(!root.TryGetProperty("Version", out _));
            Require(!root.TryGetProperty("Environment", out _));
            Require(!root.TryGetProperty("ListenUrl", out _));
            Require(!root.TryGetProperty("Endpoints", out _));
            Require(!root.TryGetProperty("Audit", out _));
            Require(!root.TryGetProperty("AnomalyObservation", out _));

            var db = root.GetProperty("Database");
            Require(db.GetProperty("Status").GetString() == "Ok" && db.GetProperty("Configured").GetBoolean() && db.GetProperty("Reachable").GetBoolean());
            Require(!db.TryGetProperty("AppliedMigrationCount", out _) && !db.TryGetProperty("LatestMigration", out _) && !db.TryGetProperty("Message", out _));

            var cards = root.GetProperty("Cards");
            Require(cards.GetProperty("Status").GetString() == "Ok" && cards.GetProperty("CardCount").GetInt32() == 129);
            Require(!cards.TryGetProperty("SchemaVersion", out _) && !cards.TryGetProperty("Message", out _));

            var deployment = root.GetProperty("Deployment");
            Require(deployment.GetProperty("Status").GetString() == "Ok" && deployment.GetProperty("Ready").GetBoolean());
            Require(!deployment.TryGetProperty("Warnings", out _) && !deployment.TryGetProperty("Mode", out _) && !deployment.TryGetProperty("Message", out _));

            var integrity = root.GetProperty("AppIntegrity");
            Require(integrity.GetProperty("Enabled").GetBoolean() && integrity.GetProperty("Mode").GetString() == "observe_only" && integrity.GetProperty("CloudProjectNumber").GetString() == "987654321012");

            var compat = root.GetProperty("ClientCompatibility");
            Require(compat.GetProperty("RequiredClientVersion").GetString() == "0.1.0-dev" && compat.GetProperty("VersionEnforcementEnabled").GetBoolean());

            var pvp = root.GetProperty("PvP");
            Require(pvp.GetProperty("ReconnectGraceSeconds").GetInt32() == 70 && pvp.GetProperty("InterruptedBattlePolicy").GetString() == "cancel_without_result");
            Require(!pvp.TryGetProperty("VerboseTransportLogsEnabled", out _) && !pvp.TryGetProperty("StartupRecoveryEnabled", out _));

            var google = root.GetProperty("Authentication").GetProperty("Google");
            Require(google.GetProperty("Configured").GetBoolean() && google.GetProperty("DesktopCodeExchangeConfigured").GetBoolean());
            Require(!google.TryGetProperty("AcceptedClientIdCount", out _));

            var limits = root.GetProperty("RateLimits");
            Require(limits.GetProperty("Enabled").GetBoolean());
            Require(!limits.TryGetProperty("WindowSeconds", out _) && !limits.TryGetProperty("AuthPermitLimit", out _) &&
                    !limits.TryGetProperty("AccountApiPermitLimit", out _) && !limits.TryGetProperty("BattleConnectPermitLimit", out _) &&
                    !limits.TryGetProperty("PartitionKey", out _));

            Require(root.GetProperty("Notice").GetProperty("Message").GetString() == "Maintenance notice");
            Require(root.GetProperty("Legal").GetProperty("TermsVersion").GetString() == "2026-12-09");
            Require(root.GetProperty("RewardedAds").GetProperty("CallbackConfigured").GetBoolean());
        }
        Require(!publicJson.Contains("/var/log/after333/audit", StringComparison.Ordinal));
        Require(!publicJson.Contains("0039_intro_tutorial", StringComparison.Ordinal));
        Require(!publicJson.Contains("PROJECT333_INTERNAL_WARNING", StringComparison.Ordinal));

        // 2) LocalTools status must retain full local diagnostics for dev/isolated troubleshooting.
        var localJson = ServerStatusPayloadBuilder.SerializeToJson(input, includeLocalDiagnostics: true);
        using (var doc = System.Text.Json.JsonDocument.Parse(localJson))
        {
            var root = doc.RootElement;
            Require(root.GetProperty("Version").GetString() == "1.2.3.4");
            Require(root.GetProperty("Environment").GetString() == "Production");
            Require(root.GetProperty("ListenUrl").GetString() == "http://127.0.0.1:7333");
            Require(root.GetProperty("Endpoints").GetProperty("Sessions").GetString() == "/sessions");
            Require(root.GetProperty("Database").GetProperty("AppliedMigrationCount").GetInt32() == 39);
            Require(root.GetProperty("Database").GetProperty("LatestMigration").GetString() == "0039_intro_tutorial");
            Require(root.GetProperty("Audit").GetProperty("LogDirectory").GetString() == "/var/log/after333/audit");
            Require(root.GetProperty("AnomalyObservation").GetProperty("RetentionDays").GetInt32() == 14);
            Require(root.GetProperty("RateLimits").GetProperty("WindowSeconds").GetInt32() == 60);
            Require(root.GetProperty("Authentication").GetProperty("Google").GetProperty("AcceptedClientIdCount").GetInt32() == 2);
        }
    }

    private static void Require(bool ok)
    {
        if (!ok) throw new InvalidOperationException("Security policy regression.");
    }
}
