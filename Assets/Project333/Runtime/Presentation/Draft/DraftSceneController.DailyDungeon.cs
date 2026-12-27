using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.PackOpening;
using Project333.Runtime.Presentation.Shop;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Draft
{
    // Daily preparation and deck building share the draft scenes. The server owns the deck,
    // admissions and receipts. DailyView renders these without changing the paid run.
    public sealed partial class DraftSceneController
    {
        private const float DailyStatusRefreshSeconds = 20f;

        private DailyDungeonStatusResponse _dailyStatus;
        private string _dailyAccountId = string.Empty;
        private float _dailyStatusReceivedAt;
        private bool _isDailyBusy;
        private bool _isLoadingDailyStatus;
        private float _nextDailyStatusRefresh;
        private float _nextDailyUiTick;
        private float _nextDayBoundaryCheckAt;
        private string _dailyMessage = string.Empty;
        private CancellationTokenSource _dailyCancellation;
        private RectTransform _dailyRevealHost;
        private ShopCardPackRevealView _dailyCardPackReveal;
        private Button _dailyOpenPacksButton;
        private Text _dailyOpenPacksButtonLabel;

        private bool IsDailyDungeonMode => DailyDungeonSessionState.IsActive && !IsTutorialPracticeMode;
        private DailyDungeonDraftResponseDto DailyDraft => _dailyStatus?.Draft;
        public bool IsDailyDungeonModeActive => IsDailyDungeonMode;

        private CancellationToken DailyToken
        {
            get
            {
                _dailyCancellation ??= new CancellationTokenSource();
                return _dailyCancellation.Token;
            }
        }

        private void SyncDailyAccountScope()
        {
            var currentAccount = AccountSessionState.AccountId ?? string.Empty;
            if (string.Equals(_dailyAccountId, currentAccount, StringComparison.OrdinalIgnoreCase)) return;
            _dailyAccountId = currentAccount;
            CancelDailyDungeonRequests();
            _dailyStatus = null;
            _lastDailyReceipt = null;
            _dailyMessage = string.Empty;
            _checkingDay = false;
            _walletDue = false;
            _expiredDeck = false;
            ResetDailyReceiptRetry();
            _nextDayBoundaryCheckAt = 0f;
            DailyDungeonSessionState.EnsureAccountScope(currentAccount);
        }

        private async void StartDailyDungeonMode()
        {
            SyncDailyAccountScope();
            _dailyStatus = DailyDungeonSessionState.LastStatus;
            _dailyStatusReceivedAt = Time.realtimeSinceStartup;
            if (IsDeckBuildingScene())
            {
                _draftOverlayPresenter?.ShowLoading();
                _isDailyBusy = true;
                try { await LoadDailyDeckBuildingAsync(); }
                finally { FinishDailyPick(); }
                return;
            }

            _draftOverlayPresenter?.Hide();
            _checkingDay = _walletDue = true;
            RefreshDailyDungeonUi();
            await RefreshDailyStatusAsync();
            if (this != null && IsDailyDungeonMode && isActiveAndEnabled) await ShowPendingDailyResultAsync();
        }

        private bool _expiredDeck;
        private bool DailyDeckExpired => _dailyStatus != null && _dailyStatus.NextResetUtc != default &&
            DailyServerNow() >= _dailyStatus.NextResetUtc;

        private bool _returnAfterDailyPick;

        private void FinishDailyPick()
        {
            if (this == null) return;
            _isDailyBusy = false;
            _draftOverlayPresenter?.SetRerollBusy(false);
            if (!_returnAfterDailyPick) return;
            _returnAfterDailyPick = false;
            if (_draftOverlayPresenter == null || !_draftOverlayPresenter.HasDeckError) ReturnFromDailyDungeon();
        }

        private async void ExpireDailyDeck(bool confirmed = false)
        {
            if (_expiredDeck || this == null) return;
            _expiredDeck = true;
            if (!confirmed)
            {
                // The countdown is an estimate. Confirm the new reset boundary before discarding the offer.
                var previousReset = _dailyStatus.NextResetUtc;
                _isDailyBusy = true;
                _draftOverlayPresenter?.SetRerollBusy(true);
                try
                {
                    var status = await new DailyDungeonClient(AccountServerUrl)
                        .GetStatusAsync(AccountSessionState.SessionToken, DailyToken);
                    if (this == null) return;
                    ApplyDailyStatus(status);
                    if (status.NextResetUtc <= previousReset)
                    {
                        _expiredDeck = false;
                        _nextDayBoundaryCheckAt = Time.unscaledTime + 5f;
                        return;
                    }
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex)
                {
                    if (this != null)
                        _draftOverlayPresenter?.ShowNetworkError(AccountErrorMessages.Describe(ex, AccountErrorContext.DeckBuilding));
                    return;
                }
                finally { FinishDailyPick(); }
            }
            if (this != null) _draftOverlayPresenter?.ShowDayReset();
        }

        private void UpdateDailyDungeonMode()
        {
            SyncDailyAccountScope();
            if (!IsDailyDungeonMode) return;
            if (IsDeckBuildingScene())
            {
                if (Time.unscaledTime < _nextDailyUiTick) return;
                _nextDailyUiTick = Time.unscaledTime + 1f;
                if (!_isDailyBusy && DailyDeckExpired && Time.unscaledTime >= _nextDayBoundaryCheckAt &&
                    _draftOverlayPresenter != null && !_draftOverlayPresenter.HasDeckError) ExpireDailyDeck();
                if (!_expiredDeck) RefreshDailyDeckBuildingBadge();
                return;
            }
            AnimateDailyRoom();
            if (_dailyStatus != null && DailyDeckExpired && !_checkingDay && Time.unscaledTime >= _nextDayBoundaryCheckAt)
            {
                _checkingDay = true;
                _dailyMessage = string.Empty;
                _lastDailyReceipt = null;
                _nextDayBoundaryCheckAt = Time.unscaledTime + 5f;
                _nextDailyStatusRefresh = 0;
                RefreshDailyDungeonUi();
            }
            if (Time.unscaledTime >= _nextDailyUiTick)
            {
                _nextDailyUiTick = Time.unscaledTime + 1f;
                UpdateResetClock();
            }
            if (_isDailyBusy || _isLoadingBattleScene || _isLoadingDailyStatus || _readingReceipt) return;
            if (_dailyAuthWaitSession != null && AccountSessionState.IsAuthenticated &&
                _dailyAuthWaitSession != AccountSessionState.SessionToken)
            {
                ResetDailyReceiptRetry();
                _nextDailyStatusRefresh = 0;
            }
            if (Time.unscaledTime >= _nextDailyStatusRefresh) _ = RefreshDailyStatusAsync();
            else if (!_checkingDay && Time.unscaledTime >= _nextReceipt && AwaitingDailyReceipt) _ = ShowPendingDailyResultAsync();
        }

        // Pause the receipt poll on rejected credentials, keeping the original attempt bound.
        private string _dailyAuthWaitSession;

        private void ResetDailyReceiptRetry()
        {
            _dailyAuthWaitSession = null;
            _receiptDelay = 2f;
            _nextReceipt = 0f;
        }

        private void ShowDailyLoginRetry(string rejectedSession = null)
        {
            _dailyAuthWaitSession = rejectedSession ?? AccountSessionState.SessionToken;
            if (AwaitingDailyReceipt) _receiptDelay = _nextReceipt = float.PositiveInfinity;
            _dailyMessage = string.Empty;
            SetStatus(After333Localization.T("error.server_login_required"));
            _retryStatus?.gameObject.SetActive(true);
        }

        private bool _checkingDay, _readingReceipt, _dailyPaused, _walletDue;
        private float _nextReceipt, _receiptDelay = 2f;
        private AiChallengeAttemptResponse _lastDailyReceipt;
        private bool AwaitingDailyReceipt => !string.IsNullOrEmpty(DailyDungeonSessionState.PendingResultAttemptId);
        private bool DailyLocked => _dailyStatus == null || _checkingDay || DailyDeckExpired ||
            _isDailyBusy || _isLoadingBattleScene || (AwaitingDailyReceipt && !string.Equals(_dailyStatus.PendingAttempt?.AttemptId,
                DailyDungeonSessionState.PendingResultAttemptId, StringComparison.OrdinalIgnoreCase));

        private void OnApplicationPause(bool paused)
        {
            if (!IsDailyDungeonMode) return;
            if (paused) { _dailyPaused = true; return; }
            if (!_dailyPaused) return;
            _dailyPaused = false;
            if (IsDeckBuildingScene())
            {
                if (!_isDailyBusy && _dailyStatus != null) ExpireDailyDeck();
                return;
            }
            _checkingDay = _walletDue = true;
            ResetDailyReceiptRetry();
            _nextDayBoundaryCheckAt = 0f;
            _nextDailyStatusRefresh = 0;
            RefreshDailyDungeonUi();
        }

        private void ShowDailyError(Exception error)
        {
            _dailyMessage = string.Empty;
            if (error is DailyDungeonClientException daily && !daily.Retryable)
            {
                if (daily.RequiresLogin) ShowDailyLoginRetry();
                else SetStatus(DailyDungeonClient.DescribeError(daily.Code) ?? After333Localization.T("error.daily_request_failed"));
                return;
            }
            ShowLobbyError(error);
        }

        private void CancelDailyDungeonRequests()
        {
            _dailyCancellation?.Cancel();
            _dailyCancellation?.Dispose();
            _dailyCancellation = null;
            _isDailyBusy = false;
            _isLoadingDailyStatus = false;
            HideDailyCardPack();
        }

        private DateTimeOffset DailyServerNow() =>
            _dailyStatus == null
                ? DateTimeOffset.UtcNow
                : _dailyStatus.ServerNowUtc + TimeSpan.FromSeconds(Math.Max(0f, Time.realtimeSinceStartup - _dailyStatusReceivedAt));

        private async Task RefreshDailyStatusAsync()
        {
            if (_isLoadingDailyStatus) return;
            if (!AccountSessionState.IsAuthenticated)
            {
                _nextDailyStatusRefresh = Time.unscaledTime + 5f;
                _checkingDay = true;
                ShowDailyLoginRetry();
                return;
            }
            _isLoadingDailyStatus = true;
            _nextDailyStatusRefresh = Time.unscaledTime + DailyStatusRefreshSeconds;
            var accountId = AccountSessionState.AccountId;
            var token = DailyToken;
            bool refreshingWallet = false;
            try
            {
                var status = await new DailyDungeonClient(AccountServerUrl)
                    .GetStatusAsync(AccountSessionState.SessionToken, DailyToken);
                if (this == null || !string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase)) return;
                if (token.IsCancellationRequested || _isLoadingBattleScene || status == null) return;
                ApplyDailyStatus(status);
                if (_walletDue)
                {
                    refreshingWallet = true;
                    await RefreshDailyWalletAsync();
                    if (this == null || token.IsCancellationRequested || accountId != AccountSessionState.AccountId) return;
                    _walletDue = false;
                }
                // A successful authenticated status check can also recover a temporary 401.
                if (_dailyAuthWaitSession != null) ResetDailyReceiptRetry();
                if (_retryStatus != null && _retryStatus.gameObject.activeSelf) SetStatus(null);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (this == null || token.IsCancellationRequested) return;
                if (ex is DailyDungeonClientException problem && !problem.Retryable)
                    _nextDailyStatusRefresh = float.PositiveInfinity;
                else if (_checkingDay || _walletDue) _nextDailyStatusRefresh = Time.unscaledTime + 5f;
                if (refreshingWallet)
                {
                    _dailyMessage = string.Empty;
                    SetStatus(DailyString("wallet_error"));
                    _retryStatus?.gameObject.SetActive(true);
                }
                else ShowDailyError(ex);
            }
            finally
            {
                _isLoadingDailyStatus = false;
                if (this != null && IsDailyDungeonMode && !IsDeckBuildingScene()) RefreshDailyDungeonUi();
            }
        }

        private void ApplyDailyStatus(DailyDungeonStatusResponse status)
        {
            var currentAccount = AccountSessionState.AccountId ?? string.Empty;
            var accountChanged = !string.Equals(_dailyAccountId, currentAccount, StringComparison.OrdinalIgnoreCase);
            if (accountChanged || _dailyStatus?.DungeonDay != status.DungeonDay)
            {
                _lastDailyReceipt = null;
                _dailyMessage = string.Empty;
            }
            _dailyAccountId = currentAccount;
            _checkingDay = false;
            _dailyStatus = status;
            _dailyStatusReceivedAt = Time.realtimeSinceStartup;
            if (DailyDeckExpired)
            {
                var backoffUntil = Time.unscaledTime + 5f;
                _nextDayBoundaryCheckAt = Mathf.Max(_nextDayBoundaryCheckAt, backoffUntil);
                _nextDailyStatusRefresh = Mathf.Max(_nextDailyStatusRefresh, backoffUntil);
            }
            else
            {
                _nextDayBoundaryCheckAt = 0f;
            }
            DailyDungeonSessionState.ApplyStatus(status);
        }

        private void RefreshDailyDungeonUi()
        {
            EnsureReturnToStartButton();
            EnsureBattleModeButtons();
            EnsureClaimRewardsButton();
            EnsureDeckListReferences();
            EnsureRuntimeDeckListDisplayText();
            EnsureRuntimeDeckPanelText();
            EnsureServerWalletDisplay();
            RefreshServerWalletDisplay();

            var status = _dailyStatus;
            var draft = status?.Draft;
            var cards = DailyDeckExpired ? Array.Empty<string>() : draft?.Picks ?? Array.Empty<string>();
            if (!IsPreparation)
            {
                foreach (var button in new[] { _startDraftButton,_startPveBattleButton,_startPvpBattleButton,_claimRewardsButton })
                    if (button != null) button.gameObject.SetActive(false);
                return;
            }
            RefreshLobby(cards, false);
            var busy = _isDailyBusy || _isLoadingBattleScene;
            if (_startDraftButton != null) _startDraftButton.gameObject.SetActive(false);
            if (_claimRewardsButton != null) _claimRewardsButton.gameObject.SetActive(false);
            if (_returnToStartButton != null) _returnToStartButton.interactable = !busy;
            EnsureDailyOpenPacksButton();
            RefreshDailyOpenPacksButton(busy, false);
            if (_recordRoot != null) RenderDailyRoom(cards.Count);
        }

        private void EnsureDailyOpenPacksButton()
        {
            if (_returnToStartButton == null || _returnToStartButton.transform.parent == null) return;
            var parent = _returnToStartButton.transform.parent as RectTransform;
            if (parent == null) return;
            if (_dailyOpenPacksButton == null && parent.Find("DailyOpenPacksButton") is Transform existing)
                _dailyOpenPacksButton = existing.GetComponent<Button>();
            if (_dailyOpenPacksButton == null)
            {
                var buttonObject = new GameObject("DailyOpenPacksButton", typeof(RectTransform), typeof(Image), typeof(Button));
                var cloneRect = buttonObject.GetComponent<RectTransform>();
                cloneRect.SetParent(parent, false);
                buttonObject.layer = parent.gameObject.layer;

                var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
                var labelRect = labelObject.GetComponent<RectTransform>();
                labelRect.SetParent(cloneRect, false);
                labelObject.layer = parent.gameObject.layer;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(10f, 6f);
                labelRect.offsetMax = new Vector2(-10f, -6f);
                var labelText = labelObject.GetComponent<Text>();
                labelText.alignment = TextAnchor.MiddleCenter;
                labelText.fontStyle = FontStyle.Bold;
                labelText.fontSize = 24;
                labelText.color = Color.white;
                labelText.raycastTarget = false;
                labelText.font = NoticeTheme.Font != null ? NoticeTheme.Font : ResolveRuntimeFont();

                _dailyOpenPacksButton = buttonObject.GetComponent<Button>();
                NoticeTheme.Button(_dailyOpenPacksButton);
            }

            // Place cleanly in the top-right header slot (next to GearButton at -24..-110) freed by moving Back to top-left.
            var rect = _dailyOpenPacksButton.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = new Vector2(1f, 0.5f);
                rect.anchorMax = new Vector2(1f, 0.5f);
                rect.pivot = new Vector2(1f, 0.5f);
                rect.sizeDelta = new Vector2(235f, 65f);
                rect.anchoredPosition = new Vector2(-130f, 0f);
            }
            _dailyOpenPacksButtonLabel = _dailyOpenPacksButton.GetComponentInChildren<Text>(true);
            _dailyOpenPacksButton.onClick.RemoveListener(OpenCardPackOpeningFromDailyDungeon);
            _dailyOpenPacksButton.onClick.AddListener(OpenCardPackOpeningFromDailyDungeon);
        }

        private void RefreshDailyOpenPacksButton(bool busy, bool isDeckBuilding)
        {
            if (_dailyOpenPacksButton == null) return;
            var count = AccountSessionState.IsAuthenticated ? AccountSessionState.TotalUnopenedPackCount : 0;
            var show = !isDeckBuilding && IsDailyDungeonMode && AccountSessionState.IsAuthenticated;
            _dailyOpenPacksButton.gameObject.SetActive(show);
            _dailyOpenPacksButton.interactable = show && !busy;
            if (_dailyOpenPacksButtonLabel != null && show)
            {
                _dailyOpenPacksButtonLabel.text = After333Localization.T("shop.open_packs");
                UpdateDailyPackBadge(count);
                _dailyOpenPacksButtonLabel.supportRichText = false;
            }
        }

        private void OpenCardPackOpeningFromDailyDungeon()
        {
            if (_isDailyBusy || _isLoadingBattleScene) return;
            var sceneName = CardPackOpeningNavigation.SceneName;
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName)) return;
            CancelDailyDungeonRequests();
            CardPackOpeningNavigation.PrepareEntry(string.IsNullOrWhiteSpace(_draftSceneName) ? "Draft_VSlice" : _draftSceneName,
                CardPackVisualCatalog.GeneralPackId);
            SceneManager.LoadScene(sceneName);
        }

        private void ConfigureDailyDeckList(Text text, IReadOnlyList<string> cards, string emptyText)
        {
            if (text == null) return;
            DeckListCardHoldPreview.Configure(text, cards, ResolveCardAsset, emptyText,
                namesAndCostsOnly: true, showCosts: false);
        }

        // Left button on the deck screen.
        private void OpenDailyDeckBuildingFromUi()
        {
            if (DailyLocked || _dailyStatus.PendingAttempt != null || _dailyStatus.RemainingAttempts <= 0) return;
            if (DailyDraft != null && DailyDraft.IsReady)
            {
                _dailyMessage = After333Localization.T("daily.deck_already_ready");
                RefreshDailyDungeonUi();
                return;
            }
            if (!TryLoadDeckBuildingScene())
            {
                _dailyMessage = After333Localization.T("daily.open_deck_building_failed");
                RefreshDailyDungeonUi();
            }
        }

        // Right button on the deck screen.
        private async void StartDailyDungeonBattleFromUi()
        {
            if (DailyLocked) return;
            var draft = DailyDraft;
            var pending = _dailyStatus.PendingAttempt;
            if (pending == null && (_dailyStatus.RemainingAttempts <= 0 || draft == null || !draft.IsReady))
            {
                _dailyMessage = DailyDungeonClient.DescribeError("daily_dungeon_deck_invalid");
                RefreshDailyDungeonUi();
                return;
            }
            if (_hasReconnectableBattle && pending == null)
            {
                _dailyMessage = After333Localization.T("draft.status_auto_return");
                RefreshDailyDungeonUi();
                return;
            }

            _isDailyBusy = true;
            _dailyMessage = string.Empty;
            SetStatus(null);
            RefreshDailyDungeonUi();
            var accountId = AccountSessionState.AccountId;
            try
            {
                string attemptId, matchId, draftId, deckId;
                PvpReconnectStatusResponse reconnect = null;
                if (pending != null)
                {
                    attemptId = pending.AttemptId; matchId = pending.MatchId; draftId = pending.RunId; deckId = pending.DeckId;
                    if (string.Equals(pending.Status, "active", StringComparison.OrdinalIgnoreCase))
                    {
                        // An existing match has a server deadline and seat. Never start a new attempt on a stale tap.
                        reconnect = await new GuestAuthClient(AccountServerUrl)
                            .GetBattleReconnectStatusAsync(AccountSessionState.SessionToken, DailyToken);
                        if (this == null || accountId != AccountSessionState.AccountId) return;
                        if (reconnect == null || !reconnect.ResolvedHasReconnectableBattle || !reconnect.ResolvedIsAiChallenge ||
                            reconnect.ResolvedRemainingSeconds <= 0 || reconnect.ResolvedMatchId != matchId ||
                            !string.Equals(reconnect.ResolvedAiChallengeAttemptId, attemptId, StringComparison.OrdinalIgnoreCase))
                        {
                            _walletDue = true;
                            await RefreshDailyStatusAsync();
                            return;
                        }
                    }
                    new DailyDungeonClient(AccountServerUrl).AcknowledgePendingAttempt();
                }
                else
                {
                    var started = await new DailyDungeonClient(AccountServerUrl).StartAsync(
                        AccountSessionState.SessionToken, draft.DraftId, draft.DeckId, DailyToken);
                    attemptId = started.AttemptId; matchId = started.MatchId; draftId = started.DraftId; deckId = started.DeckId;
                }
                if (this == null || !string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase)) return;
                DailyDungeonSessionState.SetBattleBinding(attemptId, draftId, deckId);
                DraftRunSessionState.ConfigureSceneNames(_draftSceneName, _battleSceneName);
                if (reconnect != null) DraftRunSessionState.QueueBattleReconnect(reconnect);
                else DraftRunSessionState.QueueAiChallengeBattleStart(matchId, attemptId);
                _isLoadingBattleScene = true;
                RefreshDailyDungeonUi();
                SceneManager.LoadScene(_battleSceneName);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (this == null) return;
                _dailyMessage = string.Empty;
                await RefreshDailyStatusAsync();
                if (this != null) ShowDailyError(ex);
            }
            finally
            {
                if (this != null)
                {
                    _isDailyBusy = false;
                    if (!_isLoadingBattleScene) RefreshDailyDungeonUi();
                }
            }
        }

        // Keep the attempt ID until both the receipt and the authoritative balance have arrived.
        private async Task ShowPendingDailyResultAsync()
        {
            var attemptId = DailyDungeonSessionState.PendingResultAttemptId;
            if (_readingReceipt || !AwaitingDailyReceipt || !AccountSessionState.IsAuthenticated ||
                _isLoadingBattleScene || _checkingDay) return;
            var token = DailyToken;
            var owner = AccountSessionState.AccountId;
            var session = AccountSessionState.SessionToken;
            _readingReceipt = true;
            try
            {
                var receipt = await new AiChallengeClient(AccountServerUrl)
                    .GetAttemptAsync(session, attemptId, token);
                if (this == null || token.IsCancellationRequested || owner != AccountSessionState.AccountId ||
                    attemptId != DailyDungeonSessionState.PendingResultAttemptId || receipt == null ||
                    !string.Equals(attemptId, receipt.AttemptId, StringComparison.OrdinalIgnoreCase) ||
                    !receipt.IsFinished) return;
                if (!receipt.IsDaily)
                {
                    DailyDungeonSessionState.ClearPendingResult(attemptId);
                    DailyDungeonSessionState.ClearBattleBinding();
                    RefreshDailyDungeonUi();
                    return;
                }

                _walletDue = true;
                await RefreshDailyStatusAsync();
                if (this == null || token.IsCancellationRequested || owner != AccountSessionState.AccountId ||
                    attemptId != DailyDungeonSessionState.PendingResultAttemptId || _walletDue || _checkingDay) return;
                DailyDungeonSessionState.ClearPendingResult(attemptId);
                DailyDungeonSessionState.ClearBattleBinding();
                _lastDailyReceipt = receipt;
                _receiptDelay = 2f;
                RefreshDailyDungeonUi();
                if (receipt.Won != true || !string.Equals(receipt.Status, "completed", StringComparison.OrdinalIgnoreCase)) return;
                if (receipt.RewardCardIds != null && receipt.RewardCardIds.Length > 0)
                    ShowDailyCardPack(receipt.RewardCardIds, CardCopyConversionDto.Describe(receipt.SurplusConversions, receipt.SurplusGold));
                else if (DailyAward(receipt) > 0) StartDailyFlight(receipt.DailyRewardKind);
            }
            catch (OperationCanceledException) { }
            catch (AiAttemptUnavailableException ex)
            {
                if (this == null || token.IsCancellationRequested || owner != AccountSessionState.AccountId ||
                    attemptId != DailyDungeonSessionState.PendingResultAttemptId) return;
                if (!ex.Missing)
                {
                    ShowDailyLoginRetry(session);
                    RefreshDailyDungeonUi();
                    return;
                }
                // A definitive account-scoped not-found is not a delayed settlement.
                DailyDungeonSessionState.ClearPendingResult(attemptId);
                DailyDungeonSessionState.ClearBattleBinding();
                _dailyMessage = string.Empty;
                RefreshDailyDungeonUi();
                SetStatus(DailyString("unknown"));
            }
            catch (Exception)
            {
                if (this != null && !token.IsCancellationRequested && owner == AccountSessionState.AccountId)
                {
                    _dailyMessage = string.Empty;
                    SetStatus(DailyString("receipt_error"));
                    _retryStatus?.gameObject.SetActive(true);
                }
            }
            finally
            {
                _readingReceipt = false;
                _nextReceipt = Time.unscaledTime + _receiptDelay;
                if (AwaitingDailyReceipt && !float.IsInfinity(_receiptDelay)) _receiptDelay = Mathf.Min(10f, _receiptDelay * 2);
            }
        }

        private async Task RefreshDailyWalletAsync()
        {
            var accountId = AccountSessionState.AccountId;
            var token = DailyToken;
            var me = await new GuestAuthClient(AccountServerUrl).GetMeAsync(AccountSessionState.SessionToken, token);
            if (this == null || token.IsCancellationRequested || !string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase)) return;
            AccountSessionState.ApplyMeResponse(me);
            RefreshServerWalletDisplay();
        }

        public static string BuildDailyResultText(AiChallengeAttemptResponse receipt)
        {
            if (receipt == null) return string.Empty;
            if (!string.Equals(receipt.Status, "completed", StringComparison.OrdinalIgnoreCase)) return After333Localization.T("daily.result_cancelled");
            if (receipt.Won != true) return After333Localization.T("daily.result_no_reward");
            switch (receipt.DailyRewardKind)
            {
                case DailyDungeonClient.RewardGold: return After333Localization.Tf("daily.result_win_gold", Math.Max(0, receipt.RewardGold));
                case DailyDungeonClient.RewardStardust: return After333Localization.Tf("daily.result_win_stardust", Math.Max(0, receipt.RewardStardust));
                case DailyDungeonClient.RewardTickets: return After333Localization.Tf("daily.result_win_tickets", Math.Max(0, receipt.RewardTickets));
                case DailyDungeonClient.RewardCardPack:
                    // AG-20261213-02: new card-pack wins credit an unopened pack into user_pack_inventory;
                    // legacy pre-0037 receipts still carry RewardCardIds.
                    if (!string.IsNullOrWhiteSpace(receipt.RewardPackId) &&
                        (receipt.RewardCardIds == null || receipt.RewardCardIds.Length == 0))
                    {
                        var packName = CardPackVisualCatalog.Resolve(receipt.RewardPackId).DisplayName;
                        return After333Localization.Tf("daily.result_win_pack_inventory", packName);
                    }
                    // CC-20261213-02: the receipt's own card count (5 now; 10 for earlier wins).
                    var cards = receipt.RewardCardIds?.Length ?? 0;
                    var spare = CardCopyConversionDto.Describe(receipt.SurplusConversions, receipt.SurplusGold);
                    var pack = cards > 0
                        ? After333Localization.Tf("daily.result_win_pack_cards", cards)
                        : After333Localization.T("daily.result_win_pack");
                    return string.IsNullOrEmpty(spare) ? pack : pack + " · " + spare;
                default: return After333Localization.T("draft.outcome_daily_win");
            }
        }

        private void ShowDailyCardPack(IReadOnlyList<string> cardIds, string resultNote = null)
        {
            if (_dailyCardPackReveal == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                var parent = canvas != null ? canvas.rootCanvas.transform as RectTransform : transform as RectTransform;
                if (parent == null) return;
                _dailyRevealHost = new GameObject("DailyDungeonCardPackOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
                _dailyRevealHost.SetParent(parent, false);
                _dailyRevealHost.anchorMin = Vector2.zero; _dailyRevealHost.anchorMax = Vector2.one;
                _dailyRevealHost.offsetMin = _dailyRevealHost.offsetMax = Vector2.zero;
                var overlayCanvas = _dailyRevealHost.gameObject.AddComponent<Canvas>();
                overlayCanvas.overrideSorting = true;
                overlayCanvas.sortingOrder = 31000;
                _dailyRevealHost.gameObject.AddComponent<GraphicRaycaster>();
                _dailyCardPackReveal = ShopCardPackRevealView.Create(_dailyRevealHost, HideDailyCardPack);
            }
            var items = new List<ShopCardPackRevealItem>(cardIds.Count);
            foreach (var id in cardIds)
            {
                var asset = ResolveCardAsset(id);
                CardArtworkLibrary.TryGetArtwork(id, out var artwork);
                items.Add(new ShopCardPackRevealItem(id, After333Localization.ResolveUiCardName(id, asset != null ? asset.DisplayName : null),
                    asset != null ? asset.Rarity : CardRarity.Common, artwork));
            }
            _dailyRevealHost.gameObject.SetActive(true);
            _dailyCardPackReveal.ShowPack(items, resultNote);
        }

        private void HideDailyCardPack()
        {
            if (_dailyCardPackReveal != null) _dailyCardPackReveal.Hide();
            if (_dailyRevealHost != null) _dailyRevealHost.gameObject.SetActive(false);
        }

        // ---- Deck building (DeckBuilding_VSlice in Daily Dungeon mode) ----

        private async Task LoadDailyDeckBuildingAsync()
        {
            var accountId = AccountSessionState.AccountId;
            try
            {
                var client = new DailyDungeonClient(AccountServerUrl);
                var status = await client.GetStatusAsync(AccountSessionState.SessionToken, DailyToken);
                if (this == null || !string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase)) return;
                if (_dailyStatus != null && status.NextResetUtc > _dailyStatus.NextResetUtc &&
                    (_expiredDeck || (_dailyStatus.Draft != null && !_dailyStatus.Draft.IsReady)))
                {
                    _expiredDeck = true;
                    ApplyDailyStatus(status);
                    _draftOverlayPresenter?.ShowDayReset();
                    return;
                }
                _expiredDeck = false;
                ApplyDailyStatus(status);
                if (status.Draft == null)
                {
                    var started = await client.StartDraftAsync(AccountSessionState.SessionToken, DailyToken);
                    if (this == null) return;
                    _dailyStatus.Draft = started.Draft;
                    DailyDungeonSessionState.ApplyDraft(started.Draft);
                }
                if (DailyDraft.IsReady)
                {
                    _draftOverlayPresenter?.ShowValidationMessage(After333Localization.T("daily.deck_already_ready"));
                    LoadDraftSceneFromDeckBuilding(After333Localization.T("daily.returning_to_deck"));
                    return;
                }
                PresentDailyOffer(DailyDraft);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (this != null) _draftOverlayPresenter?.ShowNetworkError(AccountErrorMessages.Describe(ex, AccountErrorContext.DeckBuilding));
            }
        }

        // Tells today's Daily Dungeon deck from the run deck, which uses the same screen (user 2026-12-18,
        // CC-20261218-02). An unfinished deck is dropped at midnight, so the time left is shown too.
        private void RefreshDailyDeckBuildingBadge()
        {
            if (_dailyStatus == null || _draftOverlayPresenter == null || _draftOverlayPresenter.IsShowingLoading) return;
            _draftOverlayPresenter.SetModeBadge(
                After333Localization.T("start.daily_dungeon"),
                After333Localization.Tf("daily.reset_in",
                    DailyDungeonSessionState.FormatTimeUntil(_dailyStatus.NextResetUtc, DailyServerNow())));
            _draftOverlayPresenter.SetResetWarning((_dailyStatus.NextResetUtc - DailyServerNow()).TotalSeconds);
        }

        private void PresentDailyOffer(DailyDungeonDraftResponseDto draft)
        {
            var offer = draft?.Offer ?? Array.Empty<string>();
            var assets = new List<CardDefinitionAsset>(offer.Count);
            foreach (var id in offer)
            {
                if (!TryGetCardDefinitionAsset(id, out var asset) || asset == null)
                {
                    _draftOverlayPresenter?.ShowValidationMessage(After333Localization.T("daily.offer_card_missing"));
                    return;
                }
                assets.Add(asset);
            }
            var picks = draft.Picks;
            _draftOverlayPresenter?.SetRerollState(draft.RerollsUsed, draft.RerollLimit);
            _draftOverlayPresenter?.SetRerollBusy(_isDailyBusy);
            _draftOverlayPresenter?.ShowOffer(new DraftOffer(assets, picks.Count + 1, picks.Count == 0), picks);
            RefreshDailyDeckBuildingBadge();
        }

        private async void SelectDailyDraftCard(string cardId)
        {
            var draft = DailyDraft;
            if (_isDailyBusy || draft == null || draft.IsReady) return;
            if (DailyDeckExpired || _expiredDeck) { ExpireDailyDeck(); return; }
            _isDailyBusy = true;
            _draftOverlayPresenter?.SetRerollBusy(true);
            try
            {
                var response = await new DailyDungeonClient(AccountServerUrl).SelectAsync(
                    AccountSessionState.SessionToken, draft.DraftId, cardId, draft.Picks.Count, DailyToken);
                if (this == null) return;
                _dailyStatus.Draft = response.Draft;
                DailyDungeonSessionState.ApplyDraft(response.Draft);
                if (response.Draft.IsReady)
                {
                    _draftOverlayPresenter?.PlayDeckCompleteCelebration(response.Draft.Picks);
                    await Task.Delay(650, DailyToken);
                    if (this == null) return;
                    _returnAfterDailyPick = false;
                    _draftOverlayPresenter?.Hide();
                    LoadDraftSceneFromDeckBuilding(After333Localization.T("daily.deck_completed"));
                    return;
                }
                _isDailyBusy = false;
                PresentDailyOffer(response.Draft);
            }
            catch (OperationCanceledException) { }
            catch (DailyDungeonClientException ex) when (ex.Code == "stale_draft_pick_index" || ex.Code == "card_not_in_draft_offer" ||
                                                          ex.Code == "daily_dungeon_day_changed")
            {
                if (this == null) return;
                _isDailyBusy = false;
                if (ex.Code == "daily_dungeon_day_changed") { ExpireDailyDeck(true); return; }
                await LoadDailyDeckBuildingAsync();
            }
            catch (Exception ex)
            {
                if (this != null) _draftOverlayPresenter?.ShowNetworkError(AccountErrorMessages.Describe(ex, AccountErrorContext.DeckBuilding));
            }
            finally
            {
                FinishDailyPick();
            }
        }

        private async void RerollDailyDraftOffer()
        {
            var draft = DailyDraft;
            if (_isDailyBusy || draft == null || draft.IsReady) return;
            if (DailyDeckExpired || _expiredDeck) { ExpireDailyDeck(); return; }
            _isDailyBusy = true;
            _draftOverlayPresenter?.SetRerollBusy(true);
            try
            {
                var response = await new DailyDungeonClient(AccountServerUrl).RerollAsync(
                    AccountSessionState.SessionToken, draft.DraftId, draft.Picks.Count, draft.RerollsUsed, DailyToken);
                if (this == null) return;
                _dailyStatus.Draft = response.Draft;
                DailyDungeonSessionState.ApplyDraft(response.Draft);
                _isDailyBusy = false;
                PresentDailyOffer(response.Draft);
            }
            catch (OperationCanceledException) { }
            catch (DailyDungeonClientException ex) when (ex.Code == "stale_draft_pick_index" || ex.Code == "stale_draft_reroll" ||
                                                          ex.Code == "daily_dungeon_day_changed")
            {
                if (this == null) return;
                _isDailyBusy = false;
                if (ex.Code == "daily_dungeon_day_changed") { ExpireDailyDeck(true); return; }
                await LoadDailyDeckBuildingAsync();
            }
            catch (Exception ex)
            {
                if (this != null) _draftOverlayPresenter?.ShowNetworkError(AccountErrorMessages.Describe(ex, AccountErrorContext.DeckBuilding));
            }
            finally
            {
                FinishDailyPick();
            }
        }

        // The back button: from deck building to the Daily Dungeon deck screen (picks are already saved),
        // from the deck screen to the start screen (leaving the Daily Dungeon).
        private void ReturnFromDailyDungeon()
        {
            if (_isLoadingBattleScene || CloseDailyHelp()) return;
            if (IsDeckBuildingScene())
            {
                if (_isDailyBusy) { _returnAfterDailyPick = true; return; }
                CancelDailyDungeonRequests();
                LoadDraftSceneFromDeckBuilding(After333Localization.T("daily.returning_to_deck"));
                return;
            }
            CancelDailyDungeonRequests();
            DailyDungeonSessionState.Exit();
            LoadStartScene();
        }
    }
}
