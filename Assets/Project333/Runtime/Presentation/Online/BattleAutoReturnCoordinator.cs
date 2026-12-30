using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Development;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Online
{
    // One app-wide watcher (like AccountSessionGuard) that takes the player from any menu screen back to
    // an interrupted battle as soon as the server reports it (CC-20261212-05). It runs only while a menu
    // screen is registered as a host (never in the battle or tutorial scenes), waits for that screen's
    // own requests to finish, shows a short notice and loads the battle scene with the server's match.
    public sealed class BattleAutoReturnCoordinator : MonoBehaviour
    {
        public const float PollIntervalSeconds = 4f;
        public const float NoticeSeconds = 0.4f;
        public const float HostBusyWaitSeconds = 10f;
        public const int OverlaySortingOrder = 31000;
        public const string OverlayObjectName = "BattleAutoReturnOverlayCanvas";
        public const string NoticeTitle = "진행 중인 전투로 복귀합니다";
        public const string ExhaustedNotice = "진행 중인 전투에 자동으로 복귀하지 못했습니다.";
        public const string ExhaustedNoticeCanvasName = "BattleAutoReturnNoticeCanvas";
        private const float DotIntervalSeconds = 0.45f;

        private static BattleAutoReturnCoordinator s_instance;
        private static readonly List<IBattleAutoReturnHost> s_hosts = new List<IBattleAutoReturnHost>();

        private CancellationTokenSource _pollCancellation;
        private bool _polling;
        private bool _lastPollFailed;
        private bool _clearedForIntro;

        // A completed full lookup (including reserved dungeons) takes priority over onboarding.
        public static bool CanEnterIntro => s_instance != null && s_instance._clearedForIntro &&
            !s_instance._polling && !s_instance._checkRequested && !s_instance._launching &&
            s_instance._focused && !s_instance._paused &&
            s_instance._observedAccountId == AccountSessionState.AccountId;
        private bool _checkRequested = true;
        private bool _includeChallengeInNextCheck = true;
        private float _nextPollTime;
        private bool _focused = true;
        private bool _paused;
        private bool _launching;
        private int _launchSceneHandle;
        private Coroutine _launchRoutine;
        private string _observedAccountId = string.Empty;
        private string _lastExhaustedNoticeKey = string.Empty;
        private GameObject _overlayRoot;
        private Text _overlayTitle;
        private Text _overlayDetail;
        private int _dotCount;
        private float _nextDotAt;

        public static BattleAutoReturnCoordinator Instance => s_instance;

        public static bool IsReturning => s_instance != null && s_instance._launching;

        public static int RegisteredHostCount => s_hosts.Count;

        public bool IsCheckRequested => _checkRequested;

        public bool IsOverlayVisible => _overlayRoot != null && _overlayRoot.activeSelf;

        public string OverlayTitleText => _overlayTitle == null ? string.Empty : _overlayTitle.text;

        public string OverlayDetailText => _overlayDetail == null ? string.Empty : _overlayDetail.text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_instance = null;
            s_hosts.Clear();
            BattleAutoReturnAttempts.Reset();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstalled()
        {
            if (s_instance != null) return;
            var owner = new GameObject("BattleAutoReturnCoordinator");
            DontDestroyOnLoad(owner);
            owner.AddComponent<BattleAutoReturnCoordinator>();
        }

        public static void Register(IBattleAutoReturnHost host)
        {
            if (host == null || s_hosts.Contains(host)) return;
            s_hosts.Add(host);
            RequestCheck();
        }

        public static void Unregister(IBattleAutoReturnHost host)
        {
            if (host != null) s_hosts.Remove(host);
        }

        // Look again as soon as the screen allows it, including a reserved Bonus Dungeon attempt
        // (after sign-in, account refresh, scene entry or the app returning to the foreground).
        public static void RequestCheck()
        {
            if (s_instance == null) return;
            s_instance._clearedForIntro = false;
            s_instance._checkRequested = true;
            s_instance._includeChallengeInNextCheck = true;
        }

        // For a host that polls the server itself (the deck screen): start the return it found.
        public static bool TryStart(BattleAutoReturnTarget target)
        {
            return s_instance != null && s_instance.TryLaunch(target);
        }

        public static bool ShouldPoll(
            bool authenticated,
            bool foreground,
            bool tutorialActive,
            bool inFlight,
            bool launching,
            int hostCount,
            bool hostsAllowLeaving,
            bool hostReportsStatus)
        {
            return authenticated && foreground && !tutorialActive && !inFlight && !launching &&
                   hostCount > 0 && hostsAllowLeaving && !hostReportsStatus;
        }

        public static void ReadHosts(out int count, out bool allowLeaving, out bool reportsStatus)
        {
            count = 0;
            allowLeaving = true;
            reportsStatus = false;
            for (var i = s_hosts.Count - 1; i >= 0; i--)
            {
                var host = s_hosts[i];
                if (host == null || (host is UnityEngine.Object unityObject && unityObject == null))
                {
                    s_hosts.RemoveAt(i);
                    continue;
                }

                count++;
                if (!host.CanLeaveForBattleAutoReturn) allowLeaving = false;
                if (host.ReportsBattleReconnectStatus) reportsStatus = true;
            }
        }

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(this);
                return;
            }

            s_instance = this;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            AccountSessionState.SessionReplaced += HandleSessionReplaced;
            TutorialRuntimeIsolation.Changed += HandleTutorialChanged;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            AccountSessionState.SessionReplaced -= HandleSessionReplaced;
            TutorialRuntimeIsolation.Changed -= HandleTutorialChanged;
            CancelPoll();
            AbortLaunch();
        }

        private void OnDestroy()
        {
            if (s_instance == this) s_instance = null;
        }

        private void OnApplicationFocus(bool focused)
        {
            _focused = focused;
            if (!focused) CancelPoll();
            else RequestCheck();
        }

        private void OnApplicationPause(bool paused)
        {
            _paused = paused;
            if (paused) CancelPoll();
            else RequestCheck();
        }

        private void HandleTutorialChanged(bool active)
        {
            if (!active) return;
            CancelPoll();
            AbortLaunch();
        }

        private void HandleSessionReplaced()
        {
            // AccountSessionGuard sends this device to the login screen; the newest login returns instead.
            CancelPoll();
            AbortLaunch();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (_launching && scene.handle != _launchSceneHandle)
            {
                // The battle scene is loading its match: it shows its own reconnect status from here.
                _launching = false;
                StartCoroutine(HideOverlayAfterFrame());
            }

            _checkRequested = true;
            _includeChallengeInNextCheck = true;
        }

        private void Update()
        {
            if (_launching)
            {
                AnimateOverlayTitle();
                return;
            }

            TrackAccount();
            ReadHosts(out var hostCount, out var allowLeaving, out var reportsStatus);
            if (!ShouldPoll(
                    AccountSessionState.IsAuthenticated && !AccountSessionState.WasSessionReplaced,
                    _focused && !_paused,
                    TutorialRuntimeIsolation.IsActive,
                    _polling,
                    _launching,
                    hostCount,
                    allowLeaving,
                    reportsStatus) ||
                string.IsNullOrWhiteSpace(AccountSessionState.ServerUrl))
            {
                return;
            }

            if (!_checkRequested && Time.unscaledTime < _nextPollTime) return;
            _ = PollAsync();
        }

        private void TrackAccount()
        {
            var accountId = AccountSessionState.AccountId ?? string.Empty;
            if (string.Equals(accountId, _observedAccountId, StringComparison.OrdinalIgnoreCase)) return;
            _observedAccountId = accountId;
            _clearedForIntro = false;
            // Another account (or none): nothing counted or announced for the previous one applies.
            BattleAutoReturnAttempts.Reset();
            _lastExhaustedNoticeKey = string.Empty;
            CancelPoll();
            _checkRequested = true;
            _includeChallengeInNextCheck = true;
        }

        // Daily Dungeon lookups never block the existing checks: an older server without the API is ignored.
        private static async Task<DailyDungeonStatusResponse> TryGetDailyStatusAsync(string endpoint, string token, CancellationToken ct)
        {
            try { return await new DailyDungeonClient(endpoint).GetStatusAsync(token, ct); }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { return null; }
        }

        private static async Task<AiChallengeAttemptResponse> TryGetAttemptAsync(string endpoint, string token,
            string attemptId, CancellationToken ct)
        {
            try { return await new AiChallengeClient(endpoint).GetAttemptAsync(token, attemptId, ct); }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { return null; }
        }

        private async Task PollAsync()
        {
            _polling = true;
            _checkRequested = false;
            var includeChallenge = _includeChallengeInNextCheck;
            _includeChallengeInNextCheck = false;
            var cancellation = new CancellationTokenSource();
            _pollCancellation = cancellation;
            var endpoint = AccountSessionState.ServerUrl;
            var token = AccountSessionState.SessionToken;
            var accountId = AccountSessionState.AccountId;
            var runId = AccountSessionState.ActiveRunId;
            try
            {
                var status = await new GuestAuthClient(endpoint)
                    .GetBattleReconnectStatusAsync(token, cancellation.Token);
                AiChallengeStatusResponse challenge = null;
                DailyDungeonStatusResponse daily = null;
                AiChallengeAttemptResponse liveAttempt = null;
                var hasLiveBattle = status != null && status.ResolvedHasReconnectableBattle;
                if (!hasLiveBattle && includeChallenge)
                {
                    // A reserved attempt only appears through this account's own start request, so it is
                    // checked on entry/sign-in/resume rather than on every interval.
                    if (!string.IsNullOrWhiteSpace(runId))
                        challenge = await new AiChallengeClient(endpoint).GetStatusAsync(token, cancellation.Token);
                    daily = await TryGetDailyStatusAsync(endpoint, token, cancellation.Token);
                }
                else if (hasLiveBattle && status.ResolvedIsAiChallenge &&
                         !string.IsNullOrWhiteSpace(status.ResolvedAiChallengeAttemptId))
                {
                    // A dungeon battle: the attempt says whether it is a Daily Dungeon battle (CC-20261212-08).
                    liveAttempt = await TryGetAttemptAsync(endpoint, token, status.ResolvedAiChallengeAttemptId, cancellation.Token);
                }

                _lastPollFailed = false;
                if (cancellation.IsCancellationRequested || this == null ||
                    !IsSameAccountContext(endpoint, token, accountId))
                {
                    return;
                }

                if (BattleAutoReturnRules.TryResolve(accountId, runId, status, challenge, out var target))
                {
                    BattleAutoReturnRules.ApplyDailyDungeonBinding(target, liveAttempt);
                    _clearedForIntro = false;
                    TryLaunch(target);
                }
                else if (BattleAutoReturnRules.TryResolveDailyReserved(accountId, daily, out var dailyTarget))
                {
                    BattleAutoReturnRules.ApplyDailyDungeonBinding(dailyTarget, daily.PendingAttempt);
                    _clearedForIntro = false;
                    TryLaunch(dailyTarget);
                }
                else if (includeChallenge && !_checkRequested && status != null)
                {
                    _clearedForIntro = true;
                }
            }
            catch (OperationCanceledException)
            {
                _includeChallengeInNextCheck |= includeChallenge;
            }
            catch (AccountSessionReplacedException)
            {
                // AccountSessionState publishes the replacement; nothing to return to on this device.
            }
            catch (Exception ex)
            {
                // A failed check proves nothing about the battle: look again on the next interval.
                _includeChallengeInNextCheck |= includeChallenge;
                if (!_lastPollFailed)
                {
                    Debug.LogWarning($"After333 battle auto-return check failed: {ex.Message}");
                }

                _lastPollFailed = true;
            }
            finally
            {
                if (_pollCancellation == cancellation) _pollCancellation = null;
                cancellation.Dispose();
                _polling = false;
                _nextPollTime = Time.unscaledTime + PollIntervalSeconds;
            }
        }

        private static bool IsSameAccountContext(string endpoint, string token, string accountId)
        {
            return AccountSessionState.IsAuthenticated &&
                   !AccountSessionState.WasSessionReplaced &&
                   string.Equals(endpoint, AccountSessionState.ServerUrl, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(token, AccountSessionState.SessionToken, StringComparison.Ordinal) &&
                   string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase);
        }

        private bool TryLaunch(BattleAutoReturnTarget target)
        {
            if (_launching ||
                target == null ||
                TutorialRuntimeIsolation.IsActive ||
                !AccountSessionState.IsAuthenticated ||
                AccountSessionState.WasSessionReplaced ||
                !string.Equals(target.AccountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            ReadHosts(out var hostCount, out var allowLeaving, out _);
            if (hostCount == 0 || !allowLeaving) return false;

            var battleSceneName = DraftRunSessionState.BattleSceneName;
            if (string.IsNullOrWhiteSpace(battleSceneName) ||
                !UnityEngine.Application.CanStreamedLevelBeLoaded(battleSceneName))
            {
                Debug.LogWarning($"After333 battle auto-return cannot load the battle scene '{battleSceneName}'.");
                return false;
            }

            var now = Time.realtimeSinceStartupAsDouble;
            var decision = BattleAutoReturnAttempts.Evaluate(target.AccountId, target.MatchId, now);
            if (decision == BattleAutoReturnDecision.Exhausted)
            {
                PresentExhaustedNotice(target);
                return false;
            }

            if (decision != BattleAutoReturnDecision.Allowed) return false;

            // Counted only when the battle scene is really loaded (below): a return dropped during the
            // notice (another scene opened first, sign-out) is not a failed attempt.
            _launching = true;
            CancelPoll();
            _launchSceneHandle = SceneManager.GetActiveScene().handle;
            ShowOverlay(BattleAutoReturnRules.BuildNoticeDetail(target));
            Debug.Log(
                $"[After333 BattleAutoReturn] returning match={target.MatchId} kind={target.Kind} " +
                $"remaining={target.RemainingSeconds}s previousAttempts={BattleAutoReturnAttempts.CountFor(target.AccountId, target.MatchId)}");
            _launchRoutine = StartCoroutine(LaunchAfterNotice(target));
            return true;
        }

        private IEnumerator LaunchAfterNotice(BattleAutoReturnTarget target)
        {
            // Long enough to read the notice; the menu underneath no longer accepts input.
            yield return new WaitForSecondsRealtime(NoticeSeconds);
            var busyDeadline = Time.unscaledTime + HostBusyWaitSeconds;
            while (true)
            {
                ReadHosts(out var hostCount, out var allowLeaving, out _);
                if (TutorialRuntimeIsolation.IsActive ||
                    !AccountSessionState.IsAuthenticated ||
                    AccountSessionState.WasSessionReplaced ||
                    !string.Equals(target.AccountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase) ||
                    SceneManager.GetActiveScene().handle != _launchSceneHandle ||
                    hostCount == 0 ||
                    (!allowLeaving && Time.unscaledTime >= busyDeadline))
                {
                    _launchRoutine = null;
                    AbortLaunch();
                    yield break;
                }

                if (allowLeaving) break;
                yield return null;
            }

            _launchRoutine = null;
            try
            {
                BattleAutoReturnAttempts.Record(target.AccountId, target.MatchId, Time.realtimeSinceStartupAsDouble);
                BattleAutoReturnRules.QueueBattleLaunch(target);
                if (target.Kind == BattleAutoReturnKind.ReservedAiChallenge)
                {
                    // Same as continuing it from the deck screen: the server keeps the reserved attempt.
                    new AiChallengeClient(AccountSessionState.ServerUrl).AcknowledgePendingAttempt();
                    if (target.IsDailyDungeon) new DailyDungeonClient(AccountSessionState.ServerUrl).AcknowledgePendingAttempt();
                }

                SceneManager.LoadScene(DraftRunSessionState.BattleSceneName);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"After333 battle auto-return launch failed: {ex.Message}");
                DraftRunSessionState.PrepareForUnavailableBattleReturn();
                AbortLaunch();
            }
        }

        private void AbortLaunch()
        {
            if (_launchRoutine != null)
            {
                StopCoroutine(_launchRoutine);
                _launchRoutine = null;
            }

            _launching = false;
            HideOverlay();
            _nextPollTime = Time.unscaledTime + PollIntervalSeconds;
        }

        private void CancelPoll()
        {
            _pollCancellation?.Cancel();
        }

        private void PresentExhaustedNotice(BattleAutoReturnTarget target)
        {
            if (string.Equals(_lastExhaustedNoticeKey, target.Key, StringComparison.Ordinal)) return;
            _lastExhaustedNoticeKey = target.Key;
            Debug.LogWarning(
                $"[After333 BattleAutoReturn] stopped after {BattleAutoReturnAttempts.MaxConsecutiveAttempts} attempts: match={target.MatchId}");
            SimpleNoticeToast.Show(
                ExhaustedNoticeCanvasName, After333Localization.T("battle.auto_return_exhausted", ExhaustedNotice));
        }

        private IEnumerator HideOverlayAfterFrame()
        {
            yield return null;
            if (!_launching) HideOverlay();
        }

        private void ShowOverlay(string detail)
        {
            EnsureOverlay();
            _dotCount = 0;
            _nextDotAt = Time.unscaledTime + DotIntervalSeconds;
            _overlayTitle.text = LocalizedNoticeTitle;
            _overlayDetail.text = detail ?? string.Empty;
            _overlayRoot.SetActive(true);
        }

        private static string LocalizedNoticeTitle => After333Localization.T("battle.auto_return_title", NoticeTitle);

        private void HideOverlay()
        {
            if (_overlayRoot != null) _overlayRoot.SetActive(false);
        }

        private void AnimateOverlayTitle()
        {
            if (_overlayTitle == null || !IsOverlayVisible || Time.unscaledTime < _nextDotAt) return;
            _dotCount = (_dotCount + 1) % 4;
            _nextDotAt = Time.unscaledTime + DotIntervalSeconds;
            _overlayTitle.text = LocalizedNoticeTitle + new string('.', _dotCount);
        }

        private void EnsureOverlay()
        {
            if (_overlayRoot != null && _overlayTitle != null && _overlayDetail != null) return;

            _overlayRoot = new GameObject(
                OverlayObjectName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            _overlayRoot.transform.SetParent(transform, false);
            var canvas = _overlayRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the login gate and settings gear: nothing in the menu reacts while it leaves.
            canvas.sortingOrder = OverlaySortingOrder;
            var scaler = _overlayRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var backdrop = CreateImage("Backdrop", _overlayRoot.transform, Vector2.zero, Vector2.one);
            backdrop.color = new Color(0f, 0f, 0f, 0.62f);
            backdrop.raycastTarget = true;

            var panel = CreateImage("Panel", _overlayRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            panel.rectTransform.sizeDelta = new Vector2(720f, 230f);
            NoticeTheme.Panel(panel, true);

            _overlayTitle = CreateText("TitleText", panel.transform, new Vector2(0f, 0.52f), new Vector2(1f, 0.92f));
            NoticeTheme.Text(_overlayTitle, 34);
            _overlayDetail = CreateText("DetailText", panel.transform, new Vector2(0f, 0.08f), new Vector2(1f, 0.52f));
            NoticeTheme.Text(_overlayDetail, 24);
            _overlayDetail.color = new Color(0.78f, 0.84f, 0.9f, 1f);
            _overlayRoot.SetActive(false);
        }

        private static Image CreateImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go.GetComponent<Image>();
        }

        private static Text CreateText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(28f, 0f);
            rect.offsetMax = new Vector2(-28f, 0f);
            return go.GetComponent<Text>();
        }
    }
}
