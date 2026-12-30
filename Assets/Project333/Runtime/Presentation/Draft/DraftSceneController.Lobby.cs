using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;
using Style = Project333.Runtime.Presentation.Startup.StartMenuStyle;
using static Project333.Runtime.Presentation.Draft.LobbyArt;

namespace Project333.Runtime.Presentation.Draft
{
    public sealed partial class DraftSceneController
    {
        private Material _mapLight;
        private Vector2 _viewSize, _recordSize;

        private bool IsPreparation => !IsTutorialPracticeMode && gameObject.scene.name == "Draft_VSlice";
        private static string Lobby(string key) => After333Localization.T("draft.lobby_"+key);
        private Text _resetClock, _wins, _losses, _lastCaption, _outcome, _hint, _deckTitle, _heading, _mode;
        private Image _winIcon, _lossIcon, _resultIcon, _dailyIcon, _thumb, _above, _below, _glint, _velvet;
        private RectTransform _summary, _recordRoot, _historyRoot;
        private readonly List<Image> _historyIcons = new List<Image>();
        private string _shownHistory;
        private Button _retryStatus;
        private bool _retryMatch, _inDaily, _retrying;
        private DraftBattleOutcome? _shownOutcome;
        private float _showResultAt=-5;
        private readonly List<string> _shownCards=new List<string>();
        private readonly List<int> _shownLevels=new List<int>();
        private GameLanguage? _deckLanguage;
        private Font LobbyFont => _recordText.font;
        private static readonly Color Cream = new Color(1,.94f,.78f);

        public bool HandleLobbyBack()
        {
            if (CloseDailyHelp()) return true;
            if (IsBonusDungeonInfoOpen) { CloseBonusDungeonInfo(); return true; }
            if (_isPvpMatchmakingActive) { CancelPvpMatchmakingFromUi(); return true; }
            return IsPreparation && (_isDailyBusy || _isPreparingBattle || _isLoadingBattleScene ||
                _isClaimingRewards || _isAbandoningRun || (_runRewardReveal != null &&
                (_runRewardReveal.IsBusy || _runRewardReveal.IsShowingRewards)));
        }

        private void RetryMatch()
        {
            if (!_isPvpMatchmakingActive || !_hasPresentedPvpMatchmakingFailure || _isCancellingPvpMatchmaking) return;
            _retryMatch=true;
            CancelPvpMatchmakingFromUi();
        }

        private void ShowLobbyError(Exception error)
        {
            if (!IsPreparation) { SetStatus(Lobby("failed")); return; }
            if (error != null) Debug.LogWarning("Draft request failed: " + error.GetType().Name);
            SetStatus(Lobby("connection"));
            if (_retryStatus != null) _retryStatus.gameObject.SetActive(true);
        }

        private async void RetryLobby()
        {
            if (_retrying || _isLoadingDailyStatus || _readingReceipt || _accountRefreshCancellation != null) return;
            _retrying=true;
            _retryStatus.interactable=false;
            try
            {
                if (IsDailyDungeonMode)
                {
                    ResetDailyReceiptRetry();
                    _nextDayBoundaryCheckAt = 0;
                    if (AwaitingDailyReceipt && !_checkingDay && AccountSessionState.IsAuthenticated)
                        await ShowPendingDailyResultAsync();
                    else await RefreshDailyStatusAsync();
                }
                else await RefreshServerAccountStateAsync();
            }
            finally
            {
                _retrying=false;
                if (_retryStatus != null) _retryStatus.interactable=true;
            }
        }

