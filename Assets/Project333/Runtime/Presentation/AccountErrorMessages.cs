using System;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation
{
    // Game ID login/register contexts were removed with Game ID sign-in (2026-12-09).
    public enum AccountErrorContext
    {
        Google,
        RunStart,
        Restore,
        Consent,
        AccountDeletion,
        Nickname,
        DeckBuilding
    }

    // Player-facing localized text for account/run request failures. Raw HTTP status,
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
                    return After333Localization.T("error.server_unreachable", ServerUnreachable);
                case AccountRequestFailureKind.Timeout:
                    return After333Localization.T("error.server_timeout", ServerTimeout);
                case AccountRequestFailureKind.ServerUnavailable:
                    return DescribeCode(AccountRequestFailure.GetErrorCode(exception))
                           ?? After333Localization.T("error.server_unavailable", ServerUnavailable);
            }

            return DescribeCode(AccountRequestFailure.GetErrorCode(exception)) ?? Fallback(context);
        }

        private static string DescribeCode(string code)
        {
            switch (code)
            {
                case "account_inactive":
                    return After333Localization.T("error.account_inactive");
                case "google_identity_taken":
                case "google_identity_already_linked":
                    return After333Localization.T("error.google_identity_taken");
                case "invalid_google_id_token":
                case "google_token_exchange_failed":
                case "google_desktop_client_mismatch":
                case "invalid_google_desktop_code_request":
                    return After333Localization.T("error.google_verify_failed");
                case "google_auth_not_configured":
                case "google_desktop_exchange_not_configured":
                case "google_token_exchange_unavailable":
                case "google_token_verification_unavailable":
                    return After333Localization.T("error.google_unavailable", GoogleUnavailable);
                case "missing_session_token":
                case "invalid_session_token":
                case "missing_refresh_token":
                case "invalid_refresh_token":
                case "refresh_token_expired":
                case "refresh_token_reused":
                    return After333Localization.T("error.session_expired", SessionExpired);
                case "insufficient_tickets":
                    return After333Localization.T("error.insufficient_tickets");
                case "active_run_exists":
                    return After333Localization.T("error.active_run_exists");
                case "db_not_configured":
                    return After333Localization.T("error.server_unavailable", ServerUnavailable);
                case "invalid_consent":
                    return After333Localization.T("error.invalid_consent");
                case "battle_in_progress":
                    return After333Localization.T("error.battle_in_progress");
                case "invalid_confirmation":
                    return After333Localization.T("error.invalid_confirmation");
                case "invalid_nickname":
                    return After333Localization.T("error.invalid_nickname");
                case "nickname_not_allowed":
                    return After333Localization.T("error.nickname_not_allowed");
                case "nickname_unchanged":
                    return After333Localization.T("error.nickname_unchanged");
                case "nickname_change_cooldown":
                    return After333Localization.T("error.nickname_change_cooldown");
                case "nickname_required":
                    return After333Localization.T("error.nickname_required");
                case "stale_draft_pick_index":
                case "stale_draft_picks":
                case "stale_draft_reroll":
                case "card_not_in_draft_offer":
                case "invalid_draft_pick_index":
                    return After333Localization.T("error.stale_draft");
                case "draft_reroll_limit_reached":
                    return After333Localization.T("error.draft_reroll_limit");
                case "run_not_found":
                case "run_not_drafting":
                    return After333Localization.T("error.run_not_drafting");
                case "run_abandon_failed":
                    return After333Localization.T("error.run_abandon_failed");
                default:
                    return null;
            }
        }

        private static string Fallback(AccountErrorContext context)
        {
            switch (context)
            {
                case AccountErrorContext.Google:
                    return After333Localization.T("error.fallback_google");
                case AccountErrorContext.RunStart:
                    return After333Localization.T("error.fallback_run_start");
                case AccountErrorContext.Consent:
                    return After333Localization.T("error.fallback_consent");
                case AccountErrorContext.AccountDeletion:
                    return After333Localization.T("error.fallback_delete");
                case AccountErrorContext.Nickname:
                    return After333Localization.T("error.fallback_nickname");
                case AccountErrorContext.DeckBuilding:
                    return After333Localization.T("error.fallback_deck");
                default:
                    return After333Localization.T("error.account_load_failed", AccountLoadFailed);
            }
        }
    }
}
