// Substitutes for Unity-only dependencies of the linked account transport.
namespace Project333.Runtime.Presentation.Localization
{
    internal static class After333Localization
    {
        public static string T(string key, string fallback = null) => fallback ?? key;
        public static string Tf(string key, params object[] args) => key;
    }
}

namespace Project333.Runtime.Application.Accounts
{
    internal class RefreshAuthRequest { public string RefreshToken; }
    static partial class AccountSessionState
    {
        public const string SessionReplacedCode = "session_replaced";
        public const string SessionReplacedMessage = "Session replaced.";
        public static bool IsCurrentCredential(string url, string token, string refresh) =>
            IsAuthenticated && !string.IsNullOrEmpty(token) && token == SessionToken;
        public static bool TryHandleSessionReplacement(string url, string token, string refresh)
        {
            if (!IsCurrentCredential(url, token, refresh)) return false;
            SessionToken = null;
            return true;
        }
    }
}