        private void SetupLobby()
        {
            var root=(RectTransform)transform;
            var deck=(RectTransform)transform.Find("DeckPanel");
            var run=(RectTransform)transform.Find("RunStatusPanel");
            var controls=(RectTransform)transform.Find("ControlPanel");
            var header=(RectTransform)transform.Find("HeaderPanel");
            var dailyLobby = !IsTutorialPracticeMode && IsDailyDungeonMode;
            var bg=Style.Decoration(root,"DraftMap",Vector2.zero,Vector2.zero,Vector2.one,
                Resources.Load<Sprite>(dailyLobby ? "Project333/UI/DailyGate" : "Project333/UI/DraftMap"),
                dailyLobby ? Color.white : new Color(.59f,.63f,.7f));
            bg.preserveAspect=false;
            Place(bg.rectTransform,0,0,1,.953f);
            var light=Resources.Load<Shader>("Project333/UI/DeckCandlelight");
            if (dailyLobby) SetupDailyAtmosphere(bg.rectTransform);
            else if (bg.sprite!=null && light!=null && light.isSupported)
            {
                _mapLight=new Material(light){ hideFlags=HideFlags.HideAndDontSave };
                _mapLight.EnableKeyword("DRAFT_TACTICAL_MAP");
                bg.material=_mapLight;
            }
            bg.transform.SetAsFirstSibling();
            var cover=transform.Find("Background");
            if (cover!=null) cover.gameObject.SetActive(false);
            var oldBackground = transform.Find("DraftPixelBackground");
            if (oldBackground != null) oldBackground.gameObject.SetActive(false);
            var accent=transform.Find("LeftEdgeAccent");
            if (accent != null) accent.gameObject.SetActive(false);
            foreach(var panel in new[]{deck,run,controls})
            {
                var image=panel.GetComponent<Image>();
                Style.Frame(image);
                image.color=new Color(.045f,.095f,.14f,.84f);
            }
            var title=header.Find("SceneTitle").GetComponent<Text>();
            Swords(header,new Vector2(0,.55f),new Vector2(155,0),38);
            var titleRect=title.rectTransform;
            Place(titleRect,0,.2f,0,.9f);
            titleRect.offsetMin=new Vector2(190,0);
            titleRect.offsetMax=new Vector2(426,0);
            title.alignment=TextAnchor.MiddleLeft;
            title.resizeTextMaxSize=36;
            title.resizeTextMinSize=20;
            title.resizeTextForBestFit=true;
            _resetClock=Label(header,"Reset",LobbyFont,21,Style.Gold,0,.2f,0,.9f,TextAnchor.MiddleLeft);
            _resetClock.rectTransform.offsetMin=new Vector2(388,0);
            _resetClock.rectTransform.offsetMax=new Vector2(690,0);
            _heading=run.Find("RunStatusHeading").GetComponent<Text>();
            _mode=controls.Find("BattleModeHeading").GetComponent<Text>();
            _hint=deck.Find("DeckScrollHint").GetComponent<Text>();
            _deckTitle=deck.Find("DeckTitleText").GetComponent<Text>();
            _hint.fontSize=20;
            _hint.resizeTextForBestFit=true;
            _hint.resizeTextMaxSize=20;
            _hint.resizeTextMinSize=14;
            _runtimeDeckSummaryText.transform.parent.gameObject.SetActive(false);
            var deckSurface=_runtimeDeckPanelSurface.GetComponent<Image>();
            if (deckSurface!=null) deckSurface.color=Color.clear;
            _summary=new GameObject("DeckComposition",typeof(RectTransform)).GetComponent<RectTransform>();
            _summary.SetParent(deck,false);
            Place(_summary,.05f,.70f,.95f,.88f);
            Place((RectTransform)_runtimeDeckPanelScrollRect.transform,.035f,.01f,.965f,.77f);
            var view=_runtimeDeckPanelScrollRect.viewport;
            _thumb=Style.Decoration(view,"Thumb",Vector2.one,new Vector2(-3,0),new Vector2(4,60),null,Style.Gold);
            _thumb.rectTransform.pivot=new Vector2(.5f,1);
            _above=Edge(view,true);
            _below=Edge(view,false);
            _runtimeDeckPanelScrollRect.onValueChanged.AddListener(UpdateEdges);
            _recordRoot=new GameObject("Score",typeof(RectTransform)).GetComponent<RectTransform>();
            _recordRoot.SetParent(run,false);
            Place(_recordRoot,0,0,1,1);
            _winIcon=Style.Decoration(_recordRoot,"Win",new Vector2(0f,.57f),Vector2.zero,new Vector2(108,52),Icon(Mark.Win),Color.white);
            _winIcon.rectTransform.pivot=new Vector2(0f,.5f);
            _lossIcon=Style.Decoration(_recordRoot,"Loss",new Vector2(0f,.57f),Vector2.zero,new Vector2(108,52),Icon(Mark.Loss),Color.white);
            _lossIcon.rectTransform.pivot=new Vector2(0f,.5f);
            _wins=Label(_recordRoot,"Wins",LobbyFont,40,Style.Gold,0f,.57f,0f,.57f,TextAnchor.MiddleLeft);
            _wins.rectTransform.pivot=new Vector2(0f,.5f);
            _losses=Label(_recordRoot,"Losses",LobbyFont,40,new Color(1,.57f,.52f),0f,.57f,0f,.57f,TextAnchor.MiddleLeft);
            _losses.rectTransform.pivot=new Vector2(0f,.5f);
            _lastCaption=Label(_recordRoot,"Last",LobbyFont,24,new Color(.65f,.8f,.8f),0f,.22f,0f,.22f,TextAnchor.MiddleLeft);
            _lastCaption.rectTransform.pivot=new Vector2(0f,.5f);
            _lastCaption.resizeTextForBestFit=false;
            _lastCaption.horizontalOverflow=HorizontalWrapMode.Overflow;
            _lastCaption.verticalOverflow=VerticalWrapMode.Overflow;
            _resultIcon=Style.Decoration(_recordRoot,"Result",new Vector2(0f,.22f),Vector2.zero,new Vector2(81,39),null,Color.white);
            _outcome=Label(_recordRoot,"Outcome",LobbyFont,26,Cream,0f,.22f,0f,.22f,TextAnchor.MiddleLeft);
            _outcome.rectTransform.pivot=new Vector2(0f,.5f);
            _historyRoot=new GameObject("History",typeof(RectTransform)).GetComponent<RectTransform>();
            _historyRoot.SetParent(_recordRoot,false);
            Place(_historyRoot,0,0,1,1);
            _dailyIcon=Style.Decoration(run,"Dungeon",new Vector2(.90f,.86f),Vector2.zero,Vector2.one*34,null,Style.Gold);
            var pvp=(RectTransform)_startPvpBattleButton.transform;
            var bonus=(RectTransform)_startPveBattleButton.transform;
            Swords(pvp,new Vector2(.13f,.5f),Vector2.zero,52);
            Style.Decoration(bonus,"Chest",new Vector2(.13f,.5f),Vector2.zero,new Vector2(50,42),Icon(Mark.Chest),Style.Gold);
            var velvet=Style.Decoration(bonus,"Velvet",Vector2.zero,Vector2.zero,Vector2.one,null,new Color(.34f,.11f,.55f,.67f));
            _velvet=velvet;
            Place(velvet.rectTransform,.048f,.155f,.952f,.845f);
            velvet.transform.SetAsFirstSibling();
            _glint=Style.Decoration(pvp,"Glow",new Vector2(.5f,.16f),Vector2.zero,new Vector2(174,3),null,Style.Gold);
            _statusText.text=string.Empty;
            if (_serverWalletText != null && _serverWalletText.transform.parent is RectTransform walletRect)
            {
                _serverWalletPanelRect = walletRect;
                _serverWalletPanelImage = walletRect.GetComponent<Image>();
                if (_serverWalletPanelImage != null) _serverWalletPanelImage.enabled = true;
            }
            _statusText.fontSize=22;
            _statusText.color=Cream;
            Place(_statusText.rectTransform,.54f,.03f,.85f,.105f);
            _retryStatus=LobbyArt.Action(root,LobbyFont,.856f,.033f,.958f,.102f);
            _retryStatus.onClick.AddListener(RetryLobby);
            _retryStatus.gameObject.SetActive(false);
        }

