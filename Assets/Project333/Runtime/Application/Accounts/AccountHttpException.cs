using System;
using UnityEngine;
using UnityEngine.Networking;

namespace Project333.Runtime.Application.Accounts
{
    // Failed account/run HTTP response. The message keeps the previous wording so
    // existing logs and callers are unchanged; the status/code let UI separate a
    // rejected credential from a temporary connection problem (2026-12-08).
    public sealed class AccountHttpException : InvalidOperationException
    {
        public AccountHttpException(string message, long responseCode, string errorCode)
            : base(message)
        {
            ResponseCode = responseCode;
            ErrorCode = errorCode ?? string.Empty;
        }

        // 0 means the request never received an HTTP response (offline, DNS, refused).
        public long ResponseCode { get; }
        public string ErrorCode { get; }

        public static AccountHttpException FromRequest(UnityWebRequest request, string message)
        {
            if (request == null)
            {
                return new AccountHttpException(message, 0, string.Empty);
            }

            return new AccountHttpException(
                message,
                request.result == UnityWebRequest.Result.ConnectionError ? 0 : request.responseCode,
                TryReadErrorCode(request.downloadHandler?.text));
        }

        public static string TryReadErrorCode(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return string.Empty;
            }

            try
            {
                return JsonUtility.FromJson<ApiErrorEnvelope>(body)?.ResolvedError?.ResolvedCode ?? string.Empty;
            }
            catch (ArgumentException)
            {
                return string.Empty;
            }
        }
    }

    public enum AccountRequestFailureKind
    {
        Unknown,
        Connection,
        Timeout,
        ServerUnavailable,
        CredentialRejected,
        Rejected
    }

    public static class AccountRequestFailure
    {
        public static AccountRequestFailureKind Classify(Exception exception)
        {
            exception = Unwrap(exception);
            switch (exception)
            {
                case null:
                    return AccountRequestFailureKind.Unknown;
                case TimeoutException _:
                    return AccountRequestFailureKind.Timeout;
                case AccountHttpException http:
                    if (http.ResponseCode == 0) return AccountRequestFailureKind.Connection;
                    if (http.ResponseCode == 408) return AccountRequestFailureKind.Timeout;
                    if (http.ResponseCode == 429 || http.ResponseCode >= 500) return AccountRequestFailureKind.ServerUnavailable;
                    if (http.ResponseCode == 401 || http.ResponseCode == 403) return AccountRequestFailureKind.CredentialRejected;
                    return AccountRequestFailureKind.Rejected;
                default:
                    return AccountRequestFailureKind.Unknown;
            }
        }

        // A later retry can succeed without the player doing anything: keep saved credentials.
        public static bool IsTransient(Exception exception)
        {
            var kind = Classify(exception);
            return kind == AccountRequestFailureKind.Connection ||
                   kind == AccountRequestFailureKind.Timeout ||
                   kind == AccountRequestFailureKind.ServerUnavailable;
        }

        public static string GetErrorCode(Exception exception)
        {
            return Unwrap(exception) is AccountHttpException http ? http.ErrorCode : string.Empty;
        }

        private static Exception Unwrap(Exception exception)
        {
            while (exception is AggregateException aggregate && aggregate.InnerException != null)
            {
                exception = aggregate.InnerException;
            }

            return exception;
        }
    }
}
