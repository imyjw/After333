using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Application.Accounts;
using UnityEngine;

namespace Project333.Runtime.Presentation.Startup
{
    // 2026-12-10 (CC-20261210-01): required nickname.
    // - After sign-in and consent, an account without a nickname sees the nickname window, which
    //   blocks the menu until /account/nickname succeeds (new accounts, existing accounts, resets).
    // - Settings menu → "닉네임 변경" reopens the window in change mode (once every 30 days).
    // - The account panel shows the nickname and the small permanent player code.
    public sealed partial class GameStartSceneController
    {
        public const string NicknameRequiredStatus = "게임을 시작하려면 닉네임을 정해주세요.";
        private const string NicknameSetupCanvasName = "NicknameSetupCanvas";

        [SerializeField] private NicknameSetupView _nicknameSetupView;

        // Account whose chosen nickname was confirmed by the server in this app session.
        private static string _nicknameVerifiedAccountId = string.Empty;
        private static string _nicknameChangeAvailableAtUtc = string.Empty;
        private bool _nicknameRequired;
        private bool _nicknameChangeOpen;
        private bool _isSavingNickname;

        public bool IsNicknameRequired => _nicknameRequired;
        public bool IsNicknameChangeOpen => _nicknameChangeOpen;
        public NicknameSetupView NicknameSetupView => _nicknameSetupView;

        // The settings button needs a loaded profile (player code); an old server without the
        // profile API simply hides it.
        public bool IsNicknameChosen =>
            AccountSessionState.IsAuthenticated &&
            !_nicknameRequired &&
            !string.IsNullOrEmpty(AccountSessionState.PlayerCode);

        public bool CanOpenNicknameChange =>
            IsNicknameChosen && CanLogoutAccount && !_consentRequired && !_isSavingNickname && !_serverUnreachable;

        private bool IsAccountSetupPending => _consentRequired || _nicknameRequired;

        public static void ResetNicknameSessionCache()
        {
            _nicknameVerifiedAccountId = string.Empty;
            _nicknameChangeAvailableAtUtc = string.Empty;
        }

        private void ResetNicknameState()
        {
            _nicknameRequired = false;
            _nicknameChangeOpen = false;
            ResetNicknameSessionCache();
        }

        // Runs after every successful account refresh. A failed check (old server, network) does
        // not block the player; it is asked again on the next refresh.
        private async Task RefreshNicknameRequirementAsync(GuestAuthClient client, CancellationToken cancellationToken)
        {
            if (!AccountSessionState.IsAuthenticated)
            {
                ResetNicknameState();
                return;
            }

            if (string.Equals(_nicknameVerifiedAccountId, AccountSessionState.AccountId, StringComparison.Ordinal) &&
                !string.IsNullOrEmpty(AccountSessionState.PlayerCode))
            {
                _nicknameRequired = false;
                return;
            }

            try
            {
                var profile = await client.GetAccountProfileAsync(AccountSessionState.SessionToken, cancellationToken);
                ApplyNicknameProfile(profile);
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
                Debug.LogWarning($"After333 nickname profile check skipped: {ex.Message}");
            }
        }

        public void ApplyNicknameProfile(AccountProfileResponse profile)
        {
            if (profile == null || !AccountSessionState.IsAuthenticated) return;
            AccountSessionState.ApplyAccountProfile(profile);
            _nicknameChangeAvailableAtUtc = profile.ResolvedNicknameChangeAvailableAtUtc ?? string.Empty;
            _nicknameRequired = profile.ResolvedNicknameRequired;
            _nicknameVerifiedAccountId = _nicknameRequired ? string.Empty : AccountSessionState.AccountId;
            if (_nicknameRequired) _nicknameChangeOpen = false;
        }

        public async void SubmitNicknameFromUi(string nickname)
        {
            await SubmitNicknameAsync(nickname);
        }

        public async Task SubmitNicknameAsync(string nickname)
        {
            if (IsTutorialPracticeMode || _isSavingNickname || !AccountSessionState.IsAuthenticated) return;
            if (!_nicknameRequired && !_nicknameChangeOpen) return;

            var wasChange = !_nicknameRequired;
            _isSavingNickname = true;
            _nicknameSetupView?.SetBusy(true);
            RefreshUi();
            try
            {
                var client = new GuestAuthClient(AccountServerUrl);
                var profile = await client.SetNicknameAsync(AccountSessionState.SessionToken, nickname, CancellationToken.None);
                if (this == null) return;
                ApplyNicknameProfile(profile);
                if (_nicknameRequired || profile == null)
                {
                    _nicknameSetupView?.ShowError(AccountErrorMessages.Describe(null, AccountErrorContext.Nickname));
                }
                else
                {
                    _nicknameChangeOpen = false;
                    SetStatus(wasChange
                        ? $"닉네임을 '{AccountSessionState.DisplayName}'(으)로 바꿨습니다."
                        : $"{AccountSessionState.DisplayName} 님, 환영합니다!");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"After333 nickname save failed: {ex.Message}");
                if (this == null) return;
                _nicknameSetupView?.ShowError(AccountErrorMessages.Describe(ex, AccountErrorContext.Nickname));
            }
            finally
            {
                _isSavingNickname = false;
                if (this != null)
                {
                    _nicknameSetupView?.SetBusy(false);
                    RefreshUi();
                }
            }
        }

