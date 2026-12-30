using System;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Online;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    public sealed partial class GameStartSceneController
    {
        private OnboardingProgress _introAccount;
        private OnboardingResponse _introState;
        private RectTransform _introGate;
        private GameObject _introResumePanel;
        private bool _introWriting;
        private float _introWaitUntil;
        private CancellationTokenSource _introLifetime;

        private bool DeferNoticeForIntro => _isAuthenticating || _isGoogleAuthBusy ||
            IsAccountSetupPending || _introState != null || _introWriting;

        // Load alongside the account profile, but do not turn a missing/old API into a failed login.
        private async Task LoadIntroProgressAsync(GuestAuthClient client, CancellationToken cancellation)
        {
            CancelIntroCheck();
            FirstRealDeckBuildingGuideBridge.Clear();
            if (string.IsNullOrEmpty(AccountSessionState.AccountId) ||
                string.IsNullOrEmpty(AccountSessionState.ServerUrl)) return;

            var account = new OnboardingProgress(AccountSessionState.ServerUrl, AccountSessionState.AccountId);
            _introAccount = account;
            _introLifetime = new CancellationTokenSource();
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellation, _introLifetime.Token);
            budget.CancelAfter(TimeSpan.FromSeconds(6));
            try
            {
                var state = await account.SyncAsync(client, budget.Token);
                if (this == null || _introAccount != account || budget.IsCancellationRequested ||
                    state == null || !account.IsCurrent || (!state.RequiresIntro && !state.IsFinal)) return;
                FirstRealDeckBuildingGuideBridge.Configure(!state.GuideSeen && !account.GuidePending,
                    () => SaveDeckGuide(account), () => account.IsCurrent);
                if (state.RequiresIntro && string.IsNullOrEmpty(account.PendingResult) &&
                    !AccountSessionState.HasResumableRun && !AccountSessionState.HasUnclaimedLatestRunRewards &&
                    !HasPendingRunRewardPresentation)
                    _introState = state;
            }
            catch (OperationCanceledException) { cancellation.ThrowIfCancellationRequested(); }
            catch (AccountSessionReplacedException) { throw; }
            catch (Exception ex)
            {
                Debug.LogWarning("Intro check deferred until the next account refresh: " + ex.GetType().Name);
            }
        }

        private static async void SaveDeckGuide(OnboardingProgress account)
        {
            if (!account.IsCurrent || TutorialRuntimeIsolation.IsActive) return;
            account.QueueGuide();
            try
            {
                await account.SyncAsync(new GuestAuthClient(AccountSessionState.ServerUrl), CancellationToken.None);
            }
            catch (Exception ex) { Debug.LogWarning("Deck guide sync deferred: " + ex.GetType().Name); }
        }

        private void CancelIntroCheck()
        {
            _introLifetime?.Cancel();
            _introLifetime?.Dispose();
            _introLifetime = null;
            _introAccount = null;
            _introState = null;
            _introWriting = false;
            _introWaitUntil = 0;
            if (_introGate != null) _introGate.gameObject.SetActive(false);
        }

        private void UpdateIntroEntry()
        {
            if (_introState == null) return;
            if (_introAccount == null || !_introAccount.IsCurrent || _isStartingRun ||
                AccountSessionState.HasResumableRun || _serverUnreachable || _authFailed || BattleAutoReturnCoordinator.IsReturning)
            {
                CancelIntroCheck();
                RefreshStartNoticeBanner();
                return;
            }

            if (!CanLeaveForBattleAutoReturn || _introWriting || IsTutorialSelectionOpen) return;
            if (!IsNicknameChosen || _consentVerifiedKey != CurrentConsentKey)
            {
                // Failed profile/consent requests are not evidence of a ready account.
                CancelIntroCheck();
                RefreshStartNoticeBanner();
                return;
            }

            if (_introWaitUntil == 0)
            {
                _introWaitUntil = Time.unscaledTime + 10f;
                SetIntroGate(false);
            }
            // Once the restart question is visible, background polling must not time it out.
            if (_introResumePanel.activeSelf) return;
            if (!BattleAutoReturnCoordinator.CanEnterIntro)
            {
                if (Time.unscaledTime >= _introWaitUntil)
                {
                    CancelIntroCheck();
                    RefreshStartNoticeBanner();
                }
                return;
            }

            if (_introState.Status == "InProgress")
            {
                if (!_introResumePanel.activeSelf) SetIntroGate(true);
                return;
            }
            StartIntroForAccount();
        }

        private async void StartIntroForAccount()
        {
            var account = _introAccount;
            if (_introWriting || account == null || !account.IsCurrent || _introState == null ||
                !CanLeaveForBattleAutoReturn || !BattleAutoReturnCoordinator.CanEnterIntro) return;
            _introWriting = true;
            SetIntroGate(false);
            var token = AccountSessionState.SessionToken;
            try
            {
                using var budget = CancellationTokenSource.CreateLinkedTokenSource(_introLifetime.Token);
                budget.CancelAfter(TimeSpan.FromSeconds(8));
                var state = await new GuestAuthClient(AccountServerUrl).OnboardingAsync(token, "Start", budget.Token);
                if (this == null || _introAccount != account || !account.IsCurrent ||
                    token != AccountSessionState.SessionToken || state?.Status != "InProgress" ||
                    !CanLeaveForBattleAutoReturn || !BattleAutoReturnCoordinator.CanEnterIntro) return;
                // This callback can outlive the start scene. Queue only; the next authenticated
                // start scene syncs the result after tutorial isolation has ended.
                IntroTutorialEntry.OpenIntroScene(state.HasUnclaimedGift,
                    result => account.QueueResult(result.Status.ToString()));
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Debug.LogWarning("Intro launch deferred: " + ex.GetType().Name); }
            finally
            {
                if (this != null && _introAccount == account)
                {
                    CancelIntroCheck();
                    RefreshStartNoticeBanner();
                }
            }
        }

        private async void SkipInterruptedIntro()
        {
            var account = _introAccount;
            if (account == null || !account.IsCurrent || _introWriting || _introState?.Status != "InProgress") return;
            account.QueueResult("Skipped");
            CancelIntroCheck();
            RefreshStartNoticeBanner();
            try
            {
                await account.SyncAsync(new GuestAuthClient(AccountServerUrl), CancellationToken.None);
            }
            catch (Exception ex) { Debug.LogWarning("Intro skip sync deferred: " + ex.GetType().Name); }
        }

        private void SetIntroGate(bool resume)
        {
            if (_introGate == null)
            {
                _introGate = new GameObject("IntroEntryGate", typeof(RectTransform), typeof(Canvas),
                    typeof(GraphicRaycaster), typeof(Image)).GetComponent<RectTransform>();
                _introGate.SetParent(transform, false);
                _introGate.anchorMin = Vector2.zero;
                _introGate.anchorMax = Vector2.one;
                _introGate.offsetMin = _introGate.offsetMax = Vector2.zero;
                var canvas = _introGate.GetComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 30001;
                _introGate.GetComponent<Image>().color = new Color(0, 0, 0, .65f);
                var panel = StartMenuStyle.Decoration(_introGate, "ResumeIntro", Vector2.one * .5f,
                    Vector2.zero, new Vector2(840, 410), null, Color.white);
                StartMenuStyle.Frame(panel);
                panel.color = new Color32(20, 28, 46, 255);
                _introResumePanel = panel.gameObject;
                var title = DialogLabel(panel.transform, "Title", 120, 36);
                title.text = "첫 전투 연습";
                title.color = StartMenuStyle.Gold;
                DialogLabel(panel.transform, "Hint", 18, 28).text = "지난번에 연습을 마치지 못했어요.\n처음부터 다시 시작할까요?";
                DialogAction(panel.transform, "Restart", -140, StartIntroForAccount).text = "다시 시작";
                DialogAction(panel.transform, "Skip", 140, SkipInterruptedIntro).text = "스킵";
                DialogLabel(_introGate, "Waiting", 0, 29).text = "첫 전투 연습을 준비하고 있습니다.";
            }
            _introGate.gameObject.SetActive(true);
            _introResumePanel.SetActive(resume);
            _introGate.Find("Waiting").gameObject.SetActive(!resume);
        }
    }
}
