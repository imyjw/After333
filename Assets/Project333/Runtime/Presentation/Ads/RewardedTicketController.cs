using System;
using Project333.Runtime.Presentation.Tutorial;
using System.Threading;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Ads;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Shop;
using Project333.Runtime.Presentation.Startup;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Project333.Runtime.Presentation.Ads
{
    [DisallowMultipleComponent]
    public sealed class RewardedTicketController : MonoBehaviour
    {
        private const string ProviderUserIdKey = "After333.LevelPlayProviderUserId";
        private const string LevelPlayAppKeyPreference = "After333.LevelPlayAppKey";
        private const string RewardedAdUnitIdPreference = "After333.RewardedAdUnitId";
        private const string PlacementNamePreference = "After333.RewardedAdPlacement";

        [Header("LevelPlay Dashboard")]
        [Tooltip("LevelPlay 대시보드의 Android App Key입니다.")]
        [SerializeField] private string _levelPlayAppKey = string.Empty;
        [Tooltip("LevelPlay 대시보드의 Rewarded Ad Unit ID입니다.")]
        [SerializeField] private string _rewardedAdUnitId = string.Empty;
        [SerializeField] private string _placementName = "start_ticket_reward";

        [Header("Server")]
        [SerializeField] private string _accountServerUrl = Project333ServerEndpointSettings.LocalHttpUrl;

        [Header("Editable UI")]
        [SerializeField] private RectTransform _uiParent;
        [SerializeField] private Button _watchAdButton;
        [SerializeField] private Text _watchAdButtonLabel;
        [SerializeField] private Text _rewardedAdStatusText;
        [SerializeField] private Vector2 _buttonSize = new Vector2(260f, 72f);
        [SerializeField] private Vector2 _buttonPosition = new Vector2(290f, -220f);
        [SerializeField] private Vector2 _statusSize = new Vector2(300f, 52f);
        [SerializeField] private Vector2 _statusPosition = new Vector2(290f, -282f);
        [SerializeField] private Color _buttonColor = new Color(0.12f, 0.48f, 0.25f, 0.96f);
        [SerializeField] private Color _buttonTextColor = Color.white;
        [SerializeField] private Color _statusTextColor = new Color(0.86f, 1f, 0.9f, 1f);
        [SerializeField] private int _buttonFontSize = 24;
        [SerializeField] private int _statusFontSize = 18;

        private GameStartSceneController _startSceneController;
        private ShopSceneController _shopSceneController;
        private IRewardedAdService _adService;
        private CancellationTokenSource _cancellation;
        private string _providerUserId = string.Empty;
        private string _lastStatusMessage = string.Empty;
        private bool _isRequestingAttempt;
        private float _nextUiRefresh;
        private string _displayOwner;
        private string _displaySession;
        private string _displayServer;
        private string _lastDiagnostic;
        private string _shopShownAdAttemptId = string.Empty;
        private string _shopShownAdUrl = string.Empty;
        private string _shopShownAdOwner = string.Empty;
        private string _shopShownAdSessionToken = string.Empty;
        private bool _buttonNeedsDefaultLayout;
        private bool _buttonLabelNeedsDefaultLayout;
        private bool _statusNeedsDefaultLayout;
        private bool _subscribedLanguageChanged;
#if UNITY_EDITOR
        private bool _editorRefreshQueued;
#endif

        private bool DailyLimitReached => _shopSceneController != null && _shopSceneController.RemainingDailyRewards == 0;

        internal void ClearDailyLimitNotice()
        {
            if (DailyLimitReached) _lastStatusMessage = string.Empty;
        }

        public bool IsRewardInteractionActive => _isRequestingAttempt || (_adService?.IsShowing ?? false);
        public Button WatchAdButton => _watchAdButton;

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_levelPlayAppKey) &&
            !string.IsNullOrWhiteSpace(_rewardedAdUnitId);

        private bool _tutorialAdLoaded;
        private bool IsTutorialAdMode => _tutorialAdLoaded || TutorialRuntimeIsolation.IsActive;

        private string AccountServerUrl => Project333ServerEndpointSettings.ResolveHttpUrl(_accountServerUrl);

        private void Awake()
        {
            if (IsTutorialAdMode)
            {
                _tutorialAdLoaded = true;
                _startSceneController = GetComponent<GameStartSceneController>();
                _shopSceneController = GetComponent<ShopSceneController>();
                if (IsLegacyStartSceneHost()) { SetEditableUiActive(false); enabled = false; return; }
                EnsureEditableHierarchy(); return;
            }
            _startSceneController = GetComponent<GameStartSceneController>();
            _shopSceneController = GetComponent<ShopSceneController>();
            if (IsLegacyStartSceneHost())
            {
                PersistConfiguration();
                SetEditableUiActive(false);
                enabled = false;
                return;
            }

            RestorePersistedConfiguration();
            EnsureEditableHierarchy();
        }

        private void OnEnable()
        {
            SubscribeLanguageChanged();
            if (IsTutorialAdMode)
            {
                _tutorialAdLoaded = true;
                _startSceneController = GetComponent<GameStartSceneController>();
                _shopSceneController = GetComponent<ShopSceneController>();
                if (IsLegacyStartSceneHost()) { SetEditableUiActive(false); enabled = false; return; }
                EnsureEditableHierarchy(); return;
            }
            _startSceneController = GetComponent<GameStartSceneController>();
            _shopSceneController = GetComponent<ShopSceneController>();
            if (IsLegacyStartSceneHost())
            {
                PersistConfiguration();
                SetEditableUiActive(false);
                enabled = false;
                return;
            }

            RestorePersistedConfiguration();
            EnsureEditableHierarchy();
            CancelOperations();
            _cancellation = new CancellationTokenSource();
            SyncAdContext();
            _providerUserId = LoadOrCreateProviderUserId();
            _adService = RewardedAdServiceRegistry.Shared;
            _adService.StateChanged += HandleAdStateChanged;
            RewardedAdRecovery.Resolved += HandleAdResolved;
            _adService.Initialize(_levelPlayAppKey, _providerUserId, _rewardedAdUnitId);
            RefreshUi();
        }

        private void OnDisable()
        {
            ClearTrackedShopAdAttempt(null);
            UnsubscribeLanguageChanged();
            UnsubscribeAdService();
            CancelOperations();
        }

        private void OnDestroy()
        {
            ClearTrackedShopAdAttempt(null);
            UnsubscribeLanguageChanged();
            UnsubscribeAdService();
            CancelOperations();
        }

        private void SubscribeLanguageChanged()
        {
            if (_subscribedLanguageChanged) return;
            After333Localization.LanguageChanged += HandleLanguageChanged;
            _subscribedLanguageChanged = true;
        }

        private void UnsubscribeLanguageChanged()
        {
            if (!_subscribedLanguageChanged) return;
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            _subscribedLanguageChanged = false;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            _lastStatusMessage = After333Localization.Relocalize(_lastStatusMessage, "ad.");
            RefreshUi();
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (_editorRefreshQueued)
            {
                return;
            }

            _editorRefreshQueued = true;
            EditorApplication.delayCall += MaterializeAfterValidation;
#else
            EnsureEditableHierarchy();
#endif
        }

#if UNITY_EDITOR
        private void MaterializeAfterValidation()
        {
            _editorRefreshQueued = false;
            if (this == null)
            {
                return;
            }

            EnsureEditableHierarchy();
        }
#endif

        [ContextMenu("Ensure Editable Rewarded Ad UI")]
        public void EnsureEditableHierarchy()
        {
            if (IsLegacyStartSceneHost())
            {
                SetEditableUiActive(false);
                return;
            }

            AutoAssignUi();
            var parent = ResolveUiParent();
            if (parent == null)
            {
                return;
            }

            if (_watchAdButton == null)
            {
                var buttonObject = new GameObject(
                    "WatchRewardedAdButton",
                    typeof(RectTransform),
                    typeof(Image),
                    typeof(Button));
                RegisterCreatedObject(buttonObject);
                buttonObject.transform.SetParent(parent, false);
                _watchAdButton = buttonObject.GetComponent<Button>();
                _buttonNeedsDefaultLayout = true;
            }

            if (_watchAdButtonLabel == null)
            {
                var labelObject = new GameObject(
                    "WatchRewardedAdButtonLabel",
                    typeof(RectTransform),
                    typeof(Text));
                RegisterCreatedObject(labelObject);
                labelObject.transform.SetParent(_watchAdButton.transform, false);
                _watchAdButtonLabel = labelObject.GetComponent<Text>();
                _buttonLabelNeedsDefaultLayout = true;
            }

            if (_rewardedAdStatusText == null)
            {
                var statusObject = new GameObject(
                    "RewardedAdStatusText",
                    typeof(RectTransform),
                    typeof(Text));
                RegisterCreatedObject(statusObject);
                statusObject.transform.SetParent(parent, false);
                _rewardedAdStatusText = statusObject.GetComponent<Text>();
                _statusNeedsDefaultLayout = true;
            }

            ApplyVisuals();
            SubscribeLanguageChanged();
            RefreshUi();
#if UNITY_EDITOR
            if (!UnityEngine.Application.isPlaying && gameObject.scene.IsValid())
            {
                EditorUtility.SetDirty(this);
                EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }

        public void RefreshUi()
        {
            if (_watchAdButton == null || _watchAdButtonLabel == null)
            {
                return;
            }

            if (IsTutorialAdMode)
            {
                _watchAdButton.interactable = false;
                _watchAdButtonLabel.text = After333Localization.T("ad.button_watch");
                if (_shopSceneController != null) ShopSceneController.SyncButtonLabelColor(_watchAdButton, _watchAdButtonLabel);
                if (_rewardedAdStatusText != null)
                {
                    _rewardedAdStatusText.text = After333Localization.T("ad.tutorial_disabled");
                    _rewardedAdStatusText.gameObject.SetActive(true);
                }
                return;
            }
            var authenticated = AccountSessionState.IsAuthenticated;
            var busy = IsRewardInteractionActive || PendingRewardedAd.IsBlocking(AccountServerUrl, AccountSessionState.AccountId) || (_shopSceneController?.IsInteractionLocked ?? false);
            _watchAdButton.gameObject.SetActive(true);
            _watchAdButton.interactable = IsConfigured && authenticated && !DailyLimitReached && !busy && (_adService?.IsReady ?? false);
            _watchAdButtonLabel.text = BuildButtonLabel(authenticated);
            if (_shopSceneController != null) ShopSceneController.SyncButtonLabelColor(_watchAdButton, _watchAdButtonLabel);
            var diagnostic = $"configured={IsConfigured}, authenticated={authenticated}, requesting={_isRequestingAttempt}, pending={PendingRewardedAd.HasPending(AccountServerUrl, AccountSessionState.AccountId)}, blocked={PendingRewardedAd.IsBlocking(AccountServerUrl, AccountSessionState.AccountId)}, showing={_adService?.IsShowing ?? false}, ready={_adService?.IsReady ?? false}, enabled={_watchAdButton.interactable}";
            if (_lastDiagnostic != diagnostic)
            {
                _lastDiagnostic = diagnostic;
                Debug.Log($"After333 rewarded ad button: {diagnostic}");
            }

            if (_rewardedAdStatusText != null)
            {
                _rewardedAdStatusText.text = BuildStatusText(authenticated);
                _rewardedAdStatusText.gameObject.SetActive(!string.IsNullOrWhiteSpace(_rewardedAdStatusText.text));
            }
        }

        public void ConfigureShopUi(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            var needsDefaultLayout = _uiParent != parent ||
                                     (_watchAdButton != null && _watchAdButton.transform.parent != parent);
            _uiParent = parent;
            if (_watchAdButton != null && _watchAdButton.transform.parent != parent)
            {
                _watchAdButton.transform.SetParent(parent, false);
            }

            if (_rewardedAdStatusText != null && _rewardedAdStatusText.transform.parent != parent)
            {
                _rewardedAdStatusText.transform.SetParent(parent, false);
            }

            if (needsDefaultLayout)
            {
                _buttonSize = new Vector2(430f, 118f);
                _buttonPosition = new Vector2(0f, -15f);
                _statusSize = new Vector2(500f, 96f);
                _statusPosition = new Vector2(0f, -152f);
                _buttonNeedsDefaultLayout = true;
                _statusNeedsDefaultLayout = true;
            }

            EnsureEditableHierarchy();
        }

        private void Update()
        {
            if (IsTutorialAdMode) return;
            if (Time.unscaledTime < _nextUiRefresh) return;
            _nextUiRefresh = Time.unscaledTime + 0.5f;
            SyncAdContext();
            RefreshUi();
        }

        // A tap or recovery callback can precede the first periodic display update.
        private void SyncAdContext()
        {
            var url = AccountServerUrl;
            if (_displayOwner == AccountSessionState.AccountId && _displaySession == AccountSessionState.SessionToken &&
                _displayServer == url) return;
            _displayOwner = AccountSessionState.AccountId;
            _displaySession = AccountSessionState.SessionToken;
            _displayServer = url;
            _lastStatusMessage = string.Empty;
            ClearTrackedShopAdAttempt(null);
        }

        public async void WatchRewardedAdFromUi()
        {
            if (IsTutorialAdMode) return;
            SyncAdContext();
            if (DailyLimitReached || (_shopSceneController?.IsInteractionLocked ?? false) || _isRequestingAttempt || (_adService?.IsShowing ?? false) ||
                PendingRewardedAd.IsBlocking(AccountServerUrl, AccountSessionState.AccountId)) return;
            if (!AccountSessionState.IsAuthenticated)
            {
                SetStatus(After333Localization.T("ad.login_required"));
                return;
            }
            if (!IsConfigured || _adService == null || !_adService.IsReady)
            {
                SetStatus(After333Localization.T("ad.not_ready"));
                return;
            }
            var cancellation = _cancellation;
            if (cancellation == null) return;
            var ct = cancellation.Token;
            var owner = AccountSessionState.AccountId;
            var token = AccountSessionState.SessionToken;
            var url = AccountServerUrl;
            _isRequestingAttempt = true;
            RefreshHostWalletUi();
            SetStatus(string.Empty);
            try
            {
                var client = new RewardedTicketClient(url);
                var previous = PendingRewardedAd.Load(url, owner);
                if (previous != null)
                {
                    // A skipped/failed display may be tried again, but never replay a granted ad.
                    var state = await client.GetAttemptAsync(token, previous.AttemptId, ct);
                    if (!IsCurrentRequest()) return;
                    if (state.ResolvedAttemptId != previous.AttemptId || state.ResolvedStatus != "pending" ||
                        PendingRewardedAd.IsBlocking(url, owner) ||
                        PendingRewardedAd.Load(url, owner)?.AttemptId != previous.AttemptId)
                    {
                        RewardedAdRecovery.RequestCheck();
                        return;
                    }
                }
                var attempt = await client.CreateAttemptAsync(token, _providerUserId, ct);
                if (!IsCurrentRequest()) return;
                if (attempt.ResolvedCanShow || attempt.ResolvedReasonCode == "daily_limit_reached" ||
                    attempt.ResolvedReasonCode == "reward_cooldown")
                    _shopSceneController?.ApplyAdRemaining(attempt.ResolvedRemainingDailyRewards);
                if (attempt.ResolvedWallet != null)
                {
                    AccountSessionState.ApplyRewardedAdWallet(attempt.ResolvedWallet);
                    RefreshHostWalletUi();
                }
                if (!attempt.ResolvedCanShow)
                {
                    SetStatus(BuildEligibilityMessage(attempt));
                    return;
                }
                // Save before entering the SDK: process death or a scene change must not lose this attempt.
                PendingRewardedAd.Remember(url, owner, attempt.ResolvedAttemptId);
                var id = PendingRewardedAd.Load(url, owner).AttemptId;
                if (_shopSceneController != null)
                {
                    _shopShownAdAttemptId = id;
                    _shopShownAdUrl = url;
                    _shopShownAdOwner = owner;
                    _shopShownAdSessionToken = token;
                }
                RewardedAdRecovery.ObserveShow(_adService, url, owner, id);
                var placement = string.IsNullOrWhiteSpace(attempt.ResolvedPlacement) ? _placementName : attempt.ResolvedPlacement;
                if (!_adService.TryShow(placement, attempt.ResolvedDynamicUserId, out var errorMessage))
                {
                    ClearTrackedShopAdAttempt(id);
                    PendingRewardedAd.Clear(url, owner, id); // SDK confirmed that display never began.
                    SetStatus(After333Localization.LocalizeKoreanMessage(errorMessage, "ad."));
                    return;
                }
                // Playback/loading status belongs to the SDK and must not survive a closed ad.
                SetStatus(string.Empty);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Debug.LogWarning($"After333 rewarded ad attempt failed: {ex.Message}");
                if (IsCurrentRequest() && !PendingRewardedAd.IsBlocking(url, owner))
                    SetStatus(BuildAttemptFailureMessage(ex.Message));
            }
            finally
            {
                if (_cancellation == cancellation) FinishAdRequest();
            }

            bool IsCurrentRequest() => !ct.IsCancellationRequested && _cancellation == cancellation &&
                AccountSessionState.AccountId == owner && AccountSessionState.SessionToken == token && AccountServerUrl == url;
        }

        private void FinishAdRequest()
        {
            _isRequestingAttempt = false;
            RefreshHostWalletUi();
            RefreshUi();
        }

        private void HandleAdStateChanged()
        {
            // A rejected, skipped or failed ad may never produce a reward event.
            RefreshHostWalletUi();
            RefreshUi();
        }

        private void HandleAdResolved(string url, string owner, RewardedAdAttemptDto attempt)
        {
            if (url != AccountServerUrl || owner != AccountSessionState.AccountId) return;
            SyncAdContext();
            _shopSceneController?.ApplyAdRemaining(attempt.ResolvedRemainingDailyRewards);
            RefreshHostWalletUi();
            var granted = string.Equals(attempt.ResolvedStatus, "granted", StringComparison.OrdinalIgnoreCase);
            var grantedTickets = attempt.ResolvedRewardTicketCount;
            var attemptId = attempt.ResolvedAttemptId;
            if (_shopSceneController != null && !IsTutorialAdMode &&
                !string.IsNullOrWhiteSpace(attemptId) &&
                string.Equals(_shopShownAdAttemptId, attemptId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(_shopShownAdUrl, url, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(_shopShownAdOwner, owner, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(_shopShownAdSessionToken, AccountSessionState.SessionToken, StringComparison.Ordinal))
            {
                ClearTrackedShopAdAttempt(attemptId);
                if (granted && grantedTickets > 0)
                {
                    _shopSceneController.PlayConfirmedRewardedAdAnimation(
                        attemptId, grantedTickets, owner, AccountSessionState.SessionToken, url);
                }
            }
            SetStatus(granted && grantedTickets > 0
                ? After333Localization.Tf("ad.reward_granted", grantedTickets)
                : After333Localization.T("ad.reward_not_granted"));
        }

        private void ClearTrackedShopAdAttempt(string expectedAttemptId)
        {
            if (!string.IsNullOrWhiteSpace(expectedAttemptId) &&
                !string.Equals(_shopShownAdAttemptId, expectedAttemptId, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            _shopShownAdAttemptId = string.Empty;
            _shopShownAdUrl = string.Empty;
            _shopShownAdOwner = string.Empty;
            _shopShownAdSessionToken = string.Empty;
        }
        private string BuildButtonLabel(bool authenticated)
        {
            if (!IsConfigured)
            {
                return After333Localization.T("ad.button_config_needed");
            }

            if (!authenticated)
            {
                return After333Localization.T("ad.button_login_required");
            }

            if (_adService?.IsShowing ?? false)
            {
                return After333Localization.T("ad.button_playing");
            }

            return After333Localization.T(DailyLimitReached ? "ad.button_day_done" : "ad.button_watch");
        }

        private string BuildStatusText(bool authenticated)
        {
            if (!(_adService?.IsShowing ?? false) && PendingRewardedAd.IsBlocking(AccountServerUrl, AccountSessionState.AccountId)) return string.Empty;
            if (!string.IsNullOrWhiteSpace(_lastStatusMessage))
            {
                return _lastStatusMessage;
            }

            if (!IsConfigured)
            {
                return After333Localization.T("ad.status_config_needed");
            }

            if (!authenticated)
            {
                return After333Localization.T("ad.status_login_needed");
            }

            return After333Localization.LocalizeKoreanMessage(_adService?.StatusMessage, "ad.") ?? string.Empty;
        }

        private static string BuildEligibilityMessage(RewardedAdAttemptDto attempt)
        {
            return attempt.ResolvedReasonCode switch
            {
                "daily_limit_reached" => After333Localization.T("ad.err_daily_limit"),
                "reward_cooldown" => After333Localization.Tf("ad.err_cooldown", Mathf.Max(1, attempt.ResolvedCooldownSeconds)),
                "server_not_configured" => After333Localization.T("ad.err_server_not_configured"),
                "attempt_expired" => After333Localization.T("ad.err_attempt_expired"),
                "placement_mismatch" => After333Localization.T("ad.err_placement_mismatch"),
                "app_key_mismatch" => After333Localization.T("ad.err_app_key_mismatch"),
                "attempt_rejected" => After333Localization.T("ad.err_attempt_rejected"),
                _ => string.IsNullOrWhiteSpace(attempt.ResolvedMessage)
                    ? After333Localization.T("ad.err_generic")
                    : attempt.ResolvedMessage
            };
        }

        private static string BuildAttemptFailureMessage(string errorMessage)
        {
            errorMessage ??= string.Empty;
            if (errorMessage.Contains("404", StringComparison.OrdinalIgnoreCase) ||
                errorMessage.Contains("Not Found", StringComparison.OrdinalIgnoreCase))
            {
                return After333Localization.T("ad.err_outdated_server");
            }

            if (errorMessage.Contains("server_not_configured", StringComparison.OrdinalIgnoreCase))
            {
                return After333Localization.T("ad.err_server_levelplay");
            }

            if (errorMessage.Contains("db_not_configured", StringComparison.OrdinalIgnoreCase))
            {
                return After333Localization.T("ad.err_db_unavailable");
            }

            if (errorMessage.Contains("401", StringComparison.OrdinalIgnoreCase) ||
                errorMessage.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase))
            {
                return After333Localization.T("ad.err_session");
            }

            if (errorMessage.Contains("429", StringComparison.OrdinalIgnoreCase))
            {
                return After333Localization.T("ad.err_rate_limited");
            }

            return After333Localization.T("ad.err_network");
        }

        private void SetStatus(string message)
        {
            _lastStatusMessage = message ?? string.Empty;
            RefreshUi();
        }

        private void AutoAssignUi()
        {
            var parent = ResolveUiParent();
            if (parent == null)
            {
                return;
            }

            _watchAdButton ??= parent.Find("WatchRewardedAdButton")?.GetComponent<Button>();
            if (_watchAdButtonLabel == null && _watchAdButton != null)
            {
                _watchAdButtonLabel = _watchAdButton.transform
                    .Find("WatchRewardedAdButtonLabel")
                    ?.GetComponent<Text>();
            }

            _rewardedAdStatusText ??= parent.Find("RewardedAdStatusText")?.GetComponent<Text>();
        }

        private RectTransform ResolveUiParent()
        {
            return _uiParent ??
                   transform.Find("RewardedTicketProductPanel") as RectTransform ??
                   transform.Find("CenterPanel") as RectTransform ??
                   transform as RectTransform;
        }

        private bool IsLegacyStartSceneHost()
        {
            return _startSceneController != null && _shopSceneController == null;
        }

        private void SetEditableUiActive(bool active)
        {
            AutoAssignUi();
            if (_watchAdButton != null)
            {
                _watchAdButton.gameObject.SetActive(active);
            }

            if (_rewardedAdStatusText != null)
            {
                _rewardedAdStatusText.gameObject.SetActive(active);
            }
        }

        private void PersistConfiguration()
        {
            if (!string.IsNullOrWhiteSpace(_levelPlayAppKey))
            {
                PlayerPrefs.SetString(LevelPlayAppKeyPreference, _levelPlayAppKey);
            }

            if (!string.IsNullOrWhiteSpace(_rewardedAdUnitId))
            {
                PlayerPrefs.SetString(RewardedAdUnitIdPreference, _rewardedAdUnitId);
            }

            if (!string.IsNullOrWhiteSpace(_placementName))
            {
                PlayerPrefs.SetString(PlacementNamePreference, _placementName);
            }

            PlayerPrefs.Save();
        }

        private void RestorePersistedConfiguration()
        {
            if (string.IsNullOrWhiteSpace(_levelPlayAppKey))
            {
                _levelPlayAppKey = PlayerPrefs.GetString(LevelPlayAppKeyPreference, string.Empty);
            }

            if (string.IsNullOrWhiteSpace(_rewardedAdUnitId))
            {
                _rewardedAdUnitId = PlayerPrefs.GetString(RewardedAdUnitIdPreference, string.Empty);
            }

            if (string.IsNullOrWhiteSpace(_placementName))
            {
                _placementName = PlayerPrefs.GetString(PlacementNamePreference, "start_ticket_reward");
            }
        }

        private void RefreshHostWalletUi()
        {
            _startSceneController?.RefreshUiFromExternalState();
            _shopSceneController?.RefreshUiFromExternalState();
        }

        private void ApplyVisuals()
        {
            if (_watchAdButton != null)
            {
                var applyDefaultButtonVisual = _buttonNeedsDefaultLayout;
                var rect = _watchAdButton.GetComponent<RectTransform>();
                if (rect != null && _buttonNeedsDefaultLayout)
                {
                    SetCenteredLayout(rect, _buttonSize, _buttonPosition);
                    _buttonNeedsDefaultLayout = false;
                }

                var image = _watchAdButton.GetComponent<Image>();
                if (image == null)
                {
                    image = _watchAdButton.gameObject.AddComponent<Image>();
                    applyDefaultButtonVisual = true;
                }

                if (applyDefaultButtonVisual)
                {
                    image.color = _buttonColor;
                    image.raycastTarget = true;
                }

                if (_watchAdButton.targetGraphic == null)
                {
                    _watchAdButton.targetGraphic = image;
                }

                _watchAdButton.onClick.RemoveListener(WatchRewardedAdFromUi);
                _watchAdButton.onClick.AddListener(WatchRewardedAdFromUi);
            }

            if (_watchAdButtonLabel != null)
            {
                if (_buttonLabelNeedsDefaultLayout)
                {
                    _watchAdButtonLabel.font = ResolveRuntimeFont();
                    _watchAdButtonLabel.fontSize = _buttonFontSize;
                    _watchAdButtonLabel.fontStyle = FontStyle.Bold;
                    _watchAdButtonLabel.alignment = TextAnchor.MiddleCenter;
                    _watchAdButtonLabel.color = _buttonTextColor;
                    _watchAdButtonLabel.raycastTarget = false;
                    _watchAdButtonLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                    _watchAdButtonLabel.verticalOverflow = VerticalWrapMode.Overflow;
                    var rect = _watchAdButtonLabel.rectTransform;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = new Vector2(8f, 6f);
                    rect.offsetMax = new Vector2(-8f, -6f);
                    _buttonLabelNeedsDefaultLayout = false;
                }
            }

            if (_rewardedAdStatusText != null)
            {
                // Preserve authored typography when restoring an existing shop UI.
                if (_statusNeedsDefaultLayout || _rewardedAdStatusText.font == null)
                {
                    _rewardedAdStatusText.font = ResolveRuntimeFont();
                    _rewardedAdStatusText.fontSize = _statusFontSize;
                    _rewardedAdStatusText.alignment = TextAnchor.UpperCenter;
                    _rewardedAdStatusText.color = _statusTextColor;
                    _rewardedAdStatusText.raycastTarget = false;
                    _rewardedAdStatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    _rewardedAdStatusText.verticalOverflow = VerticalWrapMode.Overflow;
                }
                if (_statusNeedsDefaultLayout)
                {
                    SetCenteredLayout(
                        _rewardedAdStatusText.rectTransform,
                        _statusSize,
                        _statusPosition);
                    _statusNeedsDefaultLayout = false;
                }
            }
        }

        private static void SetCenteredLayout(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static string LoadOrCreateProviderUserId()
        {
            var value = PlayerPrefs.GetString(ProviderUserIdKey, string.Empty);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            value = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(ProviderUserIdKey, value);
            PlayerPrefs.Save();
            return value;
        }

        private void UnsubscribeAdService()
        {
            RewardedAdRecovery.Resolved -= HandleAdResolved;
            if (_adService == null)
            {
                return;
            }

            _adService.StateChanged -= HandleAdStateChanged;
            _adService = null;
        }

        private void CancelOperations()
        {
            _cancellation?.Cancel();
            _cancellation?.Dispose();
            _cancellation = null;
            _isRequestingAttempt = false;
        }

        private static void RegisterCreatedObject(GameObject gameObject)
        {
#if UNITY_EDITOR
            if (!UnityEngine.Application.isPlaying && gameObject != null)
            {
                Undo.RegisterCreatedObjectUndo(gameObject, "Create Rewarded Ad UI");
            }
#endif
        }

        private Font ResolveRuntimeFont()
        {
            var sceneTexts = GetComponentsInChildren<Text>(true);
            for (var i = 0; i < sceneTexts.Length; i++)
            {
                var sceneText = sceneTexts[i];
                if (sceneText == null ||
                    sceneText == _watchAdButtonLabel ||
                    sceneText == _rewardedAdStatusText ||
                    sceneText.font == null)
                {
                    continue;
                }

                return sceneText.font;
            }

            try
            {
                var font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Malgun Gothic", "맑은 고딕", "Arial Unicode MS" },
                    28);
                if (font != null)
                {
                    return font;
                }
            }
            catch
            {
                // Some build targets cannot resolve desktop OS fonts.
            }

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
