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
    // Daily Dungeon mode (요일 던전, CC-20261212-08, docs/daily_dungeon.md). The deck screen and the deck-building
    // screen are borrowed like the tutorial practice: the left battle button becomes "덱 빌딩", the right one
    // "요일 던전 입장 (n/3)", the deck list shows today's Daily Dungeon deck, and every pick, reroll, admission and
    // reward comes from the server. The paid run's state is never changed here.
    public sealed partial class DraftSceneController
    {
        private const float DailyStatusRefreshSeconds = 20f;

        private DailyDungeonStatusResponse _dailyStatus;
        private float _dailyStatusReceivedAt;
        private bool _isDailyBusy;
        private bool _isLoadingDailyStatus;
        private float _nextDailyStatusRefresh;
        private float _nextDailyUiTick;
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

        private async void StartDailyDungeonMode()
        {
            DailyDungeonSessionState.EnsureAccountScope(AccountSessionState.AccountId);
            _dailyStatus = DailyDungeonSessionState.LastStatus;
            _dailyStatusReceivedAt = Time.unscaledTime;
            if (IsDeckBuildingScene())
            {
                _draftOverlayPresenter?.ShowLoading();
                _isDailyBusy = true;
                try { await LoadDailyDeckBuildingAsync(); }
                finally { FinishDailyPick(); }
                return;
            }

            _draftOverlayPresenter?.Hide();
            RefreshDailyDungeonUi();
            await RefreshDailyStatusAsync();
            if (this != null) await ShowPendingDailyResultAsync();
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
            if (IsDeckBuildingScene())
            {
                if (Time.unscaledTime < _nextDailyUiTick) return;
                _nextDailyUiTick = Time.unscaledTime + 1f;
                if (!_isDailyBusy && DailyDeckExpired && _draftOverlayPresenter != null && !_draftOverlayPresenter.HasDeckError) ExpireDailyDeck();
                if (!_expiredDeck) RefreshDailyDeckBuildingBadge();
                return;
            }
            if (!_isLoadingDailyStatus && !_isDailyBusy && Time.unscaledTime >= _nextDailyStatusRefresh)
                _ = RefreshDailyStatusAsync();
            if (Time.unscaledTime >= _nextDailyUiTick)
            {
                _nextDailyUiTick = Time.unscaledTime + 1f;
                // Midnight passed while the screen was open: ask the server for the new day at once.
                if (_dailyStatus != null && DailyServerNow() >= _dailyStatus.NextResetUtc && !_isLoadingDailyStatus)
                    _nextDailyStatusRefresh = 0f;
                UpdateResetClock();
            }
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
                : _dailyStatus.ServerNowUtc + TimeSpan.FromSeconds(Math.Max(0f, Time.unscaledTime - _dailyStatusReceivedAt));

        private async Task RefreshDailyStatusAsync()
        {
            if (_isLoadingDailyStatus || !AccountSessionState.IsAuthenticated) return;
            _isLoadingDailyStatus = true;
            _nextDailyStatusRefresh = Time.unscaledTime + DailyStatusRefreshSeconds;
            var accountId = AccountSessionState.AccountId;
            try
            {
                var status = await new DailyDungeonClient(AccountServerUrl)
                    .GetStatusAsync(AccountSessionState.SessionToken, DailyToken);
                if (this == null || !string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase)) return;
                ApplyDailyStatus(status);
                if (_retryStatus != null && _retryStatus.gameObject.activeSelf) SetStatus(null);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (this != null) ShowLobbyError(ex);
            }
            finally
            {
                _isLoadingDailyStatus = false;
                if (this != null && IsDailyDungeonMode && !IsDeckBuildingScene()) RefreshDailyDungeonUi();
            }
        }

        private void ApplyDailyStatus(DailyDungeonStatusResponse status)
        {
            _dailyStatus = status;
            _dailyStatusReceivedAt = Time.unscaledTime;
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
            var cards = draft?.Picks ?? Array.Empty<string>();
            var ready = draft != null && draft.IsReady;
            if (_recordText != null)
            {
                _recordText.text = status == null
                    ? After333Localization.T("start.daily_dungeon")
                    : After333Localization.Tf("daily.header",
                        DailyDungeonSessionState.DayName(status.DayOfWeek), DailyDungeonSessionState.DungeonName(status.RewardKind));
            }
            if (_lastResultText != null)
            {
                _lastResultText.text = !string.IsNullOrEmpty(_dailyMessage)
                    ? _dailyMessage
                    : status == null
                        ? After333Localization.T("daily.status_loading")
                        : After333Localization.Tf("draft.lobby_reward",
                            DailyDungeonSessionState.RewardText(status.RewardKind, status.RewardAmount));
            }

            if (IsPreparation) RefreshLobby(cards, false);

            var busy = _isDailyBusy || _isLoadingBattleScene;
            var canBuild = status != null && !ready && !busy;
            RefreshBattleModeButton(_startPveBattleButton,
                cards.Count > 0 ? After333Localization.Tf("daily.build_deck_count", cards.Count) : After333Localization.T("daily.build_deck"),
                After333Localization.T(ready ? "daily.deck_ready" : "daily.build_deck"), _startPveBattleButtonLabel, canBuild);
            var limit = Math.Max(0, status?.AttemptLimit ?? 3);
            var remaining = Math.Min(limit, Math.Max(0, status?.RemainingAttempts ?? 0));
            var pending = status?.PendingAttempt;
            var canEnter = status != null && ready && !busy && (remaining > 0 || pending != null);
            var enterLabel = After333Localization.Tf("daily.enter", remaining, limit);
            RefreshBattleModeButton(_startPvpBattleButton, enterLabel, enterLabel, _startPvpBattleButtonLabel, canEnter);
            var isDeckBuilding = IsDeckBuildingScene();
            if (_startPveBattleButton != null) _startPveBattleButton.gameObject.SetActive(!isDeckBuilding);
            if (_startPvpBattleButton != null) _startPvpBattleButton.gameObject.SetActive(!isDeckBuilding);
            if (_startDraftButton != null) _startDraftButton.gameObject.SetActive(false);
            if (_claimRewardsButton != null) _claimRewardsButton.gameObject.SetActive(false);
            if (_returnToStartButton != null) _returnToStartButton.interactable = !busy;
            EnsureDailyOpenPacksButton();
            RefreshDailyOpenPacksButton(busy, isDeckBuilding);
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
            var show = !isDeckBuilding && IsDailyDungeonMode && count > 0;
            _dailyOpenPacksButton.gameObject.SetActive(show);
            _dailyOpenPacksButton.interactable = show && !busy;
            if (_dailyOpenPacksButtonLabel != null && show)
            {
                _dailyOpenPacksButtonLabel.text = After333Localization.Tf("shop.open_packs_count", count);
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
            if (_isDailyBusy || _isLoadingBattleScene) return;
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
            if (_isDailyBusy || _isLoadingBattleScene) return;
            var draft = DailyDraft;
            if (draft == null || !draft.IsReady)
            {
                _dailyMessage = DailyDungeonClient.DescribeError("daily_dungeon_deck_invalid");
                RefreshDailyDungeonUi();
                return;
            }
            if (_hasReconnectableBattle)
            {
                _dailyMessage = After333Localization.T("draft.status_auto_return");
                RefreshDailyDungeonUi();
                return;
            }

            _isDailyBusy = true;
            _dailyMessage = After333Localization.T("daily.entering");
            RefreshDailyDungeonUi();
            var accountId = AccountSessionState.AccountId;
            try
            {
                string attemptId, matchId, draftId, deckId;
                var pending = _dailyStatus?.PendingAttempt;
                if (pending != null && string.Equals(pending.Status, "reserved", StringComparison.OrdinalIgnoreCase))
                {
                    attemptId = pending.AttemptId; matchId = pending.MatchId; draftId = pending.RunId; deckId = pending.DeckId;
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
                DraftRunSessionState.QueueAiChallengeBattleStart(matchId, attemptId);
                _isLoadingBattleScene = true;
                _dailyMessage = After333Localization.T("daily.starting");
                RefreshDailyDungeonUi();
                SceneManager.LoadScene(_battleSceneName);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (this == null) return;
                _dailyMessage = string.Empty;
                await RefreshDailyStatusAsync();
                if (this != null) ShowLobbyError(ex);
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

        // After a Daily Dungeon battle: read the server receipt and show the reward (the card pack opens on screen).
        private async Task ShowPendingDailyResultAsync()
        {
            var attemptId = DailyDungeonSessionState.PendingResultAttemptId;
            if (string.IsNullOrWhiteSpace(attemptId) || !AccountSessionState.IsAuthenticated) return;
            try
            {
                AiChallengeAttemptResponse receipt = null;
                // The result may still be in delivery right after the battle; ask a few times.
                for (var i = 0; i < 4 && this != null; i++)
                {
                    receipt = await new AiChallengeClient(AccountServerUrl)
                        .GetAttemptAsync(AccountSessionState.SessionToken, attemptId, DailyToken);
                    if (receipt != null && receipt.IsFinished) break;
                    await Task.Delay(1500, DailyToken);
                }
                if (this == null || receipt == null || !receipt.IsFinished) return;
                DailyDungeonSessionState.ClearPendingResult(attemptId);
                DailyDungeonSessionState.ClearBattleBinding();
                _dailyMessage = BuildDailyResultText(receipt);
                RefreshDailyDungeonUi();
                if (receipt.Won == true && receipt.RewardCardIds != null && receipt.RewardCardIds.Length > 0)
                    ShowDailyCardPack(receipt.RewardCardIds, CardCopyConversionDto.Describe(receipt.SurplusConversions, receipt.SurplusGold));
                await RefreshDailyStatusAsync();
                // Wallet changes (gold, tickets, Stardust) come from the account refresh.
                await RefreshDailyWalletAsync();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Debug.LogWarning("After333 Daily Dungeon result read failed: " + ex.Message); }
        }

        private async Task RefreshDailyWalletAsync()
        {
            var accountId = AccountSessionState.AccountId;
            var me = await new GuestAuthClient(AccountServerUrl).GetMeAsync(AccountSessionState.SessionToken, DailyToken);
            if (this == null || !string.Equals(accountId, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase)) return;
            AccountSessionState.ApplyMeResponse(me);
            RefreshServerWalletDisplay();
            if (IsDailyDungeonMode && !IsDeckBuildingScene()) RefreshDailyDungeonUi();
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
                if (_expiredDeck && _dailyStatus != null && status.NextResetUtc > _dailyStatus.NextResetUtc)
                {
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
            if (_isLoadingBattleScene) return;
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
