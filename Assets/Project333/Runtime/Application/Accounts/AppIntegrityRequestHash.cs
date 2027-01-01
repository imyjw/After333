using System;
using System.Security.Cryptography;
using System.Text;

namespace Project333.Runtime.Application.Accounts
{
    // Deterministic requestHash binding for Google Play Integrity Standard API.
    // Must match Server/Project333.PvpServer/Security/PlayIntegrityObservationService.ComputeExpectedRequestHash byte-for-byte.
    public static class AppIntegrityRequestHash
    {
        public const string RunStartAction = "runs.start";

        public static string Compute(string accountId, string action, string requestNonce)
        {
            if (string.IsNullOrWhiteSpace(accountId))
            {
                throw new ArgumentException("Account ID is required.", nameof(accountId));
            }

            if (string.IsNullOrWhiteSpace(action))
            {
                throw new ArgumentException("Action is required.", nameof(action));
            }

            if (string.IsNullOrWhiteSpace(requestNonce))
            {
                throw new ArgumentException("Request nonce is required.", nameof(requestNonce));
            }

            var normalizedAccountId = Guid.TryParse(accountId.Trim(), out var parsed)
                ? parsed.ToString("D").ToLowerInvariant()
                : accountId.Trim().ToLowerInvariant();
            var canonical =
                "33or3:play_integrity:v1:" +
                action.Trim().ToLowerInvariant() + ":" +
                normalizedAccountId + ":" +
                requestNonce.Trim();

            var bytes = Encoding.UTF8.GetBytes(canonical);
            using (var sha256 = SHA256.Create())
            {
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash)
                    .TrimEnd('=')
                    .Replace('+', '-')
                    .Replace('/', '_');
            }
        }

        public static string GenerateNonce()
        {
            var bytes = new byte[24];
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(bytes);
            }

            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }
    }
}
