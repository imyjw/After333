using System.Globalization;
using Npgsql;
using Project333.PvpServer.Auth;

namespace Project333.PvpServer.Security;

public sealed record ServerSecurityPolicy(bool LocalTools)
{
    public bool AllowsBattleJoin(bool matchmaking, bool serverAi) => LocalTools || matchmaking || serverAi;

    // Validate before any migration, result replay, or account mutation. Never include values in errors.
    public static ServerSecurityPolicy Validate(IConfiguration config, string environment, string listen, string publicUrl)
    {
        static bool Flag(string? value) => value?.Trim() == "1" || bool.TryParse(value, out var enabled) && enabled;
        static bool Loopback(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == "http" || uri.Scheme == "https") && uri.IsLoopback && !url.Contains(';')
            && uri.UserInfo.Length == 0 && uri.PathAndQuery == "/" && uri.Fragment.Length == 0;

        var local = environment.Equals("Development", StringComparison.OrdinalIgnoreCase) ||
                    environment.Equals("IsolatedChecks", StringComparison.OrdinalIgnoreCase);
        var errors = new List<string>();
        if (config.GetSection("Kestrel:Endpoints").GetChildren().Any())
            errors.Add("Kestrel:Endpoints (use PROJECT333_PVP_SERVER_URL)");
        var db = config["PROJECT333_DB_CONNECTION"];
        var schemaMode = config[Persistence.DbMigrationRunner.ModeKey]?.Trim();
        if (schemaMode is not (null or "" or "auto" or "verify") ||
            (schemaMode == "verify" && string.IsNullOrWhiteSpace(db)))
            errors.Add(Persistence.DbMigrationRunner.ModeKey);
        var lan = environment.Equals("LanTest", StringComparison.OrdinalIgnoreCase);
        if (lan)
        {
            if (string.IsNullOrWhiteSpace(db) || !listen.Equals(publicUrl, StringComparison.OrdinalIgnoreCase))
                errors.Add("LanTest requires a local test database and no public proxy");
        }
        else if (local)
        {
            if (!Loopback(listen) || !Loopback(publicUrl))
                errors.Add("local tools require loopback URLs");
        }
        else
        {
            if (!environment.Equals("Production", StringComparison.OrdinalIgnoreCase) &&
                !environment.Equals("Staging", StringComparison.OrdinalIgnoreCase)) errors.Add("environment");
            if (!Uri.TryCreate(publicUrl, UriKind.Absolute, out var origin) || origin.Scheme != "https" ||
                origin.IsLoopback || origin.UserInfo.Length > 0 || origin.PathAndQuery != "/" ||
                origin.Fragment.Length != 0 || publicUrl.Contains(';')) errors.Add("PROJECT333_PUBLIC_SERVER_URL");
            if (!Loopback(listen)) errors.Add("PROJECT333_PVP_SERVER_URL (reverse proxy requires loopback)");
            var google = new GoogleIdentityTokenValidator(config);
            if (!google.IsConfigured) errors.Add("PROJECT333_GOOGLE_CLIENT_IDS");
            var desktopId = config[GoogleDesktopAuthorizationCodeExchanger.ClientIdConfigurationKey];
            var desktopSecret = config[GoogleDesktopAuthorizationCodeExchanger.ClientSecretConfigurationKey];
            if ((!string.IsNullOrWhiteSpace(desktopId) || !string.IsNullOrWhiteSpace(desktopSecret)) &&
                (!google.AcceptsClientId(desktopId) || string.IsNullOrWhiteSpace(desktopSecret)))
                errors.Add("Google desktop configuration");
            var audit = config["PROJECT333_AUDIT_LOG_ENABLED"];
            if (!string.IsNullOrWhiteSpace(audit) && !Flag(audit)) errors.Add("PROJECT333_AUDIT_LOG_ENABLED");
            if (!Project333RateLimitSettings.FromConfiguration(config).Enabled) errors.Add("PROJECT333_RATE_LIMIT_ENABLED");
            if (Flag(config["PROJECT333_VERBOSE_TRANSPORT_LOGS"])) errors.Add("PROJECT333_VERBOSE_TRANSPORT_LOGS");
            var dev = config["PROJECT333_DEV_MIN_TICKETS"];
            if (!string.IsNullOrWhiteSpace(dev) && dev.Trim() != "-1") errors.Add("PROJECT333_DEV_MIN_TICKETS");
            if (string.IsNullOrWhiteSpace(db)) errors.Add("PROJECT333_DB_CONNECTION");
            var session = Days("PROJECT333_SESSION_TOKEN_DAYS", 7);
            var refresh = Days("PROJECT333_REFRESH_TOKEN_DAYS", 30);
            if (refresh < session) errors.Add("refresh lifetime shorter than session lifetime");
            int Days(string key, int limit)
            {
                var raw = config[key];
                if (string.IsNullOrWhiteSpace(raw)) return limit;
                if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days) &&
                    days > 0 && days <= limit) return days;
                errors.Add(key);
                return limit;
            }
        }

        if (!string.IsNullOrWhiteSpace(db))
        {
            try
            {
                var settings = new NpgsqlConnectionStringBuilder(db);
                if (string.IsNullOrWhiteSpace(settings.Host) ||
                    (!local && (settings.IncludeErrorDetail || settings.LogParameters)) ||
                    ((local || lan) && (string.Equals(settings.Database, "project333_live", StringComparison.OrdinalIgnoreCase) ||
                               settings.Host is not ("localhost" or "127.0.0.1" or "::1"))))
                    errors.Add("PROJECT333_DB_CONNECTION (host, database or diagnostics)");
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                errors.Add("PROJECT333_DB_CONNECTION (format)");
            }
        }
        var integritySettings = PlayIntegritySettings.FromConfiguration(config);
        if (!local && integritySettings.UsesMockVerifier)
        {
            errors.Add(PlayIntegritySettings.VerifierProviderKey + " (mock/test verifier forbidden outside local environments)");
        }

        if (!local && !lan && integritySettings.Enabled)
        {
            if (string.IsNullOrWhiteSpace(integritySettings.ExpectedPackageName))
                errors.Add(PlayIntegritySettings.PackageNameKey);
            if (!integritySettings.CloudProjectNumber.HasValue || integritySettings.CloudProjectNumber.Value <= 0)
                errors.Add(PlayIntegritySettings.CloudProjectNumberKey);
            var hasJson = !string.IsNullOrWhiteSpace(integritySettings.ServiceAccountJson);
            var hasExistingPath = !string.IsNullOrWhiteSpace(integritySettings.ServiceAccountJsonPath) &&
                                  File.Exists(integritySettings.ServiceAccountJsonPath);
            if (!hasJson && !hasExistingPath)
                errors.Add("Play Integrity Google service account credentials");
        }

        if (errors.Count != 0)
            throw new InvalidOperationException("Invalid server security settings: " + string.Join(", ", errors));
        return new ServerSecurityPolicy(local);
    }
}
