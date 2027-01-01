using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using NUnit.Framework;
using Project333.Editor;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Online;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Scripting;

namespace Project333.Tests.EditMode
{
    public sealed class ReleaseClientSecurityTests
    {
        private string _tempGradleRoot;

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempGradleRoot) && Directory.Exists(_tempGradleRoot))
            {
                try
                {
                    Directory.Delete(_tempGradleRoot, recursive: true);
                }
                catch
                {
                }
            }

            _tempGradleRoot = null;
        }

        [Test]
        public void AccountHttpTransport_DisablesRedirectsAndPinsOfficialOriginInRelease()
        {
            var transportType = typeof(AccountCredentialStore).Assembly.GetType(
                "Project333.Runtime.Application.Accounts.AccountHttpTransport",
                throwOnError: true);
            var validateMethod = transportType.GetMethod(
                "ValidateRequestBeforeSend",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(validateMethod, Is.Not.Null, "AccountHttpTransport.ValidateRequestBeforeSend missing.");

            void InvokeValidate(UnityWebRequest req, bool enforceReleasePin)
            {
                try
                {
                    validateMethod.Invoke(null, new object[] { req, enforceReleasePin });
                }
                catch (TargetInvocationException ex) when (ex.InnerException != null)
                {
                    throw ex.InnerException;
                }
            }

            using (var releaseValid = new UnityWebRequest("https://api.after333.com/me", UnityWebRequest.kHttpVerbGET))
            {
                releaseValid.redirectLimit = 32;
                InvokeValidate(releaseValid, enforceReleasePin: true);
                Assert.That(releaseValid.redirectLimit, Is.EqualTo(0));
            }

            using (var devLocal = new UnityWebRequest("http://127.0.0.1:7333/me", UnityWebRequest.kHttpVerbGET))
            {
                devLocal.redirectLimit = 32;
                InvokeValidate(devLocal, enforceReleasePin: false);
                Assert.That(devLocal.redirectLimit, Is.EqualTo(0));
            }

            foreach (var badReleaseUrl in new[]
            {
                "http://api.after333.com/me",
                "http://127.0.0.1:7333/me",
                "https://evil.invalid/me",
                "https://api.after333.com:8443/me",
                "https://user:pass@api.after333.com/me",
                "https://api.after333.com/me#frag"
            })
            {
                using var request = new UnityWebRequest(badReleaseUrl, UnityWebRequest.kHttpVerbGET);
                Assert.Throws<InvalidOperationException>(
                    () => InvokeValidate(request, enforceReleasePin: true),
                    $"Expected Release pin to reject '{badReleaseUrl}'.");
            }
        }

        [Test]
        public void WebSocketBattleMessageSender_PinsOfficialWssEndpointInRelease()
        {
            Assert.DoesNotThrow(() =>
                WebSocketBattleMessageSender.ValidateEndpoint(
                    new Uri("wss://api.after333.com/battle"),
                    enforceReleasePin: true));

            Assert.DoesNotThrow(() =>
                WebSocketBattleMessageSender.ValidateEndpoint(
                    new Uri("ws://127.0.0.1:7333/battle"),
                    enforceReleasePin: false));

            foreach (var badUrl in new[]
            {
                "ws://api.after333.com/battle",
                "ws://127.0.0.1:7333/battle",
                "wss://evil.invalid/battle",
                "wss://api.after333.com:8443/battle",
                "wss://api.after333.com/not-battle",
                "wss://api.after333.com/battle?override=1",
                "wss://user@api.after333.com/battle"
            })
            {
                Assert.Throws<InvalidOperationException>(
                    () => WebSocketBattleMessageSender.ValidateEndpoint(new Uri(badUrl), enforceReleasePin: true),
                    $"Expected Release WS pin to reject '{badUrl}'.");
            }
        }

        [Test]
        public void AndroidSecurityBuildProcessor_HardensReleaseAndPreservesDevAndExistingManifestMerge()
        {
            _tempGradleRoot = Path.Combine(Path.GetTempPath(), "after333-gradle-test-" + Guid.NewGuid().ToString("N"));
            var unityLibrary = Path.Combine(_tempGradleRoot, "unityLibrary");
            var launcherMain = Path.Combine(_tempGradleRoot, "launcher", "src", "main");
            Directory.CreateDirectory(Path.Combine(unityLibrary, "src", "main"));
            Directory.CreateDirectory(launcherMain);

            const string seedManifest =
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\" xmlns:tools=\"http://schemas.android.com/tools\" package=\"com.after333.game\">\n" +
                "  <uses-permission android:name=\"android.permission.ACCESS_NETWORK_STATE\" />\n" +
                "  <application android:label=\"33OR3\" tools:replace=\"android:label\">\n" +
                "    <activity android:name=\"com.unity3d.player.UnityPlayerActivity\" android:exported=\"true\" />\n" +
                "    <meta-data android:name=\"com.google.android.gms.ads.APPLICATION_ID\" android:value=\"test\" />\n" +
                "  </application>\n" +
                "</manifest>\n";
            var launcherManifestPath = Path.Combine(launcherMain, "AndroidManifest.xml");
            File.WriteAllText(launcherManifestPath, seedManifest);

            // 1) Release build: blocks cleartext, disables backup, preserves existing activity/metadata/tools:replace.
            var patchedPath = After333AndroidSecurityBuildProcessor.ApplyAndroidSecurityConfiguration(
                unityLibrary,
                isDevelopmentBuild: false);
            Assert.That(patchedPath, Is.EqualTo(launcherManifestPath));

            var releaseConfig = File.ReadAllText(Path.Combine(launcherMain, "res", "xml", "network_security_config.xml"));
            Assert.That(releaseConfig, Does.Contain("cleartextTrafficPermitted=\"false\""));
            Assert.That(releaseConfig, Does.Not.Contain("cleartextTrafficPermitted=\"true\""));
            Assert.That(releaseConfig, Does.Not.Contain("<debug-overrides>"));

            var releaseDoc = new XmlDocument();
            releaseDoc.Load(launcherManifestPath);
            var ns = new XmlNamespaceManager(releaseDoc.NameTable);
            ns.AddNamespace("android", "http://schemas.android.com/apk/res/android");
            ns.AddNamespace("tools", "http://schemas.android.com/tools");
            var app = (XmlElement)releaseDoc.SelectSingleNode("/manifest/application");
            Assert.That(app.GetAttribute("allowBackup", "http://schemas.android.com/apk/res/android"), Is.EqualTo("false"));
            Assert.That(app.GetAttribute("networkSecurityConfig", "http://schemas.android.com/apk/res/android"), Is.EqualTo("@xml/network_security_config"));
            Assert.That(app.GetAttribute("usesCleartextTraffic", "http://schemas.android.com/apk/res/android"), Is.EqualTo("false"));
            var toolsReplace = app.GetAttribute("replace", "http://schemas.android.com/tools");
            Assert.That(toolsReplace, Does.Contain("android:label"));
            Assert.That(toolsReplace, Does.Contain("android:allowBackup"));
            Assert.That(toolsReplace, Does.Contain("android:networkSecurityConfig"));
            Assert.That(toolsReplace, Does.Contain("android:usesCleartextTraffic"));
            Assert.That(releaseDoc.SelectSingleNode("/manifest/application/activity[@android:name='com.unity3d.player.UnityPlayerActivity']", ns), Is.Not.Null);
            Assert.That(releaseDoc.SelectSingleNode("/manifest/application/meta-data[@android:name='com.google.android.gms.ads.APPLICATION_ID']", ns), Is.Not.Null);

            // 2) Development build: allows local/LAN HTTP and debug CAs, keeps allowBackup=false.
            After333AndroidSecurityBuildProcessor.ApplyAndroidSecurityConfiguration(
                unityLibrary,
                isDevelopmentBuild: true);
            var devConfig = File.ReadAllText(Path.Combine(launcherMain, "res", "xml", "network_security_config.xml"));
            Assert.That(devConfig, Does.Contain("cleartextTrafficPermitted=\"true\""));
            Assert.That(devConfig, Does.Contain("<debug-overrides>"));
            var devDoc = new XmlDocument();
            devDoc.Load(launcherManifestPath);
            var devApp = (XmlElement)devDoc.SelectSingleNode("/manifest/application");
            Assert.That(devApp.GetAttribute("allowBackup", "http://schemas.android.com/apk/res/android"), Is.EqualTo("false"));
            Assert.That(devApp.GetAttribute("usesCleartextTraffic", "http://schemas.android.com/apk/res/android"), Is.EqualTo("true"));
        }

        [Test]
        public void ProjectSettingsAndProguardAndUnitySendMessagePreserveRules_AreConfigured()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));
            var projectSettingsText = File.ReadAllText(Path.Combine(projectRoot, "ProjectSettings", "ProjectSettings.asset"));
            Assert.That(projectSettingsText, Does.Contain("insecureHttpOption: 1"));
            Assert.That(projectSettingsText, Does.Contain("useCustomProguardFile: 1"));
            Assert.That(projectSettingsText, Does.Contain("AndroidMinifyRelease: 1"));

            var proguardPath = Path.Combine(projectRoot, "Assets", "Plugins", "Android", "proguard-user.txt");
            Assert.That(File.Exists(proguardPath), Is.True);
            var proguard = File.ReadAllText(proguardPath);
            Assert.That(proguard, Does.Contain("com.unity3d.player.UnityPlayer"));
            Assert.That(proguard, Does.Contain("com.after333.security.After333SecureCredentialStore"));
            Assert.That(proguard, Does.Contain("com.after333.security.After333PlayIntegrity"));
            Assert.That(proguard, Does.Contain("com.after333.auth.After333GoogleSignIn"));
            Assert.That(proguard, Does.Contain("com.google.android.play.core.integrity.StandardIntegrityManager"));
            Assert.That(proguard, Does.Contain("androidx.credentials.**"));
            Assert.That(proguard, Does.Contain("com.unity3d.mediation.**"));

            // Verify C# UnitySendMessage targets carry [Preserve] against managed IL2CPP stripping.
            var integrityReceiverType = typeof(AccountCredentialStore).Assembly.GetType(
                "Project333.Runtime.Application.Accounts.AppIntegrityAndroidCallbackReceiver",
                throwOnError: true);
            AssertTypeAndMethodsPreserved(
                integrityReceiverType,
                "OnPlayIntegrityTokenReceived",
                "OnPlayIntegrityError");
            AssertTypeAndMethodsPreserved(
                typeof(GoogleAndroidCredentialCallbackReceiver),
                "OnGoogleIdTokenReceived",
                "OnGoogleSignInError");
        }

        [Test]
        public void RedactedPublicServerStatusJson_DeserializesCleanlyInUnityClient()
        {
            const string publicStatusJson =
                "{" +
                "\"Name\":\"33OR3 PvP Server\"," +
                "\"Status\":\"Ok\"," +
                "\"ServerTimeUtc\":\"2027-01-01T12:00:00Z\"," +
                "\"PublicUrl\":\"https://api.after333.com\"," +
                "\"Database\":{\"Status\":\"Ok\",\"Configured\":true,\"Reachable\":true}," +
                "\"Cards\":{\"Status\":\"Ok\",\"CardCount\":129}," +
                "\"Notice\":{\"Message\":\"Scheduled check\",\"EndsAtUtc\":\"2027-01-02T00:00:00Z\"}," +
                "\"Legal\":{\"TermsVersion\":\"2026-12-09\",\"PrivacyVersion\":\"2026-12-09\",\"TermsUrl\":\"https://after333.com/terms\",\"PrivacyUrl\":\"https://after333.com/privacy\"}," +
                "\"Deployment\":{\"Status\":\"Ok\",\"Ready\":true}," +
                "\"AppIntegrity\":{\"Enabled\":true,\"Mode\":\"observe_only\",\"Provider\":\"google_play_integrity_standard\",\"CloudProjectNumber\":\"987654321012\"}," +
                "\"PvP\":{\"ReconnectGraceSeconds\":70,\"InterruptedBattlePolicy\":\"cancel_without_result\"}," +
                "\"ClientCompatibility\":{\"RequiredClientVersion\":\"0.1.0-dev\",\"RecommendedClientVersion\":\"0.1.0-dev\",\"CardDefinitionVersion\":\"2027-01-01\",\"VersionEnforcementEnabled\":true}," +
                "\"Authentication\":{\"Google\":{\"Configured\":true,\"DesktopCodeExchangeConfigured\":true}}," +
                "\"RateLimits\":{\"Enabled\":true}" +
                "}";

            var parsed = JsonUtility.FromJson<ServerStatusResponse>(publicStatusJson);
            Assert.That(parsed, Is.Not.Null);
            Assert.That(parsed.ResolvedStatus, Is.EqualTo("Ok"));
            Assert.That(parsed.ResolvedDatabase.ResolvedStatus, Is.EqualTo("Ok"));
            Assert.That(parsed.ResolvedDatabase.ResolvedConfigured, Is.True);
            Assert.That(parsed.ResolvedDatabase.ResolvedReachable, Is.True);
            Assert.That(parsed.ResolvedCards.ResolvedCardCount, Is.EqualTo(129));
            Assert.That(parsed.ResolvedDeployment.ResolvedReady, Is.True);
            Assert.That(parsed.ResolvedNotice.ResolvedMessage, Is.EqualTo("Scheduled check"));
            Assert.That(parsed.ResolvedAppIntegrity.ResolvedEnabled, Is.True);
            Assert.That(parsed.ResolvedAppIntegrity.ResolvedCloudProjectNumber, Is.EqualTo("987654321012"));
            Assert.That(parsed.ResolvedClientCompatibility.ResolvedRequiredClientVersion, Is.EqualTo("0.1.0-dev"));
            Assert.That(parsed.ResolvedAuthentication.ResolvedGoogle.ResolvedConfigured, Is.True);
            Assert.That(parsed.ResolvedAuthentication.ResolvedGoogle.ResolvedDesktopCodeExchangeConfigured, Is.True);
        }

        private static void AssertTypeAndMethodsPreserved(Type type, params string[] methodNames)
        {
            Assert.That(
                type.GetCustomAttributes(typeof(PreserveAttribute), inherit: false).Any(),
                Is.True,
                $"{type.Name} must have [Preserve].");

            foreach (var methodName in methodNames)
            {
                var method = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null, $"{type.Name}.{methodName} missing.");
                Assert.That(
                    method.GetCustomAttributes(typeof(PreserveAttribute), inherit: false).Any(),
                    Is.True,
                    $"{type.Name}.{methodName} must have [Preserve].");
            }
        }
    }
}