        private void RefreshTutorialLobby(IReadOnlyList<string> cards)
        {
            if (_runtimeDeckPanelText == null || _runtimeDeckPanelScrollRect == null || _recordText == null) return;
            if (_recordRoot == null) SetupLobby();
            _inDaily = false;
            _heading.text = After333Localization.T("draft.scene_this_run");
            _mode.text = After333Localization.T("draft.scene_next_battle");
            if (_retryStatus != null) _retryStatus.gameObject.SetActive(false);
            _recordRoot.gameObject.SetActive(true);
            _recordText.gameObject.SetActive(false);
            if (_lastResultText != null) _lastResultText.gameObject.SetActive(false);
            if (_dailyIcon != null) _dailyIcon.gameObject.SetActive(false);
            if (_resetClock != null) _resetClock.gameObject.SetActive(false);
            if (_statusText != null) _statusText.text = string.Empty;

            // Keep the tutorial Skip/Chapter controls at top-left completely uncovered by the borrowed scene header.
            var header = transform.Find("HeaderPanel");
            if (header != null)
            {
                var headerTitle = header.Find("SceneTitle");
                if (headerTitle != null) headerTitle.gameObject.SetActive(false);
                var headerSwords = header.Find("CrossedSwords");
                if (headerSwords != null) headerSwords.gameObject.SetActive(false);
            }

            var battle = (RectTransform)_startPvpBattleButton.transform;
            var bonus = (RectTransform)_startPveBattleButton.transform;
            battle.Find("CrossedSwords")?.gameObject.SetActive(true);
            bonus.Find("Chest")?.gameObject.SetActive(true);
            bonus.Find("Velvet")?.gameObject.SetActive(true);
            Place(battle, .055f, .49f, .945f, .819f);
            Place(bonus, .095f, .19f, .905f, .455f);
            _startPveBattleButton.image.color = Color.white;
            if (_serverWalletPanelRect != null && _serverWalletPanelRect.TryGetComponent<Image>(out var wallet))
            {
                wallet.enabled = true;
                Style.Frame(wallet);
            }

            // Always show fixed local tutorial run record (0 Wins / 0 Losses), never live account run state.
            _wins.text = "0";
            _losses.text = "0";
            _lastCaption.text = string.Empty;
            _resultIcon.enabled = false;
            _outcome.text = string.Empty;
            RefreshRunHistoryIcons(string.Empty);
            LayoutRecordPanel(null);

            int n = cards?.Count ?? 0;
            _deckLanguage = After333Localization.CurrentLanguage;
            _shownCards.Clear();
            _shownLevels.Clear();
            for (int i = 0; i < n; i++)
            {
                _shownCards.Add(cards[i]);
                _shownLevels.Add(0);
            }

            _deckTitle.text = After333Localization.T("draft.deck_title") + (n > 0 ? " (" + n + "/33)" : "");
            _hint.text = n > 0 ? After333Localization.T("draft.guide") : "";
            _summary.gameObject.SetActive(n > 0);
            if (n > 0) RefreshComposition(cards);
            Place((RectTransform)_runtimeDeckPanelScrollRect.transform, .035f, .01f, .965f, n > 0 ? .77f : .985f);
            ConfigureTutorialDeckList(_deckListText);
            ConfigureTutorialDeckList(_runtimeDeckListDisplayText);
            ConfigureTutorialDeckList(_runtimeDeckPanelText);
            _runtimeDeckPanelText.GetComponent<DeckListColumnsView>()?.ShowLobbyStars();
            string signature = string.Join("|", _shownCards);
            RefreshRuntimeDeckPanelScrollLayout(_lastDeckListViewportSignature != signature);
            _lastDeckListViewportSignature = signature;
            _viewSize = _runtimeDeckPanelScrollRect.viewport.rect.size;
            UpdateEdges(Vector2.zero);
        }

