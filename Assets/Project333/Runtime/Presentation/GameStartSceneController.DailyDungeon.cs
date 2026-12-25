using System;
using System.Threading;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // Daily Dungeon entry (요일 던전, CC-20261212-08): a button between "게임 시작" and "상점" that opens the deck
    // screen in Daily Dungeon mode. Always available to a signed-in account (no tutorial gate, no tickets).
    public sealed partial class GameStartSceneController
    {
        public const string DailyDungeonButtonName = "DailyDungeonButton";
        private const float DailyDungeonStatusRefreshSeconds = 30f;

        private Button _dailyDungeonButton;
        private Text _dailyDungeonButtonLabel;
        private CancellationTokenSource _dailyDungeonStatusCancellation;
        private float _nextDailyDungeonStatusRefresh;
        private bool _isLoadingDailyDungeonStatus;

        public Button DailyDungeonButton => _dailyDungeonButton;

        // Copies the shop button's look so the new button matches the column it sits in. A button saved in the
        // scene (after the user saves it in the Editor) is reused, so its authored position and style stay.
        private void EnsureDailyDungeonButton()
        {
            if (_shopButton == null) return;
            var parent = _shopButton.transform.parent;
            if (_dailyDungeonButton == null && parent != null && parent.Find(DailyDungeonButtonName) is Transform existing)
                _dailyDungeonButton = existing.GetComponent<Button>();
            if (_dailyDungeonButton == null)
            {
                var clone = Instantiate(_shopButton.gameObject, parent, false);
                clone.name = DailyDungeonButtonName;
                _dailyDungeonButton = clone.GetComponent<Button>();
                // The clone must not keep the shop button's persistent click target.
                _dailyDungeonButton.onClick = new Button.ButtonClickedEvent();
                var startIndex = _startGameButton != null && _startGameButton.transform.parent == parent
                    ? _startGameButton.transform.GetSiblingIndex() + 1
                    : _shopButton.transform.GetSiblingIndex();
                clone.transform.SetSiblingIndex(startIndex);
                _editorAuthoringChangeCount++;
            }
            _dailyDungeonButtonLabel = _dailyDungeonButton.GetComponentInChildren<Text>(true);
            _dailyDungeonButton.onClick.RemoveListener(OpenDailyDungeonFromUi);
            _dailyDungeonButton.onClick.AddListener(OpenDailyDungeonFromUi);
            RefreshDailyDungeonButton();
        }

        private void RefreshDailyDungeonButton()
        {
            if (_dailyDungeonButton == null) return;
            if (IsTutorialPracticeMode)
            {
                _dailyDungeonButton.interactable = false;
                if (_dailyDungeonButtonLabel != null) _dailyDungeonButtonLabel.text = After333Localization.T("start.daily_dungeon");
                return;
            }
            _dailyDungeonButton.gameObject.SetActive(_useServerAccount);
            _dailyDungeonButton.interactable =
                AccountSessionState.IsAuthenticated &&
                !_isAuthenticating &&
                !_serverUnreachable &&
                !IsAccountSetupPending &&
                !IsAccountAuthBusy &&
                !_isStartingRun;
            if (_dailyDungeonButtonLabel != null)
            {
                DailyDungeonSessionState.EnsureAccountScope(AccountSessionState.AccountId);
                _dailyDungeonButtonLabel.text = AccountSessionState.IsAuthenticated
                    ? BuildLocalizedDailyDungeonButtonLabel(DailyDungeonSessionState.LastStatus)
                    : After333Localization.T("start.daily_dungeon");
            }
            var status = DailyDungeonSessionState.LastStatus;
            var done = AccountSessionState.IsAuthenticated && IsDailyComplete(status);
            _dailyDungeonIconAnimator?.SetSubdued(done);
            if (_dailyDoneMark != null) _dailyDoneMark.gameObject.SetActive(done);
            RefreshDailyDungeonIconVisual();
        }

        private static bool IsDailyComplete(DailyDungeonStatusResponse status) =>
            status != null && status.AttemptLimit > 0 && status.RemainingAttempts <= 0;

        private static string BuildLocalizedDailyDungeonButtonLabel(DailyDungeonStatusResponse status)
        {
            var title = After333Localization.T("start.daily_dungeon");
            if (status == null || status.AttemptLimit <= 0) return title;
            if (IsDailyComplete(status)) return title + "\n" + After333Localization.T("start.daily_done");
            var kind = ResolveLocalizedDailyKind(status.RewardKind);
            var remaining = Math.Min(status.AttemptLimit, status.RemainingAttempts);
            return title + "\n" + (string.IsNullOrEmpty(kind)
                ? $"{remaining}/{status.AttemptLimit}"
                : After333Localization.Tf("start.daily_detail", kind, remaining, status.AttemptLimit));
        }

        private static string ResolveLocalizedDailyKind(string rewardKind)
        {
            switch (rewardKind)
            {
                case DailyDungeonClient.RewardGold: return After333Localization.T("start.daily_kind_gold");
                case DailyDungeonClient.RewardCardPack: return After333Localization.T("start.daily_kind_card");
                case DailyDungeonClient.RewardStardust: return After333Localization.T("start.daily_kind_stardust");
                case DailyDungeonClient.RewardTickets: return After333Localization.T("start.daily_kind_ticket");
                default: return string.Empty;
            }
        }

        private void UpdateDailyDungeonStatus()
        {
            if (IsTutorialPracticeMode || _isLoadingDailyDungeonStatus || !UnityEngine.Application.isPlaying) return;
            if (!AccountSessionState.IsAuthenticated || _isAuthenticating || IsAccountAuthBusy) return;
            if (Time.unscaledTime < _nextDailyDungeonStatusRefresh) return;
            _nextDailyDungeonStatusRefresh = Time.unscaledTime + DailyDungeonStatusRefreshSeconds;
            RefreshDailyDungeonStatusAsync();
        }

        private async void RefreshDailyDungeonStatusAsync()
        {
            _isLoadingDailyDungeonStatus = true;
            _dailyDungeonStatusCancellation?.Cancel();
            _dailyDungeonStatusCancellation?.Dispose();
            var cancellation = _dailyDungeonStatusCancellation = new CancellationTokenSource();
            var accountId = AccountSessionState.AccountId;
            try
            {
                var status = await new DailyDungeonClient(AccountServerUrl)
                    .GetStatusAsync(AccountSessionState.SessionToken, cancellation.Token);
                if (this == null || cancellation.IsCancellationRequested ||
                    !string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase)) return;
                DailyDungeonSessionState.EnsureAccountScope(accountId);
                DailyDungeonSessionState.ApplyStatus(status);
                RefreshDailyDungeonButton();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Debug.LogWarning("After333 Daily Dungeon status refresh failed: " + ex.Message); }
            finally
            {
                _isLoadingDailyDungeonStatus = false;
            }
        }

        private void CancelDailyDungeonStatus()
        {
            _dailyDungeonStatusCancellation?.Cancel();
            _dailyDungeonStatusCancellation?.Dispose();
            _dailyDungeonStatusCancellation = null;
            _isLoadingDailyDungeonStatus = false;
            _nextDailyDungeonStatusRefresh = 0f;
        }

        public void OpenDailyDungeonFromUi()
        {
            if (IsTutorialPracticeMode) return;
            if (!AccountSessionState.IsAuthenticated)
            {
                SetStatus(After333Localization.T("start.login_required_action"));
                RefreshUi();
                return;
            }
            var sceneName = ResolveDraftSceneName();
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SetStatus(After333Localization.T("start.scene_missing_deck"));
                RefreshUi();
                return;
            }
            DailyDungeonSessionState.Enter(AccountSessionState.AccountId);
            SceneManager.LoadScene(sceneName);
        }
    }
}
