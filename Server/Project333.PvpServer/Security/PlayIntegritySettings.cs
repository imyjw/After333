using System.Globalization;

namespace Project333.PvpServer.Security;

public sealed record PlayIntegritySettings(
    bool Enabled,
    string Mode,
    string ExpectedPackageName,
    long? CloudProjectNumber,
    IReadOnlyList<string> AllowedCertificateSha256Digests,
    string? ServiceAccountJsonPath,
    string? ServiceAccountJson,
    int MaxTokenAgeSeconds,
    int VerifyTimeoutMilliseconds,
    string VerifierProvider)
{
    public const string DefaultPackageName = "com.after333.game";
    public const string ObserveOnlyMode = "observe_only";
    public const string GoogleVerifierName = "google";
    public const string MockVerifierName = "mock";
    public const int DefaultMaxTokenAgeSeconds = 300;
    public const int DefaultVerifyTimeoutMilliseconds = 2500;

    public const string EnabledKey = "PROJECT333_PLAY_INTEGRITY_ENABLED";
    public const string PackageNameKey = "PROJECT333_PLAY_INTEGRITY_PACKAGE_NAME";
    public const string CloudProjectNumberKey = "PROJECT333_PLAY_INTEGRITY_CLOUD_PROJECT_NUMBER";
    public const string AllowedCertDigestsKey = "PROJECT333_PLAY_INTEGRITY_ALLOWED_CERT_DIGESTS";
    public const string ServiceAccountJsonPathKey = "PROJECT333_PLAY_INTEGRITY_SERVICE_ACCOUNT_JSON_PATH";
    public const string ServiceAccountJsonKey = "PROJECT333_PLAY_INTEGRITY_SERVICE_ACCOUNT_JSON";
    public const string MaxTokenAgeSecondsKey = "PROJECT333_PLAY_INTEGRITY_MAX_TOKEN_AGE_SECONDS";
    public const string VerifyTimeoutMillisecondsKey = "PROJECT333_PLAY_INTEGRITY_VERIFY_TIMEOUT_MS";
    public const string VerifierProviderKey = "PROJECT333_PLAY_INTEGRITY_VERIFIER";

    public bool UsesMockVerifier =>
        !string.Equals(VerifierProvider, GoogleVerifierName, StringComparison.OrdinalIgnoreCase);

    public bool HasGoogleCredentialsConfigured =>
        !string.IsNullOrWhiteSpace(ServiceAccountJson) ||
        !string.IsNullOrWhiteSpace(ServiceAccountJsonPath);

    public static PlayIntegritySettings FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        // Stage 4: MUST default to OFF until explicitly enabled.
        var enabled = ResolveBool(configuration, EnabledKey, defaultValue: false);
        var packageName = ReadValue(configuration, PackageNameKey)?.Trim();
        if (string.IsNullOrWhiteSpace(packageName))
        {
            packageName = DefaultPackageName;
        }

        long? cloudProjectNumber = null;
        var rawProjectNumber = ReadValue(configuration, CloudProjectNumberKey)?.Trim();
        if (!string.IsNullOrWhiteSpace(rawProjectNumber) &&
            long.TryParse(rawProjectNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedProjectNumber) &&
            parsedProjectNumber > 0)
        {
            cloudProjectNumber = parsedProjectNumber;
        }

        var rawCerts = ReadValue(configuration, AllowedCertDigestsKey);
        var certDigests = string.IsNullOrWhiteSpace(rawCerts)
            ? Array.Empty<string>()
            : rawCerts
                .Split(new[] { ',', ';', '\n', '\r', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

        var serviceAccountJsonPath = ReadValue(configuration, ServiceAccountJsonPathKey)?.Trim();
        var serviceAccountJson = ReadValue(configuration, ServiceAccountJsonKey)?.Trim();
        var maxTokenAgeSeconds = ResolveBoundedInt(configuration, MaxTokenAgeSecondsKey, DefaultMaxTokenAgeSeconds, 30, 3600);
        var verifyTimeoutMs = ResolveBoundedInt(configuration, VerifyTimeoutMillisecondsKey, DefaultVerifyTimeoutMilliseconds, 250, 10000);
        var verifier = ReadValue(configuration, VerifierProviderKey)?.Trim();
        if (string.IsNullOrWhiteSpace(verifier))
        {
            verifier = GoogleVerifierName;
        }

        return new PlayIntegritySettings(
            enabled,
            ObserveOnlyMode,
            packageName,
            cloudProjectNumber,
            certDigests,
            string.IsNullOrWhiteSpace(serviceAccountJsonPath) ? null : serviceAccountJsonPath,
            string.IsNullOrWhiteSpace(serviceAccountJson) ? null : serviceAccountJson,
            maxTokenAgeSeconds,
            verifyTimeoutMs,
            verifier);
    }

    private static string? ReadValue(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static bool ResolveBool(IConfiguration configuration, string key, bool defaultValue)
    {
        var raw = ReadValue(configuration, key)?.Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        if (raw is "1" or "true" or "True" or "TRUE" or "on" or "On" or "ON" or "yes" or "Yes" or "YES")
        {
            return true;
        }

        if (raw is "0" or "false" or "False" or "FALSE" or "off" or "Off" or "OFF" or "no" or "No" or "NO")
        {
            return false;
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
}