        private void RefreshLobby(IReadOnlyList<string> cards,bool ended)
        {
            if (_runtimeDeckPanelText==null || _runtimeDeckPanelScrollRect==null || _recordText==null) return;
            if (_recordRoot==null) SetupLobby();
            bool daily=IsDailyDungeonMode;
            bool modeChanged=daily!=_inDaily;
            bool changed=_deckLanguage!=After333Localization.CurrentLanguage || modeChanged;
            _inDaily=daily;
            if(changed)
            {
                if (modeChanged) SetStatus(null);
                _heading.text=daily?Lobby("daily"):After333Localization.T("draft.scene_this_run");
                _mode.text=daily?Lobby("challenge"):After333Localization.T("draft.scene_next_battle");
                _retryStatus.GetComponentInChildren<Text>(true).text=Lobby("retry");
                _recordRoot.gameObject.SetActive(!daily);
                _recordText.gameObject.SetActive(daily);
                _lastResultText.gameObject.SetActive(daily);
                _dailyIcon.gameObject.SetActive(daily);
                _resetClock.gameObject.SetActive(daily);
                var battle=(RectTransform)_startPvpBattleButton.transform;
                var bonus=(RectTransform)_startPveBattleButton.transform;
                battle.Find("CrossedSwords").gameObject.SetActive(!daily);
                bonus.Find("Chest").gameObject.SetActive(!daily);
                bonus.Find("Velvet").gameObject.SetActive(!daily);
                if(daily)
                {
                    Place(bonus,.08f,.54f,.92f,.81f);
                    Place(battle,.055f,.19f,.945f,.50f);
                }
                else
                {
                    Place(battle,.055f,.49f,.945f,.819f);
                    Place(bonus,.095f,.19f,.905f,.455f);
                }
                _startPveBattleButton.image.color=Color.white;
                if (_serverWalletPanelRect!=null && _serverWalletPanelRect.TryGetComponent<Image>(out var wallet))
                {
                    wallet.enabled=true;
                    Style.Frame(wallet);
                }
            }
            if (daily)
            {
                UpdateResetClock();
                var kind=_dailyStatus?.RewardKind;
                _dailyIcon.enabled=kind!=null;
                _dailyIcon.sprite=Icon(kind=="gold"?Mark.Coin:kind=="card_pack"?Mark.Pack:kind=="stardust"?Mark.Shard:Mark.Ticket);
            }
            else
            {
                int w=DraftRunSessionState.Wins;
                _wins.text=w.ToString();
                _losses.text=DraftRunSessionState.Losses.ToString();
                var outcome=DraftRunSessionState.LobbyOutcome;
                if (_shownOutcome!=outcome)
                {
                    _shownOutcome=outcome;
                    _showResultAt=Time.unscaledTime;
                }
                _lastCaption.text=outcome.HasValue?Lobby("last")+":":string.Empty;
                bool win=outcome==DraftBattleOutcome.Victory;
                bool draw=outcome==DraftBattleOutcome.Draw;
                _resultIcon.enabled=outcome.HasValue;
                _resultIcon.sprite=Icon(win?Mark.Win:draw?Mark.Scale:Mark.Loss);
                _outcome.text=!outcome.HasValue
                    ? string.Empty
                    : draw
                        ? Lobby("draw")
                        : win && DraftRunSessionState.BonusGold>0
                            ? "+"+DraftRunSessionState.BonusGold+" GOLD"
                            : string.Empty;
                RefreshRunHistoryIcons(DraftRunSessionState.OutcomeHistory);
                LayoutRecordPanel(outcome);
            }

            int n=cards?.Count??0;
            changed |= n!=_shownCards.Count;
            for(int i=0;!changed && i<n;i++)
                changed=cards[i]!=_shownCards[i] || _shownLevels[i]!=AccountSessionState.GetOwnedCardUpgradeLevel(cards[i]);
            if(!changed) return;
            _deckLanguage=After333Localization.CurrentLanguage;
            _shownCards.Clear();
            _shownLevels.Clear();
            for(int i=0;i<n;i++)
            {
                _shownCards.Add(cards[i]);
                _shownLevels.Add(AccountSessionState.GetOwnedCardUpgradeLevel(cards[i]));
            }
            _deckTitle.text=(daily?Lobby("today"):After333Localization.T("draft.deck_title"))+(n>0?" ("+n+"/33)":"");
            _hint.text=n>0?After333Localization.T("draft.guide"):"";
            _summary.gameObject.SetActive(n>0);
            if(n>0) RefreshComposition(cards);
            Place((RectTransform)_runtimeDeckPanelScrollRect.transform,.035f,.01f,.965f,n>0?.77f:.985f);
            DeckListCardHoldPreview.Configure(_runtimeDeckPanelText,cards,ResolveCardAsset,
                daily?After333Localization.T("daily.deck_empty"):Lobby("empty"),namesAndCostsOnly:true,showCosts:false);
            _runtimeDeckPanelText.GetComponent<DeckListColumnsView>()?.ShowLobbyStars();
            string signature=string.Join("|",_shownCards);
            RefreshRuntimeDeckPanelScrollLayout(_lastDeckListViewportSignature!=signature);
            _lastDeckListViewportSignature=signature;
            _viewSize=_runtimeDeckPanelScrollRect.viewport.rect.size;
            UpdateEdges(Vector2.zero);
        }

