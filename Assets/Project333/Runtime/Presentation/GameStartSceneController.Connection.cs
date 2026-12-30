using System;
using System.Globalization;
using System.Threading;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;

namespace Project333.Runtime.Presentation.Startup
{
    // 2026-12-08 start-screen connection handling (CC-20261208-07):
    // - a temporary connection failure keeps the saved login and retries automatically;
    // - an overlay explains "server unreachable" while a saved login waits (no "connecting" dialog);
    // - the background keeps its aspect ratio; the wallet opens the shop.
    public sealed partial class GameStartSceneController
    {
        private static readonly float[] ServerRetryDelaysSeconds = { 5f, 10f, 20f, 30f };
        private const string LoginPromptStatus = "게임을 이용하려면 Google 계정으로 로그인해주세요.";

        private bool _serverUnreachable;
        private int _serverRetryAttempt;
        private float _nextServerRetryRealtime;
        private int _lastPresentedServerRetrySeconds = -1;
        private Exception _serverStatusFailure;
        private CancellationTokenSource _loginStatusRetryCancellation;
        private StartConnectionOverlay _connectionOverlay;
        private StartNoticeBanner _noticeBanner;

        public bool IsServerUnreachable => _serverUnreachable;

        private static bool HasSavedCredentials => AccountSessionState.HasSavedLoginCredential;

        private int ServerRetryRemainingSeconds =>
            Mathf.Max(0, Mathf.CeilToInt(_nextServerRetryRealtime - Time.unscaledTime));

        // Only the "server unreachable" state is shown. The ordinary account check on
        // start/return shows nothing, as before (user decision 2026-12-08).
        private bool ShouldShowConnectionOverlay =>
            _useServerAccount && !IsTutorialPracticeMode && _serverUnreachable && HasSavedCredentials;

        private void EnterServerUnreachable(Exception cause)
        {
            var delay = ServerRetryDelaysSeconds[Mathf.Min(_serverRetryAttempt, ServerRetryDelaysSeconds.Length - 1)];
            _serverUnreachable = true;
            _authFailed = false;
            _serverRetryAttempt++;
            _nextServerRetryRealtime = Time.unscaledTime + delay;
            _lastPresentedServerRetrySeconds = -1;
            Debug.LogWarning($"After333 server unreachable on start scene; saved login kept, retry in {delay:0}s: {cause?.Message}");
            SetStatus(AccountErrorMessages.Describe(cause, AccountErrorContext.Restore));
        }

        private void ClearServerUnreachable()
        {
            _serverUnreachable = false;
            _serverRetryAttempt = 0;
            _nextServerRetryRealtime = 0f;
            _lastPresentedServerRetrySeconds = -1;
            CancelLoginStatusRetry();
        }

