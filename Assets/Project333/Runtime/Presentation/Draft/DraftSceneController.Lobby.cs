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
        private Vector2 _viewSize;

        private bool IsPreparation => !IsTutorialPracticeMode && gameObject.scene.name == "Draft_VSlice";
        private static string Lobby(string key) => After333Localization.T("draft.lobby_"+key);
        private Text _resetClock, _wins, _losses, _progress, _outcome, _hint, _deckTitle, _heading, _mode;
        private Image _resultIcon, _dailyIcon, _thumb, _above, _below, _glint, _velvet;
        private RectTransform _progressFill, _summary, _recordRoot;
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
            if (_retrying || _isLoadingDailyStatus || _accountRefreshCancellation != null) return;
            _retrying=true;
            _retryStatus.interactable=false;
            try
            {
                if (IsDailyDungeonMode) await RefreshDailyStatusAsync();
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
            var bg=Style.Decoration(root,"DraftMap",Vector2.zero,Vector2.zero,Vector2.one,
                Resources.Load<Sprite>("Project333/UI/DraftMap"),new Color(.59f,.63f,.7f));
            bg.preserveAspect=false;
            Place(bg.rectTransform,0,0,1,.953f);
            var light=Resources.Load<Shader>("Project333/UI/DeckCandlelight");
            if (bg.sprite!=null && light!=null && light.isSupported)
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
            Style.Decoration(_recordRoot,"Win",new Vector2(.13f,.63f),Vector2.zero,new Vector2(108,52),Icon(Mark.Win),Color.white);
            Style.Decoration(_recordRoot,"Loss",new Vector2(.40f,.63f),Vector2.zero,new Vector2(108,52),Icon(Mark.Loss),Color.white);
            _wins=Label(_recordRoot,"Wins",LobbyFont,40,Style.Gold,.22f,.48f,.30f,.78f);
            _losses=Label(_recordRoot,"Losses",LobbyFont,40,new Color(1,.57f,.52f),.49f,.48f,.56f,.78f);
            _progress=Label(_recordRoot,"Goal",LobbyFont,24,Cream,.57f,.48f,.96f,.78f,TextAnchor.MiddleRight);
            var track=Style.Decoration(_recordRoot,"Track",Vector2.zero,Vector2.zero,Vector2.one,null,new Color(.19f,.29f,.32f));
            Place(track.rectTransform,.045f,.38f,.955f,.42f);
            _progressFill=Style.Decoration(track.rectTransform,"Progress",Vector2.zero,Vector2.zero,Vector2.one,null,Style.Gold).rectTransform;
            _resultIcon=Style.Decoration(_recordRoot,"Result",new Vector2(.34f,.19f),Vector2.zero,new Vector2(81,39),null,Color.white);
            _outcome=Label(_recordRoot,"Outcome",LobbyFont,27,Cream,.455f,.04f,.98f,.33f,TextAnchor.MiddleLeft);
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

        private void RefreshLobby(IReadOnlyList<string> cards,bool ended)
        {
            if (_runtimeDeckPanelText==null || _runtimeDeckPanelScrollRect==null || _recordText==null) return;
            if (_recordRoot==null) SetupLobby();
            bool daily=IsDailyDungeonMode;
            bool changed=_deckLanguage!=After333Localization.CurrentLanguage || daily!=_inDaily;
            _inDaily=daily;
            if(changed)
            {
                if (daily != _recordText.gameObject.activeSelf) SetStatus(null);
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
                _progress.text=ended?Lobby("end"):After333Localization.Tf("draft.lobby_progress",Math.Max(0,33-w));
                Place(_progressFill,0,0,Mathf.Clamp01(w/33f),1);
                var outcome=DraftRunSessionState.LobbyOutcome;
                if (_shownOutcome!=outcome)
                {
                    _shownOutcome=outcome;
                    _showResultAt=Time.unscaledTime;
                }
                var caption=_recordRoot.Find("Last");
                if(caption==null) caption=Label(_recordRoot,"Last",LobbyFont,21,new Color(.65f,.8f,.8f),.045f,.04f,.26f,.33f,TextAnchor.MiddleLeft).transform;
                caption.GetComponent<Text>().text=outcome.HasValue?Lobby("last"):"";
                bool win=outcome==DraftBattleOutcome.Victory;
                bool draw=outcome==DraftBattleOutcome.Draw;
                _resultIcon.enabled=outcome.HasValue;
                _resultIcon.sprite=Icon(win?Mark.Win:draw?Mark.Scale:Mark.Loss);
                _outcome.text=outcome.HasValue?Lobby(win?"win":draw?"draw":"loss"):"";
                if(win && DraftRunSessionState.BonusGold>0) _outcome.text+=" +"+DraftRunSessionState.BonusGold+" GOLD";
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