        private void UpdateResetClock()
        {
            if (_resetClock!=null) _resetClock.text=_dailyStatus==null?"":After333Localization.Tf("draft.lobby_reset",
                DailyDungeonSessionState.FormatTimeUntil(_dailyStatus.NextResetUtc,DailyServerNow()));
        }

        private void RefreshRunHistoryIcons(string history)
        {
            var normalized = history ?? string.Empty;
            if (string.Equals(_shownHistory, normalized, StringComparison.Ordinal)) return;
            _shownHistory = normalized;
            if (_historyRoot == null) return;
            while (_historyIcons.Count < normalized.Length)
            {
                int idx = _historyIcons.Count;
                var img = Style.Decoration(_historyRoot, "Result" + idx, new Vector2(0f, .57f), Vector2.zero,
                    Vector2.one * 22f, null, Color.white);
                _historyIcons.Add(img);
            }
            for (int i = 0; i < _historyIcons.Count; i++)
            {
                var img = _historyIcons[i];
                if (i < normalized.Length)
                {
                    img.gameObject.SetActive(true);
                    img.sprite = Icon(normalized[i] == 'W' ? Mark.WinStar : Mark.LossCross);
                    img.color = Color.white;
                }
                else
                {
                    img.gameObject.SetActive(false);
                }
            }
        }

