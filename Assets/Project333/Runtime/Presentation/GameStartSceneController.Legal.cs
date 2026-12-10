using System;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Draft;
using UnityEngine;

namespace Project333.Runtime.Presentation.Startup
{
    // 2026-12-09 (CC-20261209-02): terms/privacy/age consent and in-app account deletion.
    // - New sign-in: the gate's two boxes must be ticked; the agreement travels with /auth/google.
    // - Signed-in account without a current agreement (older account, raised version): the gate
    //   reopens in consent-only mode and blocks the menu until /account/consent succeeds.
    // - Account deletion: settings menu → two confirmations → /account/delete (immediate).
    public sealed partial class GameStartSceneController
    {
        public const string ConsentMissingStatus = "이용 약관·개인정보 처리방침 동의와 만 14세 이상 확인에 체크해주세요.";

        // Account + versions already confirmed by the server in this app session (no repeat GET per scene).
        private static string _consentVerifiedKey = string.Empty;
        private bool _consentRequired;
        private bool _isRecordingConsent;
        private bool _isDeletingAccount;
        private bool _accountLoginGateStatusIsError;
        private bool _consentPrefillApplied;

        public bool IsConsentRequired => _consentRequired;

        public bool CanDeleteAccount =>
            CanLogoutAccount && !_isDeletingAccount && !_isRecordingConsent && !_serverUnreachable;

        private static string CurrentConsentKey =>
            $"{AccountSessionState.AccountId}|{LegalDocuments.TermsVersion}|{LegalDocuments.PrivacyVersion}";

        public void OpenTermsFromUi() => OpenLegalPage(LegalDocuments.TermsUrl);
        public void OpenPrivacyFromUi() => OpenLegalPage(LegalDocuments.PrivacyUrl);

        private void OpenLegalPage(string url)
        {
            if (IsTutorialPracticeMode || string.IsNullOrWhiteSpace(url)) return;
            UnityEngine.Application.OpenURL(url);
        }

        private void SetErrorStatus(string status)
        {
            SetStatus(status);
            _accountLoginGateStatusIsError = true;
        }

        // Runs after every successful account refresh. A failed check (old server, network)
        // does not block the player; it is simply asked again on the next refresh.
        private async Task RefreshConsentRequirementAsync(GuestAuthClient client, CancellationToken cancellationToken)
        {
            if (!AccountSessionState.IsAuthenticated)
            {
                _consentRequired = false;
                return;
            }

            var key = CurrentConsentKey;
            if (string.Equals(_consentVerifiedKey, key, StringComparison.Ordinal))
            {
                _consentRequired = false;
                return;
            }

            try
            {
                var status = await client.GetConsentStatusAsync(AccountSessionState.SessionToken, cancellationToken);
                if (status != null && status.ResolvedIsCurrent)
                {
                    _consentVerifiedKey = key;
                    _consentRequired = false;
                    LocalConsentStore.RememberCurrent();
                    return;
                }

                _consentRequired = true;
                _consentPrefillApplied = false;
                SetStatus(AccountLoginGateView.ConsentOnlyStatus);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (AccountSessionReplacedException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"After333 consent status check skipped: {ex.Message}");
            }
        }

        public async void ContinueConsentFromGate()
        {
            if (IsTutorialPracticeMode || !_consentRequired || _isRecordingConsent || !AccountSessionState.IsAuthenticated) return;
            if (_accountLoginGate == null || !_accountLoginGate.HasRequiredConsent)
            {
                SetErrorStatus(ConsentMissingStatus);
                RefreshUi();
                return;
            }

            _isRecordingConsent = true;
            SetStatus("약관 동의를 저장하는 중입니다.");
            RefreshUi();
            try
            {
                var client = new GuestAuthClient(AccountServerUrl);
                var status = await client.RecordConsentAsync(
                    AccountSessionState.SessionToken,
                    LegalDocuments.CreateCurrentConsent(ResolvedClientVersion),
                    CancellationToken.None);
                if (status != null && status.ResolvedIsCurrent)
                {
                    _consentVerifiedKey = CurrentConsentKey;
                    _consentRequired = false;
                    LocalConsentStore.RememberCurrent();
                    SetStatus("약관 동의가 저장되었습니다.");
                }
                else
                {
                    SetErrorStatus(AccountErrorMessages.Describe(null, AccountErrorContext.Consent));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"After333 consent save failed: {ex.Message}");
                SetErrorStatus(AccountErrorMessages.Describe(ex, AccountErrorContext.Consent));
            }
            finally
            {
                _isRecordingConsent = false;
                RefreshUi();
            }
        }

        // Returns the message for the settings menu notice.
        public async Task<string> DeleteAccountFromSettingsMenuAsync()
        {
            if (IsTutorialPracticeMode) return string.Empty;
            if (!CanDeleteAccount) return "현재 계정 작업이 끝난 뒤 다시 시도해주세요.";

            _isDeletingAccount = true;
            RefreshUi();
            try
            {
                var client = new GuestAuthClient(AccountServerUrl);
                var response = await client.DeleteAccountAsync(AccountSessionState.SessionToken, CancellationToken.None);
                if (response == null || !response.ResolvedDeleted)
                {
                    return AccountErrorMessages.Describe(null, AccountErrorContext.AccountDeletion);
                }

                // Never sign the same Google account straight back in as a fresh account.
                AccountSessionState.ClearSavedSession();
                DraftRunSessionState.ResetSessionState();
                AccountSessionState.SetAutomaticGoogleSignInSuppressed(true);
                LocalConsentStore.Clear();
                _consentVerifiedKey = string.Empty;
                _consentRequired = false;
                ResetNicknameState();
                ClearPvpReconnectStatus();
                ClearServerUnreachable();
                SetStatus("계정이 삭제되었습니다. 이용해 주셔서 감사합니다.");
                return "계정이 삭제되었습니다.\n이용해 주셔서 감사합니다.";
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"After333 account deletion failed: {ex.Message}");
                return AccountErrorMessages.Describe(ex, AccountErrorContext.AccountDeletion);
            }
            finally
            {
                _isDeletingAccount = false;
                RefreshUi();
            }
        }
    }
}