        public void CancelNicknameChangeFromUi()
        {
            if (!_nicknameChangeOpen || _isSavingNickname) return;
            _nicknameChangeOpen = false;
            RefreshUi();
        }

        // Returns an empty string when the change window opened; otherwise the message to show.
        public string OpenNicknameChangeFromSettingsMenu()
        {
            if (IsTutorialPracticeMode) return string.Empty;
            if (!IsNicknameChosen) return "닉네임 정보를 불러오지 못했습니다.\n잠시 후 다시 시도해주세요.";

            if (TryGetNicknameCooldownEnd(out var availableAt))
            {
                return $"{AccountSessionState.DisplayName}  {NicknameRules.FormatPlayerCode(AccountSessionState.PlayerCode)}\n" +
                       $"닉네임은 {availableAt.ToLocalTime():yyyy-MM-dd HH:mm} 이후에 바꿀 수 있습니다.\n" +
                       $"({NicknameRules.ChangeCooldownDays}일에 한 번 변경 가능)";
            }

            if (!CanOpenNicknameChange) return "현재 계정 작업이 끝난 뒤 다시 시도해주세요.";

            _nicknameChangeOpen = true;
            RefreshUi();
            return string.Empty;
        }

        private static bool TryGetNicknameCooldownEnd(out DateTimeOffset availableAt)
        {
            availableAt = default;
            return !string.IsNullOrWhiteSpace(_nicknameChangeAvailableAtUtc) &&
                   DateTimeOffset.TryParse(
                       _nicknameChangeAvailableAtUtc,
                       CultureInfo.InvariantCulture,
                       DateTimeStyles.RoundtripKind,
                       out availableAt) &&
                   availableAt > DateTimeOffset.UtcNow;
        }

        private string BuildAccountDisplayName()
        {
            if (_nicknameRequired) return "닉네임 미설정";
            return string.IsNullOrWhiteSpace(AccountSessionState.DisplayName) ? "계정" : AccountSessionState.DisplayName;
        }

        // Account panel first line: nickname plus the small, dimmed player code. The panel uses
        // rich text only for this; '<' cannot appear in a nickname but is neutralised anyway.
        private string BuildAccountPanelNameLine()
        {
            var name = BuildAccountDisplayName().Replace("<", "＜");
            var code = NicknameRules.FormatPlayerCode(AccountSessionState.PlayerCode);
            if (_nicknameRequired || string.IsNullOrEmpty(code)) return name;
            var codeSize = Mathf.Max(12, Mathf.RoundToInt(_accountInfoFontSize * 0.7f));
            return $"{name} <size={codeSize}><color=#9FB0C4>{code}</color></size>";
        }

        private void AutoAssignNicknameSetupView()
        {
            if (_nicknameSetupView == null &&
                transform.Find(NicknameSetupCanvasName) is RectTransform viewTransform)
            {
                _nicknameSetupView = viewTransform.GetComponent<NicknameSetupView>();
            }
        }

        private void EnsureNicknameSetupView()
        {
            if (_nicknameSetupView == null)
            {
                var viewObject = new GameObject(
                    NicknameSetupCanvasName,
                    typeof(RectTransform),
                    typeof(NicknameSetupView));
                RegisterEditorCreatedObject(viewObject);
                viewObject.transform.SetParent(transform, false);
                _nicknameSetupView = viewObject.GetComponent<NicknameSetupView>();
                viewObject.SetActive(false);
            }

            _nicknameSetupView.EnsureEditableHierarchy();
            _nicknameSetupView.Bind(SubmitNicknameFromUi, CancelNicknameChangeFromUi);
            if (!UnityEngine.Application.isPlaying)
            {
                _nicknameSetupView.gameObject.SetActive(false);
            }
        }

        private void RefreshNicknameSetupUi()
        {
            var visible = !IsTutorialPracticeMode &&
                          _useServerAccount &&
                          AccountSessionState.IsAuthenticated &&
                          !_consentRequired &&
                          !_isAuthenticating &&
                          !ShouldShowConnectionOverlay &&
                          (_nicknameRequired || _nicknameChangeOpen);
            if (!visible)
            {
                if (_nicknameSetupView != null && _nicknameSetupView.IsVisible) _nicknameSetupView.SetVisible(false);
                return;
            }

            if (_nicknameSetupView == null) EnsureNicknameSetupView();
            _nicknameSetupView.Open(!_nicknameRequired, AccountSessionState.DisplayName, AccountSessionState.PlayerCode);
        }
    }
}
