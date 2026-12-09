using System;
using Project333.Runtime.Application.Accounts;

namespace Project333.Runtime.Presentation
{
    // Game ID login/register contexts were removed with Game ID sign-in (2026-12-09).
    public enum AccountErrorContext
    {
        Google,
        RunStart,
        Restore
    }

    // Player-facing Korean text for account/run request failures. Raw HTTP status,
    // response bodies and configuration names stay in Debug logs only (2026-12-08).
    public static class AccountErrorMessages
    {
        public const string ServerUnreachable =
            "서버에 연결할 수 없습니다. 네트워크를 확인하거나 잠시 후 다시 시도해주세요.";
        public const string ServerTimeout = "서버 응답이 늦어지고 있습니다. 잠시 후 다시 시도해주세요.";
        public const string ServerUnavailable =
            "서버 점검 중이거나 일시적인 문제가 있습니다. 잠시 후 다시 시도해주세요.";
        public const string SessionExpired = "로그인 정보가 만료되었습니다. 다시 로그인해주세요.";
        public const string GoogleUnavailable = "지금은 Google 로그인을 사용할 수 없습니다. 잠시 후 다시 시도해주세요.";
        public const string AccountLoadFailed = "계정 정보를 불러오지 못했습니다. 잠시 후 다시 시도해주세요.";

        public static string Describe(Exception exception, AccountErrorContext context)
        {
            switch (AccountRequestFailure.Classify(exception))
            {
                case AccountRequestFailureKind.Connection:
                    return ServerUnreachable;
                case AccountRequestFailureKind.Timeout:
                    return ServerTimeout;
                case AccountRequestFailureKind.ServerUnavailable:
                    return DescribeCode(AccountRequestFailure.GetErrorCode(exception)) ?? ServerUnavailable;
            }

            return DescribeCode(AccountRequestFailure.GetErrorCode(exception)) ?? Fallback(context);
        }

        private static string DescribeCode(string code)
        {
            switch (code)
            {
                case "account_inactive":
                    return "현재 이용할 수 없는 계정입니다.";
                case "google_identity_taken":
                case "google_identity_already_linked":
                    return "이 Google 계정은 이미 다른 계정에 연결되어 있습니다.";
                case "invalid_google_id_token":
                case "google_token_exchange_failed":
                case "google_desktop_client_mismatch":
                case "invalid_google_desktop_code_request":
                    return "Google 인증을 확인하지 못했습니다. 다시 시도해주세요.";
                case "google_auth_not_configured":
                case "google_desktop_exchange_not_configured":
                case "google_token_exchange_unavailable":
                case "google_token_verification_unavailable":
                    return GoogleUnavailable;
                case "missing_session_token":
                case "invalid_session_token":
                case "missing_refresh_token":
                case "invalid_refresh_token":
                case "refresh_token_expired":
                case "refresh_token_reused":
                    return SessionExpired;
                case "insufficient_tickets":
                    return "티켓이 부족해 새 게임을 시작할 수 없습니다.";
                case "active_run_exists":
                    return "이미 진행 중인 런이 있습니다. 잠시 후 다시 시도해주세요.";
                case "db_not_configured":
                    return ServerUnavailable;
                default:
                    return null;
            }
        }

        private static string Fallback(AccountErrorContext context)
        {
            switch (context)
            {
                case AccountErrorContext.Google:
                    return "Google 로그인을 완료하지 못했습니다. 다시 시도해주세요.";
                case AccountErrorContext.RunStart:
                    return "새 게임을 시작하지 못했습니다. 잠시 후 다시 시도해주세요.";
                default:
                    return AccountLoadFailed;
            }
        }
    }
}
