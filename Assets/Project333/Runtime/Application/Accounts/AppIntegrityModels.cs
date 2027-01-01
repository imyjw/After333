using System;
using System.Threading;
using System.Threading.Tasks;

namespace Project333.Runtime.Application.Accounts
{
    public enum AppIntegrityClientStatus
    {
        Disabled,
        Unsupported,
        Available,
        TimedOut,
        QuotaOrOffline,
        Unavailable,
        Failed
    }

    public readonly struct AppIntegrityServerPolicy
    {
        public static readonly AppIntegrityServerPolicy Disabled =
            new AppIntegrityServerPolicy(false, 0L, "observe_only");

        public AppIntegrityServerPolicy(bool enabled, long cloudProjectNumber, string mode)
        {
            Enabled = enabled;
            CloudProjectNumber = cloudProjectNumber;
            Mode = string.IsNullOrWhiteSpace(mode) ? "observe_only" : mode.Trim();
        }

        public bool Enabled { get; }
        public long CloudProjectNumber { get; }
        public string Mode { get; }
    }

    public sealed class AppIntegrityTokenResult
    {
        public AppIntegrityTokenResult(
            AppIntegrityClientStatus status,
            string platform,
            string requestNonce,
            string integrityToken = null,
            string errorCode = null)
        {
            Status = status;
            Platform = string.IsNullOrWhiteSpace(platform) ? "unknown" : platform.Trim().ToLowerInvariant();
            RequestNonce = requestNonce ?? string.Empty;
            IntegrityToken = integrityToken ?? string.Empty;
            ErrorCode = errorCode ?? string.Empty;
        }

        public AppIntegrityClientStatus Status { get; }
        public string Platform { get; }
        public string RequestNonce { get; }
        public string IntegrityToken { get; }
        public string ErrorCode { get; }

        public static AppIntegrityTokenResult Available(string platform, string requestNonce, string token)
        {
            return new AppIntegrityTokenResult(AppIntegrityClientStatus.Available, platform, requestNonce, token, string.Empty);
        }

        public static AppIntegrityTokenResult Unsupported(string platform, string requestNonce, string errorCode)
        {
            return new AppIntegrityTokenResult(AppIntegrityClientStatus.Unsupported, platform, requestNonce, string.Empty, errorCode);
        }

        public static AppIntegrityTokenResult TimedOut(string platform, string requestNonce, string errorCode = "client_timeout")
        {
            return new AppIntegrityTokenResult(AppIntegrityClientStatus.TimedOut, platform, requestNonce, string.Empty, errorCode);
        }

        public static AppIntegrityTokenResult QuotaOrOffline(string platform, string requestNonce, string errorCode)
        {
            return new AppIntegrityTokenResult(AppIntegrityClientStatus.QuotaOrOffline, platform, requestNonce, string.Empty, errorCode);
        }

        public static AppIntegrityTokenResult Unavailable(string platform, string requestNonce, string errorCode)
        {
            return new AppIntegrityTokenResult(AppIntegrityClientStatus.Unavailable, platform, requestNonce, string.Empty, errorCode);
        }

        public static AppIntegrityTokenResult Failed(string platform, string requestNonce, string errorCode)
        {
            return new AppIntegrityTokenResult(AppIntegrityClientStatus.Failed, platform, requestNonce, string.Empty, errorCode);
        }

        public AppIntegrityAttestationDto ToWireDto()
        {
            return new AppIntegrityAttestationDto
            {
                Platform = Platform,
                ClientStatus = ToWireStatus(Status),
                RequestNonce = RequestNonce,
                IntegrityToken = Status == AppIntegrityClientStatus.Available ? IntegrityToken : string.Empty,
                ClientErrorCode = ErrorCode
            };
        }

        public static string ToWireStatus(AppIntegrityClientStatus status)
        {
            switch (status)
            {
                case AppIntegrityClientStatus.Disabled: return "disabled";
                case AppIntegrityClientStatus.Unsupported: return "unsupported";
                case AppIntegrityClientStatus.Available: return "available";
                case AppIntegrityClientStatus.TimedOut: return "timed_out";
                case AppIntegrityClientStatus.QuotaOrOffline: return "quota_or_offline";
                case AppIntegrityClientStatus.Unavailable: return "unavailable";
                default: return "failed";
            }
        }
    }

    // Wire DTO attached only when server Play Integrity observation is explicitly enabled.
    [Serializable]
    public sealed class AppIntegrityAttestationDto
    {
        public string Platform;
        public string ClientStatus;
        public string RequestNonce;
        public string IntegrityToken;
        public string ClientErrorCode;
    }

    public interface IAppIntegrityProvider
    {
        string PlatformName { get; }
        bool IsSupported { get; }

        Task<AppIntegrityTokenResult> RequestTokenAsync(
            long cloudProjectNumber,
            string requestHash,
            string requestNonce,
            CancellationToken cancellationToken);
    }
}
