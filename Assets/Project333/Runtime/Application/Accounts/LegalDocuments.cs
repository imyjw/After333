using UnityEngine;

namespace Project333.Runtime.Application.Accounts
{
    // Current terms of service / privacy policy versions and public pages (2026-12-09,
    // CC-20261209-02). The server's /server/status "Legal" block wins; these defaults match
    // the server defaults so the login gate works before the first status response.
    public static class LegalDocuments
    {
        public const string DefaultTermsVersion = "2026-12-09";
        public const string DefaultPrivacyVersion = "2026-12-09";
        public const string DefaultTermsUrl = "https://after333.com/terms";
        public const string DefaultPrivacyUrl = "https://after333.com/privacy";
        public const string DefaultAccountDeletionUrl = "https://after333.com/account-deletion";

        private static ServerLegalDto _server;

        public static string TermsVersion => Pick(_server?.ResolvedTermsVersion, DefaultTermsVersion);
        public static string PrivacyVersion => Pick(_server?.ResolvedPrivacyVersion, DefaultPrivacyVersion);
        public static string TermsUrl => SafeUrl(_server?.ResolvedTermsUrl, DefaultTermsUrl);
        public static string PrivacyUrl => SafeUrl(_server?.ResolvedPrivacyUrl, DefaultPrivacyUrl);
        public static string AccountDeletionUrl => SafeUrl(_server?.ResolvedAccountDeletionUrl, DefaultAccountDeletionUrl);

        public static void ApplyServerStatus(ServerStatusResponse status)
        {
            var legal = status?.ResolvedLegal;
            if (legal != null) _server = legal;
        }

        public static void ResetForTests() => _server = null;

        public static ConsentRequestDto CreateCurrentConsent(string clientVersion) => new ConsentRequestDto
        {
            termsVersion = TermsVersion,
            privacyVersion = PrivacyVersion,
            ageConfirmed = true,
            clientVersion = clientVersion
        };

        private static string Pick(string value, string fallback) =>
            string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

        // Only https pages are opened from the app.
        private static string SafeUrl(string value, string fallback) =>
            !string.IsNullOrWhiteSpace(value) && value.Trim().StartsWith("https://", System.StringComparison.OrdinalIgnoreCase)
                ? value.Trim()
                : fallback;
    }

    // Versions this device last agreed to: pre-ticks the gate's boxes and allows the Android
    // automatic Google sign-in only after an agreement exists. The server keeps the record.
    public static class LocalConsentStore
    {
        private const string TermsKey = "Project333.Consent.TermsVersion";
        private const string PrivacyKey = "Project333.Consent.PrivacyVersion";

        public static bool HasCurrentConsent =>
            PlayerPrefs.GetString(Scoped(TermsKey), string.Empty) == LegalDocuments.TermsVersion &&
            PlayerPrefs.GetString(Scoped(PrivacyKey), string.Empty) == LegalDocuments.PrivacyVersion;

        public static void RememberCurrent()
        {
            PlayerPrefs.SetString(Scoped(TermsKey), LegalDocuments.TermsVersion);
            PlayerPrefs.SetString(Scoped(PrivacyKey), LegalDocuments.PrivacyVersion);
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Scoped(TermsKey));
            PlayerPrefs.DeleteKey(Scoped(PrivacyKey));
            PlayerPrefs.Save();
        }

        public static string TermsPlayerPrefsKey => Scoped(TermsKey);
        public static string PrivacyPlayerPrefsKey => Scoped(PrivacyKey);

        private static string Scoped(string key) => Project333ClientProfile.ToScopedPlayerPrefsKey(key);
    }
}
