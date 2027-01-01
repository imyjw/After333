using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation;

namespace Project333.Tests.EditMode
{
    public sealed class Project333ServerEndpointSettingsTests
    {
        [TestCase(null, true, Project333ServerEndpointSettings.LocalHttpUrl)]
        [TestCase("", false, Project333ServerEndpointSettings.PublicHttpUrl)]
        [TestCase(Project333ServerEndpointSettings.LocalHttpUrl, true, Project333ServerEndpointSettings.LocalHttpUrl)]
        [TestCase(Project333ServerEndpointSettings.LocalHttpUrl, false, Project333ServerEndpointSettings.PublicHttpUrl)]
        [TestCase("http://localhost:7333/", false, Project333ServerEndpointSettings.PublicHttpUrl)]
        [TestCase("https://staging.after333.com/", false, "https://staging.after333.com")]
        public void ResolveEnvironmentHttpUrl_UsesExpectedEnvironmentDefault(
            string inspectorUrl,
            bool isEditor,
            string expected)
        {
            var resolved = Project333ServerEndpointSettings.ResolveEnvironmentHttpUrl(inspectorUrl, isEditor);

            Assert.That(resolved, Is.EqualTo(expected));
        }

        [TestCase(null, true, Project333ServerEndpointSettings.LocalBattleWebSocketUrl)]
        [TestCase("", false, Project333ServerEndpointSettings.PublicBattleWebSocketUrl)]
        [TestCase(Project333ServerEndpointSettings.LocalBattleWebSocketUrl, false, Project333ServerEndpointSettings.PublicBattleWebSocketUrl)]
        [TestCase(Project333ServerEndpointSettings.LocalHttpUrl, false, Project333ServerEndpointSettings.PublicBattleWebSocketUrl)]
        [TestCase("ws://192.168.0.10:7333", false, "ws://192.168.0.10:7333/battle")]
        public void ResolveEnvironmentBattleWebSocketUrl_UsesExpectedEnvironmentDefault(
            string inspectorUrl,
            bool isEditor,
            string expected)
        {
            var resolved = Project333ServerEndpointSettings.ResolveEnvironmentBattleWebSocketUrl(inspectorUrl, isEditor);

            Assert.That(resolved, Is.EqualTo(expected));
        }

        [Test]
        public void DeriveBattleWebSocketUrl_PublicHttpsUrl_UsesSecureWebSocket()
        {
            var resolved = Project333ServerEndpointSettings.DeriveBattleWebSocketUrl(
                Project333ServerEndpointSettings.PublicHttpUrl);

            Assert.That(resolved, Is.EqualTo(Project333ServerEndpointSettings.PublicBattleWebSocketUrl));
        }

        [Test]
        public void ReleaseLock_IgnoresCommandLinePlayerPrefsAndInspectorOverrides()
        {
            var httpResolved = Project333ServerEndpointSettings.ResolveHttpUrl(
                inspectorUrl: "http://evil.invalid:7333",
                allowOverrides: false,
                isEditor: false,
                commandLineOverride: "https://attacker.invalid",
                savedPlayerPrefsOverride: "http://192.168.0.99:7333");

            Assert.That(httpResolved, Is.EqualTo(Project333ServerEndpointSettings.PublicHttpUrl));

            var wsResolved = Project333ServerEndpointSettings.ResolveBattleWebSocketUrl(
                inspectorUrl: "ws://evil.invalid:7333/battle",
                allowOverrides: false,
                isEditor: false,
                commandLineWebSocketOverride: "wss://attacker.invalid/battle",
                commandLineHttpOverride: "https://attacker.invalid",
                savedWebSocketOverride: "ws://192.168.0.99:7333/battle",
                savedHttpOverride: "http://192.168.0.99:7333");

            Assert.That(wsResolved, Is.EqualTo(Project333ServerEndpointSettings.PublicBattleWebSocketUrl));
            Assert.That(Project333ClientProfile.GetServerUrlOverride(allowOverrides: false), Is.Empty);
            Assert.That(Project333ClientProfile.GetBattleWebSocketUrlOverride(allowOverrides: false), Is.Empty);
        }

