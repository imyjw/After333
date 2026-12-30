using Project333.Runtime.Application.Accounts;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // 2026-12-10 (CC-20261210-02): tapping the account panel opens the profile window
    // (nickname, player code with copy icon, current run). The tap target and the window are
    // added at runtime only, so the saved scene does not change.
    public sealed partial class GameStartSceneController
    {
        private AccountProfileView _accountProfileView;
        private Button _accountInfoPanelButton;

        public AccountProfileView AccountProfileView => _accountProfileView;
        public bool IsAccountProfileOpen => _accountProfileView != null && _accountProfileView.IsOpen;

        public bool CanOpenAccountProfile =>
            !IsTutorialPracticeMode &&
            _useServerAccount &&
            AccountSessionState.IsAuthenticated &&
            !IsAccountSetupPending &&
            !_isAuthenticating;

        public void OpenAccountProfileFromUi()
        {
            if (!CanOpenAccountProfile) return;
            if (_accountProfileView == null)
            {
                _accountProfileView = AccountProfileView.Create(gameObject.scene);
                _accountProfileView.ChangeNickname += OpenNicknameChangeFromSettingsMenu;
            }

            _accountProfileView.Show(BuildAccountDisplayName(), AccountSessionState.PlayerCode, BuildRunSummaryText());
        }

        public void CloseAccountProfile()
        {
            if (_accountProfileView != null) _accountProfileView.Close();
        }

        // The account panel becomes a button (runtime / tests only; never saved into the scene).
        public void EnsureAccountProfileTapTarget()
        {
            if (_accountInfoPanel == null) return;
            if (_accountInfoPanelButton == null)
            {
                _accountInfoPanelButton = _accountInfoPanel.GetComponent<Button>();
                if (_accountInfoPanelButton == null)
                {
                    _accountInfoPanelButton = _accountInfoPanel.gameObject.AddComponent<Button>();
                    _accountInfoPanelButton.hideFlags = HideFlags.DontSave;
                }

                _accountInfoPanelButton.transition = Selectable.Transition.ColorTint;
                _accountInfoPanelButton.targetGraphic = _accountInfoPanel.GetComponent<Image>();
                var colors = _accountInfoPanelButton.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = Color.white;
                colors.pressedColor = new Color(0.78f, 0.82f, 0.88f, 1f);
                colors.disabledColor = Color.white;
                _accountInfoPanelButton.colors = colors;
                _accountInfoPanelButton.onClick.RemoveListener(OpenAccountProfileFromUi);
                _accountInfoPanelButton.onClick.AddListener(OpenAccountProfileFromUi);
            }
        }

        private void RefreshAccountProfileUi()
        {
            if (UnityEngine.Application.isPlaying) EnsureAccountProfileTapTarget();
            var canOpen = CanOpenAccountProfile;
            if (_accountInfoPanelButton != null)
            {
                _accountInfoPanelButton.interactable = canOpen;
                var panelImage = _accountInfoPanel != null ? _accountInfoPanel.GetComponent<Image>() : null;
                if (panelImage != null) panelImage.raycastTarget = canOpen;
            }

            if (!IsAccountProfileOpen) return;
            if (!canOpen)
            {
                _accountProfileView.Close();
                return;
            }

            _accountProfileView.Refresh(BuildAccountDisplayName(), AccountSessionState.PlayerCode, BuildRunSummaryText());
        }

        private void DestroyAccountProfileView()
        {
            if (_accountProfileView == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(_accountProfileView.gameObject);
            else DestroyImmediate(_accountProfileView.gameObject);
            _accountProfileView = null;
        }
    }
}
