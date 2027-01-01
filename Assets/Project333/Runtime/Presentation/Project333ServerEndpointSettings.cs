using UnityEngine;
using Project333.Runtime.Application.Accounts;

namespace Project333.Runtime.Presentation
{
    public static class Project333ServerEndpointSettings
    {
        public const string LocalHttpUrl = "http://127.0.0.1:7333";
        public const string PublicHttpUrl = "https://api.after333.com";
        public const string LocalBattleWebSocketUrl = "ws://127.0.0.1:7333/battle";
        public const string PublicBattleWebSocketUrl = "wss://api.after333.com/battle";

        // Keep the original constants for compatibility with existing scene builders and tools.
        public const string DefaultHttpUrl = LocalHttpUrl;
        public const string DefaultBattleWebSocketUrl = LocalBattleWebSocketUrl;
        public const string OfficialServerHost = "api.after333.com";
        public const string OfficialBattleWebSocketPath = "/battle";
        public const string HttpUrlPlayerPrefsKey = "Project333.Server.HttpUrl";
        public const string BattleWebSocketUrlPlayerPrefsKey = "Project333.Server.BattleWebSocketUrl";

        public static bool AllowsDevelopmentEndpointOverrides
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return true;
#else
                return false;
#endif
            }
        }

        public static bool IsReleaseBuildEndpointLocked => !AllowsDevelopmentEndpointOverrides;

        public static string ResolveHttpUrl(string inspectorUrl)
        {
            if (!AllowsDevelopmentEndpointOverrides)
            {
                return PublicHttpUrl;
            }

            return ResolveHttpUrl(
                inspectorUrl,
                allowOverrides: true,
                isEditor: UsesEditorDefaults,
                commandLineOverride: Project333ClientProfile.GetServerUrlOverride(allowOverrides: true),
                savedPlayerPrefsOverride: PlayerPrefs.GetString(ScopedKey(HttpUrlPlayerPrefsKey), string.Empty));
        }

        public static string ResolveHttpUrl(
            string inspectorUrl,
            bool allowOverrides,
            bool isEditor,
            string commandLineOverride,
            string savedPlayerPrefsOverride)
        {
            if (!allowOverrides)
            {
                return PublicHttpUrl;
            }

            if (!string.IsNullOrWhiteSpace(commandLineOverride))
            {
                return NormalizeHttpUrl(commandLineOverride);
            }

            if (!string.IsNullOrWhiteSpace(savedPlayerPrefsOverride))
            {
                return NormalizeHttpUrl(savedPlayerPrefsOverride);
            }

            return ResolveEnvironmentHttpUrl(inspectorUrl, isEditor);
        }

        public static string ResolveBattleWebSocketUrl(string inspectorUrl)
        {
            if (!AllowsDevelopmentEndpointOverrides)
            {
                return PublicBattleWebSocketUrl;
            }

            return ResolveBattleWebSocketUrl(
                inspectorUrl,
                allowOverrides: true,
                isEditor: UsesEditorDefaults,
                commandLineWebSocketOverride: Project333ClientProfile.GetBattleWebSocketUrlOverride(allowOverrides: true),
                commandLineHttpOverride: Project333ClientProfile.GetServerUrlOverride(allowOverrides: true),
                savedWebSocketOverride: PlayerPrefs.GetString(ScopedKey(BattleWebSocketUrlPlayerPrefsKey), string.Empty),
                savedHttpOverride: PlayerPrefs.GetString(ScopedKey(HttpUrlPlayerPrefsKey), string.Empty));
        }

        public static string ResolveBattleWebSocketUrl(
            string inspectorUrl,
            bool allowOverrides,
            bool isEditor,
            string commandLineWebSocketOverride,
            string commandLineHttpOverride,
            string savedWebSocketOverride,
            string savedHttpOverride)
        {
            if (!allowOverrides)
            {
                return PublicBattleWebSocketUrl;
            }

            if (!string.IsNullOrWhiteSpace(commandLineWebSocketOverride))
            {
                return NormalizeBattleWebSocketUrl(commandLineWebSocketOverride);
            }

            if (!string.IsNullOrWhiteSpace(commandLineHttpOverride))
            {
                return DeriveBattleWebSocketUrl(commandLineHttpOverride);
            }

            if (!string.IsNullOrWhiteSpace(savedWebSocketOverride))
            {
                return NormalizeBattleWebSocketUrl(savedWebSocketOverride);
            }

            if (!string.IsNullOrWhiteSpace(savedHttpOverride))
            {
                return DeriveBattleWebSocketUrl(savedHttpOverride);
            }

            return ResolveEnvironmentBattleWebSocketUrl(inspectorUrl, isEditor);
        }

        public static bool IsAllowedHttpEndpoint(string requestUrl)
        {
            return IsAllowedHttpEndpoint(requestUrl, IsReleaseBuildEndpointLocked);
        }

        public static bool IsAllowedHttpEndpoint(string requestUrl, bool enforceReleasePin)
        {
            if (string.IsNullOrWhiteSpace(requestUrl) ||
                !System.Uri.TryCreate(requestUrl.Trim(), System.UriKind.Absolute, out var uri))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment))
            {
                return false;
            }

            var isHttps = string.Equals(uri.Scheme, "https", System.StringComparison.OrdinalIgnoreCase);
            var isHttp = string.Equals(uri.Scheme, "http", System.StringComparison.OrdinalIgnoreCase);
            if (!isHttps && !isHttp)
            {
                return false;
            }

            if (!enforceReleasePin)
            {
                return true;
            }

            return isHttps &&
                   string.Equals(uri.Host, OfficialServerHost, System.StringComparison.OrdinalIgnoreCase) &&
                   uri.IsDefaultPort;
        }

        public static bool IsAllowedBattleWebSocketEndpoint(string requestUrl)
        {
            return IsAllowedBattleWebSocketEndpoint(requestUrl, IsReleaseBuildEndpointLocked);
        }

        public static bool IsAllowedBattleWebSocketEndpoint(string requestUrl, bool enforceReleasePin)
        {
            if (string.IsNullOrWhiteSpace(requestUrl) ||
                !System.Uri.TryCreate(requestUrl.Trim(), System.UriKind.Absolute, out var uri))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment))
            {
                return false;
            }

            var isWss = string.Equals(uri.Scheme, "wss", System.StringComparison.OrdinalIgnoreCase);
            var isWs = string.Equals(uri.Scheme, "ws", System.StringComparison.OrdinalIgnoreCase);
            if (!isWss && !isWs)
            {
                return false;
            }

            if (!enforceReleasePin)
            {
                return true;
            }

            return isWss &&
                   string.Equals(uri.Host, OfficialServerHost, System.StringComparison.OrdinalIgnoreCase) &&
                   uri.IsDefaultPort &&
                   string.Equals(uri.AbsolutePath.TrimEnd('/'), OfficialBattleWebSocketPath, System.StringComparison.OrdinalIgnoreCase) &&
                   string.IsNullOrEmpty(uri.Query);
        }

        public static string ResolveEnvironmentHttpUrl(string inspectorUrl, bool isEditor)
        {
            var environmentDefault = isEditor ? LocalHttpUrl : PublicHttpUrl;
            if (string.IsNullOrWhiteSpace(inspectorUrl))
            {
                return environmentDefault;
            }

            var normalizedUrl = NormalizeHttpUrl(inspectorUrl);
            return !isEditor && IsLegacyLocalHttpDefault(normalizedUrl)
                ? PublicHttpUrl
                : normalizedUrl;
        }

        public static string ResolveEnvironmentBattleWebSocketUrl(string inspectorUrl, bool isEditor)
        {
            var environmentDefault = isEditor ? LocalBattleWebSocketUrl : PublicBattleWebSocketUrl;
            if (string.IsNullOrWhiteSpace(inspectorUrl))
            {
                return environmentDefault;
            }

            var normalizedUrl = NormalizeBattleWebSocketUrl(inspectorUrl);
            return !isEditor && IsLegacyLocalBattleWebSocketDefault(normalizedUrl)
                ? PublicBattleWebSocketUrl
                : normalizedUrl;
        }

        public static void SaveHttpUrlOverride(string httpUrl)
        {
            if (!AllowsDevelopmentEndpointOverrides)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(httpUrl))
            {
                PlayerPrefs.DeleteKey(ScopedKey(HttpUrlPlayerPrefsKey));
            }
            else
            {
                PlayerPrefs.SetString(ScopedKey(HttpUrlPlayerPrefsKey), NormalizeHttpUrl(httpUrl));
            }

            PlayerPrefs.Save();
        }

        public static void SaveBattleWebSocketUrlOverride(string webSocketUrl)
        {
            if (!AllowsDevelopmentEndpointOverrides)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(webSocketUrl))
            {
                PlayerPrefs.DeleteKey(ScopedKey(BattleWebSocketUrlPlayerPrefsKey));
            }
            else
            {
                PlayerPrefs.SetString(ScopedKey(BattleWebSocketUrlPlayerPrefsKey), NormalizeBattleWebSocketUrl(webSocketUrl));
            }

            PlayerPrefs.Save();
        }

        public static void ClearOverrides()
        {
            if (!AllowsDevelopmentEndpointOverrides)
            {
                return;
            }

            PlayerPrefs.DeleteKey(ScopedKey(HttpUrlPlayerPrefsKey));
            PlayerPrefs.DeleteKey(ScopedKey(BattleWebSocketUrlPlayerPrefsKey));
            PlayerPrefs.Save();
        }

        public static string DeriveBattleWebSocketUrl(string httpUrl)
        {
            var normalizedHttpUrl = NormalizeHttpUrl(httpUrl);
            if (normalizedHttpUrl.StartsWith("https://", System.StringComparison.OrdinalIgnoreCase))
            {
                return EnsureBattlePath("wss://" + normalizedHttpUrl.Substring("https://".Length));
            }

            if (normalizedHttpUrl.StartsWith("http://", System.StringComparison.OrdinalIgnoreCase))
            {
                return EnsureBattlePath("ws://" + normalizedHttpUrl.Substring("http://".Length));
            }

            return DefaultBattleWebSocketUrl;
        }

        private static string NormalizeHttpUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return DefaultHttpUrl;
            }

            return url.Trim().TrimEnd('/');
        }

        private static string NormalizeBattleWebSocketUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return DefaultBattleWebSocketUrl;
            }

            var normalizedUrl = url.Trim().TrimEnd('/');
            if (normalizedUrl.StartsWith("https://", System.StringComparison.OrdinalIgnoreCase) ||
                normalizedUrl.StartsWith("http://", System.StringComparison.OrdinalIgnoreCase))
            {
                return DeriveBattleWebSocketUrl(normalizedUrl);
            }

            return EnsureBattlePath(normalizedUrl);
        }

        private static string EnsureBattlePath(string webSocketUrl)
        {
            if (string.IsNullOrWhiteSpace(webSocketUrl))
            {
                return DefaultBattleWebSocketUrl;
            }

            var normalizedUrl = webSocketUrl.Trim().TrimEnd('/');
            return normalizedUrl.EndsWith("/battle", System.StringComparison.OrdinalIgnoreCase)
                ? normalizedUrl
                : normalizedUrl + "/battle";
        }

        private static string ScopedKey(string baseKey)
        {
            return Project333ClientProfile.ToScopedPlayerPrefsKey(baseKey);
        }

        private static bool IsLegacyLocalHttpDefault(string url)
        {
            return string.Equals(url, LocalHttpUrl, System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(url, "http://localhost:7333", System.StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLegacyLocalBattleWebSocketDefault(string url)
        {
            return string.Equals(url, LocalBattleWebSocketUrl, System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(url, "ws://localhost:7333/battle", System.StringComparison.OrdinalIgnoreCase);
        }

        private static bool UsesEditorDefaults
        {
            get
            {
#if UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }
    }
}
