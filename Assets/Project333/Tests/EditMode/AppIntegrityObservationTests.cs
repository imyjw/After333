using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class AppIntegrityObservationTests
    {
        [SetUp]
        public void SetUp()
        {
            AppIntegrityObservationCoordinator.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            AppIntegrityObservationCoordinator.ResetForTests();
        }

        [Test]
        public void DefaultPolicy_IsDisabled_WithZeroProviderCallsOrDelay()
        {
            var fake = new FakeIntegrityProvider();
            AppIntegrityObservationCoordinator.SetProviderForTests(fake);

            Assert.That(AppIntegrityObservationCoordinator.IsEnabled, Is.False);
            Assert.That(AppIntegrityObservationCoordinator.CurrentPolicy.Mode, Is.EqualTo("observe_only"));

            var attestation = AppIntegrityObservationCoordinator
                .PrepareForFirstRunStartAsync("11111111-2222-3333-4444-555555555555", "session-token-1", CancellationToken.None)
                .GetAwaiter()
                .GetResult();

            Assert.That(attestation, Is.Null);
            Assert.That(fake.CallCount, Is.EqualTo(0));
            Assert.That(AppIntegrityObservationCoordinator.TotalAttemptsInProcess, Is.EqualTo(0));
        }

        [Test]
        public void ServerStatusParsing_AppliesEnabledAndDisabledCleanly()
        {
            var enabledJson = "{\"appIntegrity\":{\"enabled\":true,\"mode\":\"observe_only\",\"provider\":\"google_play_integrity_standard\",\"cloudProjectNumber\":\"987654321012\"}}";
            var enabledStatus = JsonUtility.FromJson<ServerStatusResponse>(enabledJson);
            AppIntegrityObservationCoordinator.ApplyServerStatus(enabledStatus.ResolvedAppIntegrity);

            Assert.That(AppIntegrityObservationCoordinator.IsEnabled, Is.True);
            Assert.That(AppIntegrityObservationCoordinator.CurrentPolicy.CloudProjectNumber, Is.EqualTo(987654321012L));
            Assert.That(AppIntegrityObservationCoordinator.CurrentPolicy.Mode, Is.EqualTo("observe_only"));

            var disabledJson = "{\"appIntegrity\":{\"enabled\":false,\"mode\":\"observe_only\",\"provider\":\"google_play_integrity_standard\"}}";
            var disabledStatus = JsonUtility.FromJson<ServerStatusResponse>(disabledJson);
            AppIntegrityObservationCoordinator.ApplyServerStatus(disabledStatus.ResolvedAppIntegrity);

            Assert.That(AppIntegrityObservationCoordinator.IsEnabled, Is.False);
            Assert.That(AppIntegrityObservationCoordinator.CurrentPolicy.CloudProjectNumber, Is.EqualTo(0L));

            AppIntegrityObservationCoordinator.ApplyServerStatus(null);
            Assert.That(AppIntegrityObservationCoordinator.IsEnabled, Is.False);
        }

        [Test]
        public void FirstRunStartOnly_CapsAtOneAttemptPerLoginSession_AndResetsOnNewSession()
        {
            var fake = new FakeIntegrityProvider
            {
                NextResultFactory = (projectNumber, hash, nonce) =>
                    AppIntegrityTokenResult.Available("android", nonce, "synthetic-token-1")
            };
            AppIntegrityObservationCoordinator.SetProviderForTests(fake);
            AppIntegrityObservationCoordinator.SetPolicyForTests(new AppIntegrityServerPolicy(true, 123456789L, "observe_only"));

            const string accountId = "11111111-2222-3333-4444-555555555555";
            const string sessionToken = "session-alpha";

            var first = AppIntegrityObservationCoordinator
                .PrepareForFirstRunStartAsync(accountId, sessionToken, CancellationToken.None)
                .GetAwaiter()
                .GetResult();
            Assert.That(first, Is.Not.Null);
            Assert.That(first.Platform, Is.EqualTo("android"));
            Assert.That(first.ClientStatus, Is.EqualTo("available"));
            Assert.That(first.IntegrityToken, Is.EqualTo("synthetic-token-1"));
            Assert.That(first.RequestNonce, Is.Not.Empty);
            Assert.That(fake.CallCount, Is.EqualTo(1));
            Assert.That(fake.LastCloudProjectNumber, Is.EqualTo(123456789L));
            Assert.That(fake.LastRequestHash, Is.EqualTo(AppIntegrityRequestHash.Compute(accountId, AppIntegrityRequestHash.RunStartAction, first.RequestNonce)));

            // Second run start in the same login session must NOT re-trigger Play Integrity.
            var second = AppIntegrityObservationCoordinator
                .PrepareForFirstRunStartAsync(accountId, sessionToken, CancellationToken.None)
                .GetAwaiter()
                .GetResult();
            Assert.That(second, Is.Null);
            Assert.That(fake.CallCount, Is.EqualTo(1));

            // Session change (re-login / session replacement / account switch) allows 1 observation in the new session.
            AppIntegrityObservationCoordinator.NotifySessionChanged();
            var afterRelogin = AppIntegrityObservationCoordinator
                .PrepareForFirstRunStartAsync(accountId, "session-beta", CancellationToken.None)
                .GetAwaiter()
                .GetResult();
            Assert.That(afterRelogin, Is.Not.Null);
            Assert.That(fake.CallCount, Is.EqualTo(2));
        }

        [Test]
        public void TutorialRuntimeIsolation_NeverTriggersPlayIntegrity()
        {
            var fake = new FakeIntegrityProvider();
            AppIntegrityObservationCoordinator.SetProviderForTests(fake);
            AppIntegrityObservationCoordinator.SetPolicyForTests(new AppIntegrityServerPolicy(true, 123456789L, "observe_only"));

            TutorialRuntimeIsolation.RequestEntry();
            try
            {
                var result = AppIntegrityObservationCoordinator
                    .PrepareForFirstRunStartAsync("11111111-2222-3333-4444-555555555555", "session-tut", CancellationToken.None)
                    .GetAwaiter()
                    .GetResult();
                Assert.That(result, Is.Null);
                Assert.That(fake.CallCount, Is.EqualTo(0));
            }
            finally
            {
                TutorialRuntimeIsolation.CancelEntry();
            }
        }

        [Test]
        public void ProviderErrors_AndNonAndroidEditor_NeverThrowOrBlockRunStart()
        {
            // 1) Default AndroidPlayIntegrityProvider in Editor returns Unsupported cleanly.
            var defaultProvider = new AndroidPlayIntegrityProvider();
            Assert.That(defaultProvider.IsSupported, Is.False);
            var editorResult = defaultProvider
                .RequestTokenAsync(12345L, "hash", "nonce_editor_1", CancellationToken.None)
                .GetAwaiter()
                .GetResult();
            Assert.That(editorResult.Status, Is.EqualTo(AppIntegrityClientStatus.Unsupported));
            Assert.That(editorResult.Platform, Is.EqualTo("editor"));
            Assert.That(editorResult.ErrorCode, Is.EqualTo("non_android_platform"));

            // 2) Bridge error code mapping distinguishes unsupported, offline/quota, timeout, unavailable, failed.
            Assert.That(AndroidPlayIntegrityProvider.MapBridgeError("android", "n", "sdk_not_installed").Status, Is.EqualTo(AppIntegrityClientStatus.Unsupported));
            Assert.That(AndroidPlayIntegrityProvider.MapBridgeError("android", "n", "api_not_available").Status, Is.EqualTo(AppIntegrityClientStatus.Unsupported));
            Assert.That(AndroidPlayIntegrityProvider.MapBridgeError("android", "n", "network_error").Status, Is.EqualTo(AppIntegrityClientStatus.QuotaOrOffline));
            Assert.That(AndroidPlayIntegrityProvider.MapBridgeError("android", "n", "too_many_requests").Status, Is.EqualTo(AppIntegrityClientStatus.QuotaOrOffline));
            Assert.That(AndroidPlayIntegrityProvider.MapBridgeError("android", "n", "client_timeout").Status, Is.EqualTo(AppIntegrityClientStatus.TimedOut));
            Assert.That(AndroidPlayIntegrityProvider.MapBridgeError("android", "n", "cloud_project_number_invalid").Status, Is.EqualTo(AppIntegrityClientStatus.Unavailable));
            Assert.That(AndroidPlayIntegrityProvider.MapBridgeError("android", "n", "native_exception").Status, Is.EqualTo(AppIntegrityClientStatus.Failed));

            // 3) Throwing provider is caught and converted to a non-blocking failed attestation DTO (retry still capped at 1).
            var throwingFake = new FakeIntegrityProvider { ThrowException = true };
            AppIntegrityObservationCoordinator.SetProviderForTests(throwingFake);
            AppIntegrityObservationCoordinator.SetPolicyForTests(new AppIntegrityServerPolicy(true, 123456789L, "observe_only"));

            var failedDto = AppIntegrityObservationCoordinator
                .PrepareForFirstRunStartAsync("11111111-2222-3333-4444-555555555555", "session-err", CancellationToken.None)
                .GetAwaiter()
                .GetResult();
            Assert.That(failedDto, Is.Not.Null);
            Assert.That(failedDto.ClientStatus, Is.EqualTo("failed"));
            Assert.That(failedDto.ClientErrorCode, Is.EqualTo("coordinator_exception"));
            Assert.That(failedDto.IntegrityToken, Is.Empty);

            // Retry cap ensures subsequent call does not hammer the broken provider in the same session.
            var secondDto = AppIntegrityObservationCoordinator
                .PrepareForFirstRunStartAsync("11111111-2222-3333-4444-555555555555", "session-err", CancellationToken.None)
                .GetAwaiter()
                .GetResult();
            Assert.That(secondDto, Is.Null);
            Assert.That(throwingFake.CallCount, Is.EqualTo(1));
        }

        [Test]
        public void RequestHash_ProducesDeterministicBase64UrlSha256_MatchingServerContract()
        {
            var upper = AppIntegrityRequestHash.Compute("11111111-2222-3333-4444-555555555555".ToUpperInvariant(), "RUNS.START", "nonce_abc_12345");
            var lower = AppIntegrityRequestHash.Compute("11111111-2222-3333-4444-555555555555", "runs.start", "nonce_abc_12345");
            var differentNonce = AppIntegrityRequestHash.Compute("11111111-2222-3333-4444-555555555555", "runs.start", "nonce_xyz_99999");

            Assert.That(upper, Is.EqualTo(lower));
            Assert.That(upper, Is.EqualTo("s4k3WFpLpskYQZxoYwTzA5gsTa3JCAjl19MS9kh-8Bw"));
            Assert.That(upper.Length, Is.EqualTo(43));
            Assert.That(upper.Contains("+") || upper.Contains("/") || upper.Contains("="), Is.False);
            Assert.That(upper, Is.Not.EqualTo(differentNonce));

            var nonce = AppIntegrityRequestHash.GenerateNonce();
            Assert.That(nonce.Length, Is.EqualTo(32));
        }

        [Test]
        public void ClientProtectionGuards_MobileUsesSecureStorage_AndDevLogsAreConditional()
        {
            Assert.That(
                AccountCredentialStore.ResolveStorageKindForPlatform(isAndroidPlayer: true, isIosPlayer: false, isEditor: false),
                Is.EqualTo(AccountCredentialStorageKind.AndroidKeystore));
            Assert.That(
                AccountCredentialStore.ResolveStorageKindForPlatform(isAndroidPlayer: false, isIosPlayer: true, isEditor: false),
                Is.EqualTo(AccountCredentialStorageKind.IosKeychain));
            Assert.That(
                AccountCredentialStore.ResolveStorageKindForPlatform(isAndroidPlayer: true, isIosPlayer: false, isEditor: true),
                Is.EqualTo(AccountCredentialStorageKind.PlayerPrefsDevelopment));
            Assert.That(
                AccountCredentialStore.ResolveStorageKindForPlatform(isAndroidPlayer: false, isIosPlayer: false, isEditor: false),
                Is.EqualTo(AccountCredentialStorageKind.PlayerPrefsDevelopment));

            // Verify ClientSecurityLog.LogDev is conditionally compiled ONLY for UNITY_EDITOR and DEVELOPMENT_BUILD.
            var logDevMethod = typeof(ClientSecurityLog).GetMethod(nameof(ClientSecurityLog.LogDev), BindingFlags.Public | BindingFlags.Static);
            Assert.That(logDevMethod, Is.Not.Null);
            var conditionals = logDevMethod
                .GetCustomAttributes(typeof(ConditionalAttribute), inherit: false)
                .Cast<ConditionalAttribute>()
                .Select(a => a.ConditionString)
                .ToArray();
            Assert.That(conditionals, Does.Contain("UNITY_EDITOR"));
            Assert.That(conditionals, Does.Contain("DEVELOPMENT_BUILD"));
            Assert.That(conditionals.Length, Is.EqualTo(2));
        }

        [Test]
        public void CancelledRunStart_DiscardsLateNativeSuccess()
        {
            using var cancelled = new CancellationTokenSource();
            var provider = new FakeIntegrityProvider
            {
                NextResultFactory = (number, hash, nonce) =>
                {
                    cancelled.Cancel();
                    return AppIntegrityTokenResult.Available("android", nonce, "stale");
                }
            };
            AppIntegrityObservationCoordinator.SetProviderForTests(provider);
            AppIntegrityObservationCoordinator.SetPolicyForTests(new AppIntegrityServerPolicy(true, 123456789L, "observe_only"));
            var task = AppIntegrityObservationCoordinator.PrepareForFirstRunStartAsync(
                "11111111-2222-3333-4444-555555555555", "session-alpha", cancelled.Token);
            Assert.That(provider.CallCount, Is.EqualTo(1));
            Assert.That(task.IsCanceled, Is.True);
        }

        private sealed class FakeIntegrityProvider : IAppIntegrityProvider
        {
            public string PlatformName => "android";
            public bool IsSupported => true;
            public int CallCount { get; private set; }
            public long LastCloudProjectNumber { get; private set; }
            public string LastRequestHash { get; private set; }
            public bool ThrowException { get; set; }
            public Func<long, string, string, AppIntegrityTokenResult> NextResultFactory { get; set; }

            public Task<AppIntegrityTokenResult> RequestTokenAsync(
                long cloudProjectNumber,
                string requestHash,
                string requestNonce,
                CancellationToken cancellationToken)
            {
                CallCount++;
                LastCloudProjectNumber = cloudProjectNumber;
                LastRequestHash = requestHash;
                if (ThrowException)
                {
                    throw new InvalidOperationException("Simulated provider failure");
                }

                var result = NextResultFactory != null
                    ? NextResultFactory(cloudProjectNumber, requestHash, requestNonce)
                    : AppIntegrityTokenResult.Unsupported(PlatformName, requestNonce, "not_configured");
                return Task.FromResult(result);
            }
        }
    }
}