        private void LayoutRecordPanel(DraftBattleOutcome? outcome)
        {
            if (_recordRoot == null) return;
            var rectSize = _recordRoot.rect.size;
            _recordSize = rectSize;
            float panelWidth = rectSize.x > 1f ? rectSize.x : 816f;
            float leftMargin = Mathf.Round(panelWidth * 0.045f);

            if (_winIcon != null)
            {
                _winIcon.rectTransform.anchoredPosition = new Vector2(leftMargin, 0f);
                _winIcon.rectTransform.sizeDelta = new Vector2(108f, 52f);
            }
            if (_wins != null)
            {
                _wins.rectTransform.anchoredPosition = new Vector2(leftMargin + 118f, 0f);
                _wins.rectTransform.sizeDelta = new Vector2(58f, 56f);
            }
            if (_lossIcon != null)
            {
                _lossIcon.rectTransform.anchoredPosition = new Vector2(leftMargin + 186f, 0f);
                _lossIcon.rectTransform.sizeDelta = new Vector2(108f, 52f);
            }
            if (_losses != null)
            {
                _losses.rectTransform.anchoredPosition = new Vector2(leftMargin + 304f, 0f);
                _losses.rectTransform.sizeDelta = new Vector2(44f, 56f);
            }

            int historyCount = _shownHistory != null ? _shownHistory.Length : 0;
            if (historyCount > 0 && _historyRoot != null)
            {
                float historyLeft = leftMargin + 356f;
                float availWidth = Mathf.Max(60f, panelWidth - leftMargin - historyLeft);
                float iconSize = availWidth >= 260f ? 22f : 20f;
                float step = iconSize + 4f;
                int cols = Mathf.Max(1, Mathf.FloorToInt((availWidth + 4f) / step));
                int rows = (historyCount + cols - 1) / cols;
                float topY = rows == 1 ? 0f : rows == 2 ? step * 0.5f : 18f;
                for (int i = 0; i < historyCount && i < _historyIcons.Count; i++)
                {
                    int col = i % cols;
                    int row = i / cols;
                    var rt = _historyIcons[i].rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0f, .57f);
                    rt.pivot = new Vector2(.5f, .5f);
                    rt.sizeDelta = new Vector2(iconSize, iconSize);
                    rt.anchoredPosition = new Vector2(
                        historyLeft + col * step + iconSize * 0.5f,
                        topY - row * step);
                }
            }

