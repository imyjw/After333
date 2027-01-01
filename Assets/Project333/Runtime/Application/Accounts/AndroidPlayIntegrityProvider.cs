using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Project333.Runtime.Application.Accounts
{
    // Platform-safe Google Play Integrity Standard API provider.
    // Compiles on every platform (Editor, Windows, iOS, Android, isolated validation copy)
    // without requiring the Play Integrity SDK to be installed.
    public sealed class AndroidPlayIntegrityProvider : IAppIntegrityProvider
    {
        public const int DefaultRequestTimeoutMilliseconds = 3500;
        private readonly int _timeoutMilliseconds;

        public AndroidPlayIntegrityProvider(int timeoutMilliseconds = DefaultRequestTimeoutMilliseconds)
        {
            _timeoutMilliseconds = Math.Max(250, Math.Min(10000, timeoutMilliseconds));
        }

        public static string CurrentPlatformName
        {
            get
            {
#if UNITY_EDITOR
                return "editor";
#elif UNITY_ANDROID
                return "android";
#elif UNITY_IOS
                return "ios";
#elif UNITY_STANDALONE_WIN
                return "windows";
#elif UNITY_STANDALONE_OSX
                return "macos";
#elif UNITY_STANDALONE_LINUX
                return "linux";
#else
                return "unknown";
#endif
            }
        }

        public static bool IsCurrentPlatformAndroidPlayer
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public string PlatformName => CurrentPlatformName;
        public bool IsSupported => IsCurrentPlatformAndroidPlayer;

        public async Task<AppIntegrityTokenResult> RequestTokenAsync(
            long cloudProjectNumber,
            string requestHash,
            string requestNonce,
            CancellationToken cancellationToken)
        {
            if (!IsSupported)
            {
                return AppIntegrityTokenResult.Unsupported(PlatformName, requestNonce, "non_android_platform");
            }

            if (cloudProjectNumber <= 0)
            {
                return AppIntegrityTokenResult.Unavailable(PlatformName, requestNonce, "cloud_project_number_missing");
            }

            if (string.IsNullOrWhiteSpace(requestHash))
            {
                return AppIntegrityTokenResult.Failed(PlatformName, requestNonce, "empty_request_hash");
            }

            using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                timeoutCts.CancelAfter(_timeoutMilliseconds);
                try
                {
                    var outcome = await AndroidPlayIntegrityBridge.RequestStandardTokenAsync(
                        cloudProjectNumber,
                        requestHash,
                        timeoutCts.Token);
                    if (outcome.Succeeded && !string.IsNullOrWhiteSpace(outcome.Token))
                    {
                        return AppIntegrityTokenResult.Available(PlatformName, requestNonce, outcome.Token);
                    }

                    return MapBridgeError(PlatformName, requestNonce, outcome.ErrorCode);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    return AppIntegrityTokenResult.TimedOut(PlatformName, requestNonce, "client_timeout");
                }
                catch (OperationCanceledException)
                {
                    return AppIntegrityTokenResult.TimedOut(PlatformName, requestNonce, "request_cancelled");
                }
                catch (Exception)
                {
                    return AppIntegrityTokenResult.Failed(PlatformName, requestNonce, "bridge_exception");
                }
            }
        }

        public static AppIntegrityTokenResult MapBridgeError(string platform, string requestNonce, string errorCode)
        {
            var code = string.IsNullOrWhiteSpace(errorCode)
                ? "unknown_error"
                : errorCode.Trim().ToLowerInvariant();

            switch (code)
            {
                case "sdk_not_installed":
                case "api_not_available":
                case "play_store_not_found":
                case "play_services_not_found":
                case "play_store_version_outdated":
                case "play_services_version_outdated":
                case "android_version_unsupported":
                case "non_android_platform":
                    return AppIntegrityTokenResult.Unsupported(platform, requestNonce, code);

                case "timeout":
                case "client_timeout":
                    return AppIntegrityTokenResult.TimedOut(platform, requestNonce, code);

                case "network_error":
                case "too_many_requests":
                case "google_server_unavailable":
                case "cannot_bind_to_service":
                case "client_transient_error":
                    return AppIntegrityTokenResult.QuotaOrOffline(platform, requestNonce, code);

                case "activity_unavailable":
                case "cloud_project_number_invalid":
                case "cloud_project_number_missing":
                case "empty_token":
                    return AppIntegrityTokenResult.Unavailable(platform, requestNonce, code);

                default:
                    return AppIntegrityTokenResult.Failed(platform, requestNonce, code);
            }
        }
    }

    internal readonly struct AndroidPlayIntegrityBridgeOutcome
    {
        public AndroidPlayIntegrityBridgeOutcome(bool succeeded, string token, string errorCode)
        {
            Succeeded = succeeded;
            Token = token ?? string.Empty;
            ErrorCode = errorCode ?? string.Empty;
        }

        public bool Succeeded { get; }
        public string Token { get; }
        public string ErrorCode { get; }
    }

    internal static class AndroidPlayIntegrityBridge
    {
        private const string PluginClassName = "com.after333.security.After333PlayIntegrity";
        private const string CallbackObjectName = "__After333PlayIntegrityCallback";
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, PendingRequest> PendingRequests =
            new Dictionary<string, PendingRequest>(StringComparer.Ordinal);
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AppIntegrityAndroidCallbackReceiver _receiver;
#endif

        public static Task<AndroidPlayIntegrityBridgeOutcome> RequestStandardTokenAsync(
            long cloudProjectNumber,
            string requestHash,
            CancellationToken cancellationToken)
        {
#if !UNITY_ANDROID || UNITY_EDITOR
            return Task.FromResult(new AndroidPlayIntegrityBridgeOutcome(false, string.Empty, "non_android_platform"));
#else
            if (cancellationToken.IsCancellationRequested)
            {
                return Task.FromResult(new AndroidPlayIntegrityBridgeOutcome(false, string.Empty, "timeout"));
            }

            EnsureReceiver();
            var requestId = Guid.NewGuid().ToString("N");
            var completion = new TaskCompletionSource<AndroidPlayIntegrityBridgeOutcome>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var pending = new PendingRequest(completion);
            lock (Sync)
            {
                PendingRequests[requestId] = pending;
            }

            pending.CancellationRegistration = cancellationToken.Register(() => CancelRequest(requestId));
            if (cancellationToken.IsCancellationRequested)
            {
                CancelRequest(requestId);
                return completion.Task;
            }

            try
            {
                using (var plugin = new AndroidJavaClass(PluginClassName))
                {
                    plugin.CallStatic(
                        "requestStandardToken",
                        cloudProjectNumber,
                        requestHash,
                        requestId,
                        CallbackObjectName);
                }
            }
            catch (Exception)
            {
                Complete(requestId, new AndroidPlayIntegrityBridgeOutcome(false, string.Empty, "sdk_not_installed"));
            }

            return completion.Task;
#endif
        }

        public static void HandleSuccess(string payload)
        {
            var parts = SplitPayload(payload, 2);
            if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
            {
                if (parts.Length > 0)
                {
                    Complete(parts[0], new AndroidPlayIntegrityBridgeOutcome(false, string.Empty, "empty_token"));
                }

                return;
            }

            Complete(parts[0], new AndroidPlayIntegrityBridgeOutcome(true, parts[1], string.Empty));
        }

        public static void HandleError(string payload)
        {
            var parts = SplitPayload(payload, 2);
            if (parts.Length == 0)
            {
                return;
            }

            var code = parts.Length > 1 ? parts[1] : "unknown_error";
            Complete(parts[0], new AndroidPlayIntegrityBridgeOutcome(false, string.Empty, code));
        }

        private static void CancelRequest(string requestId)
        {
            Complete(requestId, new AndroidPlayIntegrityBridgeOutcome(false, string.Empty, "timeout"));
        }

        private static void Complete(string requestId, AndroidPlayIntegrityBridgeOutcome outcome)
        {
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return;
            }

            PendingRequest pending;
            lock (Sync)
            {
                if (!PendingRequests.TryGetValue(requestId, out pending))
                {
                    return;
                }

                PendingRequests.Remove(requestId);
            }

            pending.CancellationRegistration.Dispose();
            pending.Completion.TrySetResult(outcome);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void EnsureReceiver()
        {
            if (_receiver != null)
            {
                return;
            }

            var existing = GameObject.Find(CallbackObjectName);
            if (existing == null)
            {
                existing = new GameObject(CallbackObjectName);
                UnityEngine.Object.DontDestroyOnLoad(existing);
            }

            _receiver = existing.GetComponent<AppIntegrityAndroidCallbackReceiver>();
            if (_receiver == null)
            {
                _receiver = existing.AddComponent<AppIntegrityAndroidCallbackReceiver>();
            }
        }
#endif

        private static string[] SplitPayload(string payload, int maxParts)
        {
            return string.IsNullOrEmpty(payload)
                ? Array.Empty<string>()
                : payload.Split(new[] { '\n' }, maxParts);
        }

        private sealed class PendingRequest
        {
            public PendingRequest(TaskCompletionSource<AndroidPlayIntegrityBridgeOutcome> completion)
            {
                Completion = completion;
            }

            public TaskCompletionSource<AndroidPlayIntegrityBridgeOutcome> Completion { get; }
            public CancellationTokenRegistration CancellationRegistration { get; set; }
        }
    }
}