        private void UpdateServerReconnect()
        {
            if (!_serverUnreachable || !_useServerAccount || _isAuthenticating || IsAccountAuthBusy ||
                _isStartingRun || _loginStatusRetryCancellation != null)
            {
                return;
            }

            var remaining = ServerRetryRemainingSeconds;
            if (remaining > 0)
            {
                if (remaining != _lastPresentedServerRetrySeconds)
                {
                    _lastPresentedServerRetrySeconds = remaining;
                    RefreshStartConnectionOverlay();
                }

                return;
            }

            if (HasSavedCredentials)
            {
                StartAccountRestoreIfNeeded();
            }
            else
            {
                RetryServerStatusForLogin();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            // The battle coordinator rechecks the account on foreground. Give that lookup
            // its full interval even when the app spent the previous deadline in the background.
            if (focused && _introWaitUntil > 0) _introWaitUntil = Time.unscaledTime + 10f;
            // Coming back to the app is a natural moment to try again at once.
            if (focused && !IsTutorialPracticeMode && _serverUnreachable)
            {
                _nextServerRetryRealtime = Mathf.Min(_nextServerRetryRealtime, Time.unscaledTime);
            }
        }

        // Without saved credentials only public readiness is rechecked: never a token
        // restore or an automatic Google sign-in while the login gate stays usable.
        private async void RetryServerStatusForLogin()
        {
            CancelLoginStatusRetry();
            var cancellation = new CancellationTokenSource();
            _loginStatusRetryCancellation = cancellation;
            var endpoint = AccountServerUrl;
            try
            {
                var status = await new GuestAuthClient(endpoint).GetServerStatusAsync(cancellation.Token);
                cancellation.Token.ThrowIfCancellationRequested();
                if (_loginStatusRetryCancellation != cancellation ||
                    !string.Equals(endpoint, AccountServerUrl, StringComparison.OrdinalIgnoreCase)) return;
                _loginStatusRetryCancellation = null;
                _serverStatus = status;
                _serverStatusError = string.Empty;
                _serverStatusFailure = null;
                ApplyServerNotice(status);
                ClearServerUnreachable();
                SetStatus(After333Localization.T("start.login_prompt", LoginPromptStatus));
                RefreshUi();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (_loginStatusRetryCancellation != cancellation) return;
                _loginStatusRetryCancellation = null;
                _serverStatus = null;
                _serverStatusError = ex.Message;
                _serverStatusFailure = ex;
                if (AccountRequestFailure.IsTransient(ex))
                {
                    EnterServerUnreachable(ex);
                }
                else
                {
                    ClearServerUnreachable();
                    SetStatus(After333Localization.T("start.login_prompt", LoginPromptStatus));
                }

                RefreshUi();
            }
            finally
            {
                if (_loginStatusRetryCancellation == cancellation) _loginStatusRetryCancellation = null;
                cancellation.Dispose();
            }
        }

        private void CancelLoginStatusRetry()
        {
            _loginStatusRetryCancellation?.Cancel();
            _loginStatusRetryCancellation = null;
        }

        private void EnsureStartConnectionOverlay()
        {
            if (IsTutorialPracticeMode || _connectionOverlay != null) return;
            _connectionOverlay = StartConnectionOverlay.EnsureUnder(transform);
        }

        private void RefreshStartConnectionOverlay()
        {
            if (_connectionOverlay == null) return;
            if (!ShouldShowConnectionOverlay)
            {
                _connectionOverlay.Hide();
                return;
            }

            var remaining = ServerRetryRemainingSeconds;
            // The last notice (e.g. a scheduled maintenance) explains the outage better than a guess.
            var reason = StartNoticeCache.TryGetActive(DateTimeOffset.UtcNow, out var notice)
                ? After333Localization.Tf("start.notice_prefix", notice)
                : After333Localization.T("start.conn_reason_default");
            _connectionOverlay.Show(
                After333Localization.T("start.conn_title_unreachable"),
                remaining > 0 && !_isAuthenticating
                    ? After333Localization.Tf("start.conn_retry_in", reason, remaining)
                    : After333Localization.Tf("start.conn_retrying", reason),
                false,
                0f);
        }

        private void ApplyServerNotice(ServerStatusResponse status)
        {
            if (status == null) return;
            StartNoticeCache.Apply(status.ResolvedNotice);
            LegalDocuments.ApplyServerStatus(status);
        }

        private void EnsureStartNoticeBanner()
        {
            if (IsTutorialPracticeMode || _noticeBanner != null) return;
            _noticeBanner = StartNoticeBanner.EnsureUnder(transform);
        }

        private void RefreshStartNoticeBanner()
        {
            if (_noticeBanner == null) return;
            // The connection overlay already carries the notice while the server is unreachable.
            if (IsTutorialPracticeMode || DeferNoticeForIntro || ShouldShowConnectionOverlay ||
                !StartNoticeCache.TryGetActive(DateTimeOffset.UtcNow, out var message))
            {
                _noticeBanner.Hide();
                return;
            }

            _noticeBanner.Show(message);
        }

        private void EnsureBackgroundAmbience()
        {
            if (IsTutorialPracticeMode || !_enableBackgroundAmbience || _backgroundImage == null) return;
            StartBackgroundAmbience.Attach(_backgroundImage);
        }

        private void EnsureTitleLogo()
        {
            if (_backgroundImage == null) return;
            var logo = _titleLogoSprite != null ? _titleLogoSprite : LoadSpriteFromResources(_titleLogoResourcePath);
            if (logo == null) return;
            var title = StartTitleLogo.Attach(_backgroundImage, logo, _titleLogoCenterFromTop, _titleLogoHeight);
            if (UnityEngine.Application.isPlaying && !IsTutorialPracticeMode && _enableBackgroundAmbience &&
                _titleLogoSprite == null && _titleLogoResourcePath == StartTitleLogo.DefaultResourcePath)
                title.EnableAmbience();
        }

        private void EnsureBackgroundCoverFit()
        {
            if (_backgroundImage == null) return;
            // Full-bleed stays on the RectTransform; only the drawn UVs are cropped.
            _backgroundImage.preserveAspect = false;
            if (_backgroundImage.GetComponent<CoverImageMeshEffect>() == null)
            {
                _backgroundImage.gameObject.AddComponent<CoverImageMeshEffect>();
            }
        }

        private void ConfigureWalletShortcut()
        {
            if (IsTutorialPracticeMode || _ticketText == null) return;
            var wallet = _ticketText.transform.parent as RectTransform;
            if (wallet == null || wallet.name != "WalletPanel") return;
            WalletShortcut.Attach(wallet, BuildWalletTooltipText, OpenShopFromWallet)
                .StyleStartWallet(_ticketText.rectTransform);
        }

        private string BuildWalletTooltipText()
        {
            if (!AccountSessionState.IsAuthenticated || _serverUnreachable)
            {
                return After333Localization.T("start.wallet_logged_out");
            }

            var tickets = AccountSessionState.Tickets.ToString("N0", CultureInfo.InvariantCulture);
            var gold = AccountSessionState.ResourceGold.ToString("N0", CultureInfo.InvariantCulture);
            return After333Localization.Tf("start.wallet_logged_in", tickets, gold);
        }

        private static string BuildExpiredLoginStatus()
        {
            return After333Localization.T("start.expired_login");
        }

        private void OpenShopFromWallet()
        {
            if (_shopButton != null && _shopButton.gameObject.activeInHierarchy && _shopButton.interactable)
            {
                OpenShopSceneFromUi();
            }
        }
    }
}