            float captionWidth = _lastCaption != null && !string.IsNullOrEmpty(_lastCaption.text)
                ? Mathf.Ceil(_lastCaption.preferredWidth)
                : 0f;
            if (_lastCaption != null)
            {
                _lastCaption.rectTransform.anchoredPosition = new Vector2(leftMargin, 0f);
                _lastCaption.rectTransform.sizeDelta = new Vector2(captionWidth + 4f, 44f);
            }

            bool isDraw = outcome == DraftBattleOutcome.Draw;
            float iconWidth = isDraw ? 39f : 81f;
            const float iconHeight = 39f;
            const float gapAfterColon = 12f;
            const float gapAfterIcon = 12f;
            if (_resultIcon != null)
            {
                _resultIcon.rectTransform.sizeDelta = new Vector2(iconWidth, iconHeight);
                _resultIcon.rectTransform.anchoredPosition = new Vector2(
                    leftMargin + captionWidth + gapAfterColon + iconWidth * 0.5f, 0f);
            }
            if (_outcome != null)
            {
                float outcomeLeft = leftMargin + captionWidth + gapAfterColon + iconWidth + gapAfterIcon;
                float outcomeWidth = Mathf.Max(60f, panelWidth - leftMargin - outcomeLeft);
                _outcome.rectTransform.anchoredPosition = new Vector2(outcomeLeft, 0f);
                _outcome.rectTransform.sizeDelta = new Vector2(outcomeWidth, 44f);
            }
        }

        private void AnimateLobby()
        {
            if (_glint==null) return;
            var size=_runtimeDeckPanelScrollRect.viewport.rect.size;
            if (size!=_viewSize && size.x>1 && size.y>1)
            {
                _viewSize=size;
                _runtimeDeckPanelText.GetComponent<DeckListColumnsView>()?.RefreshLayout();
                RefreshRuntimeDeckPanelScrollLayout(false);
                UpdateEdges(Vector2.zero);
            }
            if (!_inDaily && _recordRoot != null)
            {
                var recordSize = _recordRoot.rect.size;
                if (recordSize != _recordSize && recordSize.x > 1f && recordSize.y > 1f)
                    LayoutRecordPanel(IsTutorialPracticeMode ? (DraftBattleOutcome?)null : DraftRunSessionState.LobbyOutcome);
            }
            _glint.enabled=_startPvpBattleButton.interactable;
            if (_inDaily) return;
            _velvet.color=new Color(.34f,.11f,.55f,_startPveBattleButton.interactable ? .67f : .28f);
            _glint.color=new Color(1,.84f,.4f,.45f+.3f*Mathf.Sin(Time.unscaledTime*2));
            float scale=1+.15f*Mathf.Max(0,1-(Time.unscaledTime-_showResultAt)*2.5f);
            _resultIcon.transform.localScale=Vector3.one*scale;
        }

        private static Image Edge(RectTransform view,bool top)
        {
            var edge=Style.Decoration(view,top?"Above":"Below",Vector2.zero,Vector2.zero,Vector2.one,null,Color.clear);
            Place(edge.rectTransform,0,top?1:0,.985f,top?1:0);
            edge.rectTransform.pivot=new Vector2(.5f,top?1:0);
            edge.rectTransform.sizeDelta=new Vector2(0,20);
            for(int i=0;i<6;i++)
            {
                var band=Style.Decoration(edge.rectTransform,"Shade"+i,Vector2.zero,Vector2.zero,Vector2.one,null,
                    new Color(.045f,.095f,.14f,.13f*(top?i+1:6-i)));
                Place(band.rectTransform,0,i/6f,1,(i+1)/6f);
            }
            return edge;
        }

