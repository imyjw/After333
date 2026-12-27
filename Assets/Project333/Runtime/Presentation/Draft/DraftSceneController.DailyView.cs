using System;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Startup;
using UnityEngine;
using UnityEngine.UI;
using static Project333.Runtime.Presentation.Draft.LobbyArt;
using Style = Project333.Runtime.Presentation.Startup.StartMenuStyle;

namespace Project333.Runtime.Presentation.Draft
{
    public sealed partial class DraftSceneController
    {
        private static readonly string[] DefaultWeek = { "gold", "card_pack", "stardust", "gold", "card_pack", "stardust", "tickets" };
        private static readonly Color MistText = new Color(.72f,.84f,.87f);
        private static string DailyString(string key) => After333Localization.T("daily." + key);
        private RectTransform _emptyDeck, _dailyHelp, _dailyHeader, _dailyResultRow;
        private Image _hero, _dailyPay, _dailyCheck, _lastMark, _lastAward, _todayIcon, _packCount;
        private Text _emptyTitle, _emptyDetail, _dayName, _dungeon, _perWin, _challengeCount, _dailyReady,
            _lastBattle, _lastAmount, _todayTotal, _tomorrow, _helpTitle, _helpBody, _helpClose;
        private Button _dailyHome;
        private readonly Text[] _rules = new Text[3], _days = new Text[7];
        private readonly Image[] _weekIcons = new Image[7], _dayFrames = new Image[7], _gates = new Image[3];
        private float _dailyWidth;

        private static Sprite DailySprite(string kind)
        {
            string path = kind switch
            {
                "gold" => "ServerGoldIcon128",
                "tickets" => "ServerTicketIcon128",
                "stardust" => "StardustIcon128",
                "card_pack" => "Shop/ShopProduct_CardPack",
                _ => null
            };
            return path == null ? null : Resources.Load<Sprite>("Project333/UI/" + path);
        }

