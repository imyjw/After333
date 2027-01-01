using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;

namespace Project333.Runtime.Application.Accounts
{
    // Stage 4 client coordinator for Play Integrity Standard API observation.
    // - Default OFF: zero external calls and zero added delay when disabled.
    // - Scoped strictly to the first real run start after login (never tutorial, never every turn/API).
    // - Capped to at most 1 attempt per login session (no retry storm).
    // - Observe-only: never blocks run start or interferes with session replacement / ticket deduction.
    // - Test/mock overrides are compiled ONLY for Editor / Development / Test builds (never Release).
    public static class AppIntegrityObservationCoordinator
    {
        public const int MaxAttemptsPerLoginSession = 1;

        private static readonly object Sync = new object();
        private static readonly HashSet<string> ObservedSessionFingerprints =
            new HashSet<string>(StringComparer.Ordinal);
        private static AppIntegrityServerPolicy _policy = AppIntegrityServerPolicy.Disabled;
        private static IAppIntegrityProvider _provider = new AndroidPlayIntegrityProvider();
        private static int _totalAttemptsInProcess;

        public static AppIntegrityServerPolicy CurrentPolicy
        {
            get
            {
                lock (Sync)
                {
                    return _policy;
                }
            }
        }

        public static bool IsEnabled => CurrentPolicy.Enabled;

        public static bool IsTestOverrideAllowedInCurrentBuild
        {
            get
            {
#if UNITY_INCLUDE_TESTS || UNITY_EDITOR || DEVELOPMENT_BUILD
                return true;
#else
                return false;
#endif
            }
        }

        public static int TotalAttemptsInProcess
        {
            get
            {
                lock (Sync)
                {
                    return _totalAttemptsInProcess;
                }
            }
        }

        public static void ApplyServerStatus(ServerAppIntegrityStatusDto status)
        {
            if (status == null || !status.ResolvedEnabled)
            {
                lock (Sync)
                {
                    _policy = AppIntegrityServerPolicy.Disabled;
                }

                return;
            }

            long parsedProjectNumber = 0L;
            var rawProjectNumber = status.ResolvedCloudProjectNumber;
            if (!string.IsNullOrWhiteSpace(rawProjectNumber))
            {
                long.TryParse(
                    rawProjectNumber.Trim(),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out parsedProjectNumber);
            }

            lock (Sync)
            {
                _policy = new AppIntegrityServerPolicy(
                    true,
                    parsedProjectNumber,
                    status.ResolvedMode);
            }
        }

        public static void NotifySessionChanged()
        {
            lock (Sync)
            {
                ObservedSessionFingerprints.Clear();
            }
        }

        /// <summary>
        /// Prepares an optional observe-only Play Integrity attestation for the first real run start
        /// after login. Returns null immediately (with zero delay or external call) when disabled,
        /// during tutorial practice, or if this login session was already observed.
        /// Never throws or blocks run start.
        /// </summary>
        public static async Task<AppIntegrityAttestationDto> PrepareForFirstRunStartAsync(
            string accountId,
            string sessionToken,
            CancellationToken cancellationToken)
        {
            if (TutorialRuntimeIsolation.IsActive)
            {
                return null;
            }

            AppIntegrityServerPolicy policy;
            IAppIntegrityProvider provider;
            string sessionKey;

            lock (Sync)
            {
                policy = _policy;
                if (!policy.Enabled)
                {
                    return null;
                }

                if (string.IsNullOrWhiteSpace(accountId) || string.IsNullOrWhiteSpace(sessionToken))
                {
                    return null;
                }

                sessionKey = ComputeSessionFingerprint(accountId, sessionToken);
                if (ObservedSessionFingerprints.Contains(sessionKey))
                {
                    return null;
                }

                // Cap strictly to one attempt per login session before awaiting any native/async work.
                if (ObservedSessionFingerprints.Count >= 32)
                {
                    ObservedSessionFingerprints.Clear();
                }

                ObservedSessionFingerprints.Add(sessionKey);
                _totalAttemptsInProcess++;
                provider = _provider;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return null;
            }

            var requestNonce = AppIntegrityRequestHash.GenerateNonce();
            var requestHash = AppIntegrityRequestHash.Compute(
                accountId,
                AppIntegrityRequestHash.RunStartAction,
                requestNonce);

            try
            {
                var result = await provider.RequestTokenAsync(
                    policy.CloudProjectNumber,
                    requestHash,
                    requestNonce,
                    cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                if (result == null)
                {
                    return AppIntegrityTokenResult
                        .Failed(provider.PlatformName, requestNonce, "null_provider_result")
                        .ToWireDto();
                }

                // Log only non-sensitive status metadata in Editor/Development builds (never raw token).
                ClientSecurityLog.LogDev(
                    $"[After333][AppIntegrity] trigger=runs.start platform={result.Platform} status={result.Status} err={result.ErrorCode}");
                return result.ToWireDto();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return AppIntegrityTokenResult
                    .Failed(provider.PlatformName, requestNonce, "coordinator_exception")
                    .ToWireDto();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticStateOnDomainReload()
        {
            lock (Sync)
            {
                ObservedSessionFingerprints.Clear();
                _policy = AppIntegrityServerPolicy.Disabled;
                _provider = new AndroidPlayIntegrityProvider();
                _totalAttemptsInProcess = 0;
            }
        }

        private static string ComputeSessionFingerprint(string accountId, string sessionToken)
        {
            var raw = accountId.Trim().ToLowerInvariant() + "|" + sessionToken.Trim();
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                return Convert.ToBase64String(hash);
            }
        }

#if UNITY_INCLUDE_TESTS || UNITY_EDITOR || DEVELOPMENT_BUILD
        public static void SetProviderForTests(IAppIntegrityProvider provider)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            lock (Sync)
            {
                _provider = provider;
            }
        }

        public static void SetPolicyForTests(AppIntegrityServerPolicy policy)
        {
            lock (Sync)
            {
                _policy = policy;
            }
        }

        public static void ResetForTests()
        {
            lock (Sync)
            {
                ObservedSessionFingerprints.Clear();
                _policy = AppIntegrityServerPolicy.Disabled;
                _provider = new AndroidPlayIntegrityProvider();
                _totalAttemptsInProcess = 0;
            }
        }
#endif
    }
}