        private void UpdateEdges(Vector2 unused)
        {
            if (_thumb==null) return;
            var scroll=_runtimeDeckPanelScrollRect;
            float h=scroll.viewport.rect.height;
            float content=scroll.content.rect.height;
            bool active=content>h+5 && _shownCards.Count>0;
            float y=Mathf.Clamp01(scroll.verticalNormalizedPosition);
            _thumb.enabled=active;
            _above.gameObject.SetActive(active && y<.995f);
            _below.gameObject.SetActive(active && y>.005f);
            if(!active) return;
            float height=h*h/content;
            _thumb.rectTransform.sizeDelta=new Vector2(4,height);
            _thumb.rectTransform.anchoredPosition=new Vector2(-3,(y-1)*(h-height));
        }

        private readonly Text[] _labels=new Text[15];
        private readonly RectTransform[] _bars=new RectTransform[8];
        private void RefreshComposition(IReadOnlyList<string> cards)
        {
            var counts=new int[15];
            foreach(var id in cards)
            {
                var card=ResolveCardAsset(id);
                if(card==null) continue;
                counts[card is UnitCardDefinitionAsset?0:card is BuildingCardDefinitionAsset?1:2]++;
                counts[card.Affiliation==CardAffiliation.Fantasy?3:card.Affiliation==CardAffiliation.Murim?4:
                    card.Affiliation==CardAffiliation.ScienceCivilization?5:6]++;
                var c=card.Cost;
                counts[7+Mathf.Clamp(c.Mana+c.Power+c.Gold+c.Qi,0,7)]++;
            }
            if(_labels[0]==null)
            {
                var palette=new[]{new Color(.53f,.82f,1),new Color(.47f,.95f,.68f),new Color(1,.66f,.42f),Cream};
                for(int i=0;i<3;i++)
                {
                    float center=(i+.5f)/3;
                    Style.Decoration(_summary,"Type"+i,new Vector2(center,.89f),new Vector2(-20,0),Vector2.one*26,DeckGlyphs.Get(i),Style.Gold);
                    _labels[i]=Label(_summary,"Count"+i,LobbyFont,24,Cream,center,.79f,center+.09f,1,TextAnchor.MiddleLeft);
                }
                for(int i=0;i<4;i++)
                    _labels[i+3]=Label(_summary,"Civilization"+i,LobbyFont,22,palette[i],i*.25f,.56f,(i+1)*.25f,.79f);
                for(int i=0;i<8;i++)
                {
                    float x=i/8f;
                    var track=Style.Decoration(_summary,"Track"+i,Vector2.zero,Vector2.zero,Vector2.one,null,new Color(.16f,.24f,.27f));
                    Place(track.rectTransform,x+.018f,.15f,x+.107f,.40f);
                    _bars[i]=Style.Decoration(track.rectTransform,"Bar",Vector2.zero,Vector2.zero,Vector2.one,null,
                        i<3?new Color(.3f,.76f,.68f):i<6?new Color(.8f,.59f,.29f):new Color(.86f,.42f,.36f)).rectTransform;
                    _labels[7+i]=Label(_summary,"Amount"+i,LobbyFont,19,Cream,x,.4f,x+.125f,.56f);
                    Label(_summary,"Cost"+i,LobbyFont,18,new Color(.68f,.8f,.81f),x,0,x+.125f,.15f).text=i==7?"7+":i.ToString();
                }
            }
            var civ=After333Localization.Tf("draft.summary_civilizations",counts[3],counts[4],counts[5],counts[6]).Split('·');
            for(int i=0;i<15;i++) _labels[i].text=i>=3 && i<7 && civ.Length==4?civ[i-3].Trim():counts[i].ToString();
            int max=1;
            for(int i=7;i<15;i++) max=Math.Max(max,counts[i]);
            for(int i=0;i<8;i++) Place(_bars[i],0,0,1,counts[i+7]/(float)max);
        }
    }
}