        private static Image DailyImage(RectTransform parent, string name, float l, float b, float r, float t,
            Sprite sprite = null)
        {
            var image = Style.Decoration(parent,name,Vector2.zero,Vector2.zero,Vector2.one,sprite,Color.white);
            Place(image.rectTransform,l,b,r,t);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private void BuildDailyRoom()
        {
            var deck = (RectTransform)transform.Find("DeckPanel");
            var run = (RectTransform)transform.Find("RunStatusPanel");
            var panel = (RectTransform)transform.Find("ControlPanel");
            _dailyHeader = (RectTransform)transform.Find("HeaderPanel");
            Place(deck,.055f,.075f,.455f,.835f);
            Place(run,.545f,.482f,.945f,.835f);
            Place(panel,.545f,.098f,.945f,.462f);
            Place(_statusText.rectTransform,.545f,.01f,.83f,.092f);
            _statusText.alignment = TextAnchor.MiddleLeft;
            Place((RectTransform)_retryStatus.transform,.838f,.012f,.945f,.09f);
            _emptyDeck = new GameObject("DailyEmptyDeck",typeof(RectTransform)).GetComponent<RectTransform>();
            _emptyDeck.SetParent(deck,false);
            Place(_emptyDeck,.03f,.04f,.97f,.875f);
            var back = Resources.Load<Texture2D>("Project333/CardArtwork/OpponentCardBack2")
                ?? Resources.Load<Texture2D>("Project333/CardArtwork/OpponentCardBack");
            foreach (int side in new[] { -1, 1, 0 })
            {
                var card = new GameObject("Back",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                card.transform.SetParent(_emptyDeck,false);
                card.raycastTarget = false;
                card.texture = back;
                card.rectTransform.anchorMin = card.rectTransform.anchorMax = new Vector2(.5f,.75f);
                card.rectTransform.sizeDelta = new Vector2(148,206);
                card.rectTransform.anchoredPosition = new Vector2(side*91,-Math.Abs(side)*24);
                card.rectTransform.localRotation = Quaternion.Euler(0,0,-side*16);
                if (side != 0) card.color = new Color(.78f,.79f,.86f);
            }
            _emptyTitle = Label(_emptyDeck,"Prompt",LobbyFont,32,Cream,.015f,.445f,.985f,.54f);
            _emptyDetail = Label(_emptyDeck,"Detail",LobbyFont,24,MistText,.01f,.368f,.99f,.45f);
            var line = DailyImage(_emptyDeck,"Divider",.19f,.328f,.81f,.331f);
            line.color = new Color(.86f,.7f,.41f,.44f);
            for (int i=0; i<3; i++)
            {
                float y = .208f-i*.088f;
                var emblem = DailyImage(_emptyDeck,"RuleIcon"+i,.21f,y+.012f,.30f,y+.068f,
                    i==0 ? DailySprite("tickets") : i==1 ? Icon(Mark.Pack) : _gateSprite);
                if (i==1) emblem.color = Style.Gold;
                _rules[i] = Label(_emptyDeck,"Rule",LobbyFont,25,Cream,.325f,y,.98f,y+.08f,TextAnchor.MiddleLeft);
            }

            _hero = DailyImage(run,"DailyArt",.035f,.405f,.365f,.96f);
            _dayName = Label(run,"Weekday",LobbyFont,24,Style.Gold,.395f,.782f,.96f,.908f,TextAnchor.MiddleLeft);
            _dungeon = Label(run,"DungeonName",LobbyFont,40,Cream,.39f,.602f,.97f,.78f,TextAnchor.MiddleLeft);
            _dailyPay = DailyImage(run,"WinReward",.39f,.44f,.465f,.565f);
            _perWin = Label(run,"PerWin",LobbyFont,26,MistText,.485f,.43f,.985f,.575f,TextAnchor.MiddleLeft);
            for (int i=0;i<7;i++)
            {
                float x = .04f + i*.132f;
                var cell = DailyImage(run,"Day"+i,x,.054f,x+.124f,.367f);
                cell.preserveAspect = false;
                Style.Frame(cell);
                _dayFrames[i] = cell;
                _days[i] = Label(cell.rectTransform,"Day",LobbyFont,22,Cream,.04f,.555f,.96f,.94f);
                _weekIcons[i] = DailyImage(cell.rectTransform,"Reward",.17f,.09f,.83f,.51f);
            }

            _challengeCount = Label(panel,"Attempts",LobbyFont,25,Cream,.048f,.745f,.39f,.936f,TextAnchor.MiddleLeft);
            for (int i=0;i<3;i++)
                _gates[i] = DailyImage(panel,"Attempt"+i,.398f+i*.145f,.746f,.53f+i*.145f,.937f);
            var help = LobbyArt.Action(panel,LobbyFont,.863f,.754f,.96f,.93f);
            help.name = "DailyInfo";
            help.GetComponentInChildren<Text>().text = "i";
            help.onClick.AddListener(() => _dailyHelp.gameObject.SetActive(true));
            _dailyCheck = DailyImage(panel,"Ready",.055f,.605f,.107f,.693f,_checkSprite);
            _dailyReady = Label(panel,"DeckState",LobbyFont,24,new Color(.61f,.91f,.74f),.12f,.577f,.49f,.72f,TextAnchor.MiddleLeft);
            _todayIcon = DailyImage(panel,"EarnedIcon",.51f,.60f,.575f,.696f);
            _todayTotal = Label(panel,"Earned",LobbyFont,23,Style.Gold,.591f,.575f,.969f,.72f,TextAnchor.MiddleLeft);
            _dailyResultRow = new GameObject("DailyResult",typeof(RectTransform)).GetComponent<RectTransform>();
            _dailyResultRow.SetParent(transform,false);
            _lastMark = DailyImage(_dailyResultRow,"LastMark",.051f,.09f,.185f,.91f);
            _lastBattle = Label(_dailyResultRow,"LastBattle",LobbyFont,23,MistText,.196f,0,.62f,1,TextAnchor.MiddleLeft);
            _lastAward = DailyImage(_dailyResultRow,"LastReward",.632f,.13f,.717f,.87f);
            _lastAmount = Label(_dailyResultRow,"LastAmount",LobbyFont,26,Style.Gold,.73f,0,.964f,1,TextAnchor.MiddleLeft);
            _tomorrow = Label(panel,"Tomorrow",LobbyFont,22,Style.Gold,.43f,.575f,.965f,.72f,TextAnchor.MiddleRight);
            _dailyHome = LobbyArt.Action(panel,LobbyFont,.115f,.088f,.885f,.363f);
            _dailyHome.name = "DailyHome";
            _dailyHome.onClick.AddListener(ReturnFromDailyDungeon);
            BuildDailyHelp();
        }

        private void BuildDailyHelp()
        {
            var shade = DailyImage((RectTransform)transform,"DailyRules",0,0,1,1);
            shade.color = new Color(0,.02f,.05f,.8f);
            shade.raycastTarget = true;
            _dailyHelp = shade.rectTransform;
            var canvas = shade.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 30000;
            shade.gameObject.AddComponent<GraphicRaycaster>();
            var panel = DailyImage(_dailyHelp,"Dialog",.188f,.12f,.812f,.88f);
            panel.preserveAspect = false;
            Style.Frame(panel);
            panel.raycastTarget = true;
            _helpTitle = Label(panel.rectTransform,"Title",LobbyFont,38,Style.Gold,.05f,.83f,.95f,.96f);
            _helpBody = Label(panel.rectTransform,"Rules",LobbyFont,28,Cream,.065f,.21f,.935f,.81f,TextAnchor.MiddleLeft);
            _helpBody.lineSpacing = 1.18f;
            var close = LobbyArt.Action(panel.rectTransform,LobbyFont,.33f,.055f,.67f,.18f);
            close.name = "CloseHelp";
            close.onClick.AddListener(() => CloseDailyHelp());
            _helpClose = close.GetComponentInChildren<Text>();
            _dailyHelp.gameObject.SetActive(false);
        }

        private bool CloseDailyHelp()
        {
            if (_dailyHelp == null || !_dailyHelp.gameObject.activeSelf) return false;
            _dailyHelp.gameObject.SetActive(false);
            return true;
        }

        private void UpdateDailyPackBadge(int count)
        {
            if (_packCount == null)
            {
                _packCount = Style.Decoration(_dailyOpenPacksButton.transform,"PackCount",new Vector2(1,1),
                    new Vector2(-11,-3),new Vector2(46,36),null,Color.white);
                Style.Frame(_packCount);
                _packCount.color = new Color(.13f,.28f,.36f);
                _packCount.transform.Find("StartRim").gameObject.SetActive(false);
                Label(_packCount.rectTransform,"Number",LobbyFont,21,Cream,.08f,.06f,.92f,.94f);
            }
            _packCount.gameObject.SetActive(count>0);
            _packCount.GetComponentInChildren<Text>(true).text = count.ToString();
        }

        private void LayoutDailyHeader()
        {
            _dailyWidth = _dailyHeader.rect.width;
            var title = _dailyHeader.Find("SceneTitle").GetComponent<Text>();
            title.text = After333Localization.T("start.daily_dungeon");
            title.rectTransform.offsetMax = new Vector2(409,0);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            bool english = After333Localization.CurrentLanguage == GameLanguage.English;
            float width = Mathf.Clamp(_dailyWidth-997,398,544);
            if (_serverWalletPanelRect != null)
                _serverWalletPanelRect.sizeDelta = new Vector2(width,_serverWalletPanelRect.sizeDelta.y);
            _resetClock.rectTransform.offsetMin = new Vector2(english ? 427 : 378,0);
            _resetClock.rectTransform.offsetMax = new Vector2(Mathf.Clamp(_dailyWidth-width-400,531,730),0);
            if (_serverWalletText != null)
            {
                foreach (var value in _serverWalletText.GetComponentsInChildren<Text>(true))
                {
                    if (value == _serverWalletText) continue;
                    value.horizontalOverflow = HorizontalWrapMode.Wrap;
                    value.verticalOverflow = VerticalWrapMode.Truncate;
                    value.resizeTextForBestFit = true;
                    value.resizeTextMaxSize = value.fontSize;
                }
            }
        }

        private void RenderDailyRoom(int picks)
        {
            if (_hero == null) BuildDailyRoom();
            LayoutDailyHeader();
            foreach (var item in new Graphic[] { _recordText,_lastResultText,_heading,_mode,_dailyIcon,_glint })
                item.gameObject.SetActive(false);
            _emptyDeck.gameObject.SetActive(picks==0);
            _runtimeDeckPanelScrollRect.gameObject.SetActive(picks>0);
            _emptyTitle.text = DailyString("empty");
            _emptyDetail.text = DailyString("empty_detail");
            _rules[0].text = DailyString("free");
            _rules[1].text = DailyString("once");
            _rules[2].text = DailyString("tries");
            _helpTitle.text = DailyString("info_title");
            _helpBody.text = DailyString("rules");
            _helpClose.text = After333Localization.T("common.close");

            var status = DailyDeckExpired ? null : _dailyStatus;
            var kind = status?.RewardKind;
            SetDailyLighting(kind);
            var art = GameStartSceneController.GetDailyDungeonIconBaseName(kind);
            _hero.sprite = Resources.Load<Sprite>(GameStartSceneController.IconMenuResourcePrefix+art+"_Normal");
            _hero.enabled = kind != null && _hero.sprite != null;
            _dayName.text = status == null ? "" : DailyDungeonSessionState.DayName(status.DayOfWeek);
            _dungeon.text = status == null ? DailyString("status_loading") : DailyDungeonSessionState.DungeonName(kind);
            _dailyPay.sprite = DailySprite(kind);
            _dailyPay.enabled = _dailyPay.sprite != null;
            _perWin.text = status == null ? "" : DailyString("per_win")+"   +"+status.RewardAmount;
            var week = status?.Week?.Length == 7 ? status.Week : DefaultWeek;
            int day = Enum.TryParse<DayOfWeek>(status?.DayOfWeek,out var weekday) ? ((int)weekday+6)%7 : -1;
            string[] days = DailyString("week").Split(' ');
            for (int i=0;i<7;i++)
            {
                _days[i].text = i<days.Length ? days[i] : "";
                _days[i].color = i==day ? Style.Gold : MistText;
                _dayFrames[i].color = i==day ? new Color(.29f,.21f,.10f) : new Color(.025f,.07f,.1f,.42f);
                _dayFrames[i].transform.Find("StartRim").gameObject.SetActive(i==day);
                _weekIcons[i].sprite = DailySprite(i==day ? kind : week[i]);
                _weekIcons[i].color = i==day ? Color.white : new Color(.84f,.87f,.91f);
            }

            bool pending = status?.PendingAttempt != null;
            bool ready = DailyDraft?.IsReady == true;
            bool done = status != null && status.RemainingAttempts == 0 && !pending && !AwaitingDailyReceipt && !_checkingDay;
            bool build = !ready && !pending && !done;
            var history = status?.History;
            int left = Math.Max(0,status?.RemainingAttempts ?? 0);
            _challengeCount.text = status == null ? "" : DailyString("left")+"   "+left+"/"+status.AttemptLimit;
            for (int i=0;i<_gates.Length;i++)
            {
                string outcome = history != null && i<history.Length ? history[i].Outcome : null;
                bool used = status != null && i < status.AttemptLimit-left;
                _gates[i].sprite = OutcomeSprite(outcome) ?? _gateSprite;
                _gates[i].color = used && outcome == null ? new Color(.56f,.65f,.7f) : Color.white;
            }
            bool earned = left>0 && !build && history != null && history.Length>0;
            long total = 0;
            if (earned) foreach (var row in history) if (row.RewardKind == kind) total += row.Amount;
            _todayTotal.text = earned ? DailyString("earned")+"  +"+total : "";
            _todayIcon.enabled = earned;
            _todayIcon.sprite = _dailyPay.sprite;
            _dailyCheck.enabled = done || ready;
            _dailyReady.text = done ? After333Localization.T("start.daily_done") : ready ? DailyString("ready") : "";
            _tomorrow.text = done && day>=0 ? After333Localization.Tf("daily.tomorrow",
                DailyDungeonSessionState.DungeonName(week[(day+1)%7])) : "";
            // A battle admitted before midnight can finish after today's deck was cleared.
            if (build) Place(_dailyResultRow,.055f,.008f,.455f,.071f);
            else Place(_dailyResultRow,.545f,.253f,.945f,.305f);
            RenderDailyResult(history, pending);

            _dailyHome.gameObject.SetActive(done);
            _dailyHome.GetComponentInChildren<Text>(true).text = DailyString("home");
            _startPveBattleButton.gameObject.SetActive(build);
            _startPvpBattleButton.gameObject.SetActive(!done);
            Place((RectTransform)_startPveBattleButton.transform,.075f,.387f,.925f,.693f);
            Place((RectTransform)_startPvpBattleButton.transform,.075f,.057f,.925f,build?.368f:.402f);
            string buildText = picks == 0 ? DailyString("build_deck") : After333Localization.Tf("daily.continue_build",picks);
            string enterText = DailyString(_checkingDay || DailyDeckExpired ? "refreshing" : pending ? "resume" : "enter_now");
            RefreshBattleModeButton(_startPveBattleButton,buildText,buildText,_startPveBattleButtonLabel,build && !DailyLocked);
            RefreshBattleModeButton(_startPvpBattleButton,enterText,enterText,_startPvpBattleButtonLabel,
                !DailyLocked && (pending || ready && left>0));
            if (!string.IsNullOrEmpty(_dailyMessage) && (_retryStatus == null || !_retryStatus.gameObject.activeSelf))
                SetStatus(_dailyMessage);
        }

        private static Sprite OutcomeSprite(string result) => result switch
        {
            "win" => Icon(Mark.Win), "loss" => Icon(Mark.Loss), "draw" => Icon(Mark.Scale), _ => null
        };

        private static long DailyAward(AiChallengeAttemptResponse receipt) => receipt.DailyRewardKind switch
        {
            "gold" => receipt.RewardGold, "tickets" => receipt.RewardTickets, "stardust" => receipt.RewardStardust,
            "card_pack" => string.IsNullOrEmpty(receipt.RewardPackId) ? 0 : 1, _ => 0
        };

        private void RenderDailyResult(DailyOutcomeDto[] history,bool pending)
        {
            var receipt = _lastDailyReceipt;
            bool previous = !string.IsNullOrEmpty(receipt?.DungeonDay) && receipt.DungeonDay != _dailyStatus?.DungeonDay;
            bool waiting = AwaitingDailyReceipt && !pending;
            string result = null;
            long amount = 0;
            string kind = null;
            string note = null;
            if (receipt != null && receipt.Status != "completed")
            {
                note = DailyString("result_cancelled");
            }
            else if (receipt != null && previous)
            {
                kind = receipt.DailyRewardKind;
                amount = receipt.Won == true ? DailyAward(receipt) : 0;
                if (receipt.Won == true) result = "win";
                else if (receipt.IsDraw) result = "draw";
                else result = "loss";
            }
            if (waiting) note = DailyString("checking");
            _lastMark.sprite = OutcomeSprite(result);
            _lastMark.enabled = note == null && _lastMark.sprite != null;
            Place(_lastBattle.rectTransform, note != null ? .055f : .196f, 0f, note != null ? .945f : .62f, 1f);
            _lastBattle.text = note ?? (result == null ? "" : DailyString("previous")+"  "+Lobby(result));
            _lastAward.enabled = note == null && amount>0;
            _lastAward.sprite = DailySprite(kind);
            _lastAmount.text = _lastAward.enabled ? "+"+amount : "";
        }
    }
}
