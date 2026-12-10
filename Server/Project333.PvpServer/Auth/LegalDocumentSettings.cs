namespace Project333.PvpServer.Auth;

// Current terms / privacy versions and public page addresses (2026-12-09, CC-20261209-02).
// Raise a version (env var) when the published text changes: accounts whose latest agreement
// is older are asked to agree again on the next start screen.
public sealed record LegalDocumentSettings(
    string TermsVersion,
    string PrivacyVersion,
    string TermsUrl,
    string PrivacyUrl,
    string AccountDeletionUrl)
{
    public const string DefaultTermsVersion = "2026-12-09";
    public const string DefaultPrivacyVersion = "2026-12-09";
    public const string DefaultTermsUrl = "https://after333.com/terms";
    public const string DefaultPrivacyUrl = "https://after333.com/privacy";
    public const string DefaultAccountDeletionUrl = "https://after333.com/account-deletion";

    public static LegalDocumentSettings FromConfiguration(IConfiguration configuration)
    {
        return new LegalDocumentSettings(
            Read(configuration, "PROJECT333_TERMS_VERSION", DefaultTermsVersion),
            Read(configuration, "PROJECT333_PRIVACY_VERSION", DefaultPrivacyVersion),
            Read(configuration, "PROJECT333_TERMS_URL", DefaultTermsUrl),
            Read(configuration, "PROJECT333_PRIVACY_URL", DefaultPrivacyUrl),
            Read(configuration, "PROJECT333_ACCOUNT_DELETION_URL", DefaultAccountDeletionUrl));
    }

    public object ToStatusDto() => new
    {
        TermsVersion,
        PrivacyVersion,
        TermsUrl,
        PrivacyUrl,
        AccountDeletionUrl
    };

    private static string Read(IConfiguration configuration, string key, string fallback)
    {
        var value = configuration[key];
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