        [Test]
        public void DevelopmentOverrides_PreserveCommandLineThenPlayerPrefsThenInspectorPrecedence()
        {
            Assert.That(
                Project333ServerEndpointSettings.ResolveHttpUrl(
                    "http://127.0.0.1:7333",
                    allowOverrides: true,
                    isEditor: false,
                    commandLineOverride: "http://10.0.2.2:7333/",
                    savedPlayerPrefsOverride: "http://192.168.0.10:7333"),
                Is.EqualTo("http://10.0.2.2:7333"));

            Assert.That(
                Project333ServerEndpointSettings.ResolveHttpUrl(
                    "http://127.0.0.1:7333",
                    allowOverrides: true,
                    isEditor: false,
                    commandLineOverride: "",
                    savedPlayerPrefsOverride: "http://192.168.0.10:7333/"),
                Is.EqualTo("http://192.168.0.10:7333"));

            Assert.That(
                Project333ServerEndpointSettings.ResolveBattleWebSocketUrl(
                    "ws://127.0.0.1:7333/battle",
                    allowOverrides: true,
                    isEditor: false,
                    commandLineWebSocketOverride: "",
                    commandLineHttpOverride: "http://192.168.0.10:7333",
                    savedWebSocketOverride: "",
                    savedHttpOverride: ""),
                Is.EqualTo("ws://192.168.0.10:7333/battle"));
        }

        [Test]
        public void EndpointValidation_BlocksNonOfficialAndCleartextInRelease_AllowsLocalInDevelopment()
        {
            Assert.That(Project333ServerEndpointSettings.IsAllowedHttpEndpoint("https://api.after333.com/me", enforceReleasePin: true), Is.True);
            Assert.That(Project333ServerEndpointSettings.IsAllowedHttpEndpoint("https://api.after333.com:443/server/status", enforceReleasePin: true), Is.True);
            Assert.That(Project333ServerEndpointSettings.IsAllowedHttpEndpoint("http://api.after333.com/me", enforceReleasePin: true), Is.False);
            Assert.That(Project333ServerEndpointSettings.IsAllowedHttpEndpoint("https://api.after333.com:8443/me", enforceReleasePin: true), Is.False);
            Assert.That(Project333ServerEndpointSettings.IsAllowedHttpEndpoint("https://api.after333.com.evil.invalid/me", enforceReleasePin: true), Is.False);
            Assert.That(Project333ServerEndpointSettings.IsAllowedHttpEndpoint("https://user@api.after333.com/me", enforceReleasePin: true), Is.False);
            Assert.That(Project333ServerEndpointSettings.IsAllowedHttpEndpoint("http://127.0.0.1:7333/me", enforceReleasePin: true), Is.False);
            Assert.That(Project333ServerEndpointSettings.IsAllowedHttpEndpoint("http://127.0.0.1:7333/me", enforceReleasePin: false), Is.True);

            Assert.That(Project333ServerEndpointSettings.IsAllowedBattleWebSocketEndpoint("wss://api.after333.com/battle", enforceReleasePin: true), Is.True);
            Assert.That(Project333ServerEndpointSettings.IsAllowedBattleWebSocketEndpoint("ws://api.after333.com/battle", enforceReleasePin: true), Is.False);
            Assert.That(Project333ServerEndpointSettings.IsAllowedBattleWebSocketEndpoint("wss://api.after333.com/other", enforceReleasePin: true), Is.False);
            Assert.That(Project333ServerEndpointSettings.IsAllowedBattleWebSocketEndpoint("wss://api.after333.com/battle?token=x", enforceReleasePin: true), Is.False);
            Assert.That(Project333ServerEndpointSettings.IsAllowedBattleWebSocketEndpoint("wss://evil.invalid/battle", enforceReleasePin: true), Is.False);
            Assert.That(Project333ServerEndpointSettings.IsAllowedBattleWebSocketEndpoint("ws://127.0.0.1:7333/battle", enforceReleasePin: false), Is.True);
        }
    }
}
