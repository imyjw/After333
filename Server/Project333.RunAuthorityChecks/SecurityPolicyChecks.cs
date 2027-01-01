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

    private static void Require(bool ok)
    {
        if (!ok) throw new InvalidOperationException("Security policy regression.");
    }
}
