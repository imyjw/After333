using System.Collections.Generic;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Draft;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Tutorial
{
    public sealed partial class IntroTutorialSceneController
    {
        public const int OverlayCanvasSortingOrder = 29500;
        public const int BoardSpotlightSortingOrder = 4800;
        public const int MulliganSpotlightSortingOrder = 6100;
        public const int ResourceSpotlightSortingOrder = 25500;

        private static readonly Color GoldColor = new Color(0.96f, 0.81f, 0.42f, 1f);
        private static readonly Color DialogueTextColor = new Color(0.97f, 0.98f, 1f, 1f);

        private Canvas _overlayCanvas;
        private RectTransform _safeRoot;
        private Image _practiceInputBlocker;
        private IntroTutorialSpotlightView _spotlightView;
        private IntroTutorialPointerView _pointerView;

        private Button _skipButton;
        private RectTransform _dialogueCluster;
        private RectTransform _dialoguePanel;
        private Image _guidePortrait;
        private Text _dialogueText;
        private Button _actionButton;
        private Text _actionButtonLabel;
        private Button _dialoguePanelTapButton;

        private readonly List<string> _pages = new List<string>(4);
        private readonly HashSet<IntroCue> _cuesReachedLastPage = new HashSet<IntroCue>();
        private int _pageIndex;
        private string _retainedMulliganInstruction = string.Empty;
        private IntroCue _lastPreparedCue = (IntroCue)(-1);
        private int _lastChosenSlot = -1;

        private void BuildIntroView()
        {
            // Spotlight dim + crisp pixel highlight canvas (dynamically layered below VFX/previews).
            var spotlightGo = new GameObject("IntroSpotlightCanvas", typeof(RectTransform));
            _spotlightView = spotlightGo.AddComponent<IntroTutorialSpotlightView>();
            _spotlightView.Initialize(transform, BoardSpotlightSortingOrder);

            // Overlay canvas for dialogue, pointer, Skip button, and Completion overlay.
            // Strictly below Settings (30000) and DeckCardPreviewOverlay (31000), above BattleOutcomeBannerView (26000).
            var overlayGo = new GameObject(
                "IntroTutorialCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            overlayGo.transform.SetParent(transform, false);
            _overlayCanvas = overlayGo.GetComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = OverlayCanvasSortingOrder;
            var scaler = overlayGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _safeRoot = CreateRect(overlayGo.transform, "SafeAreaRoot", Vector2.zero, Vector2.one);
            _safeRoot.gameObject.AddComponent<SafeAreaFitter>().Configure();

            // Selective raycast blocker sits behind Skip, Dialogue, and Completion.
            _practiceInputBlocker = CreateRect(_safeRoot, "IntroPracticeInputBlocker", Vector2.zero, Vector2.one)
                .gameObject.AddComponent<Image>();
            _practiceInputBlocker.color = Color.clear;
            _practiceInputBlocker.gameObject.AddComponent<TutorialPracticeInputBlocker>().AllowsPointer = AllowsIntroPointer;
            _practiceInputBlocker.gameObject.SetActive(false);

            // Pixel white-gloved finger pointer (raycastTarget = false).
            var pointerGo = new GameObject("IntroPointerLayer", typeof(RectTransform));
            _pointerView = pointerGo.AddComponent<IntroTutorialPointerView>();
            _pointerView.Initialize(_safeRoot);

            // Permanent top-right Skip button, cleanly left of GlobalSettingsMenuController GearButton (-24..-110).
            _skipButton = CreateButton(_safeRoot, "IntroSkipButton", "스킵", SkipTutorial, 24);
            var skipRect = (RectTransform)_skipButton.transform;
            skipRect.anchorMin = skipRect.anchorMax = new Vector2(1f, 1f);
            skipRect.pivot = new Vector2(1f, 1f);
            skipRect.anchoredPosition = new Vector2(-126f, -24f);
            skipRect.sizeDelta = new Vector2(124f, 56f);

            // Compact 개방 방주 + 1-2 line dialogue cluster (auto-positioned clear of active targets).
            _dialogueCluster = CreateRect(_safeRoot, "IntroDialogueCluster", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _dialogueCluster.sizeDelta = new Vector2(880f, 174f);
            Hand.PreserveExpandedHand.Attach(_dialogueCluster.gameObject);

            var portraitBox = CreateRect(_dialogueCluster, "GuidePortraitBox", new Vector2(0f, 0f), new Vector2(0.185f, 1.08f));
            portraitBox.offsetMin = new Vector2(-4f, -6f);
            portraitBox.offsetMax = new Vector2(2f, 4f);
            _guidePortrait = portraitBox.gameObject.AddComponent<Image>();
            _guidePortrait.preserveAspect = true;
            _guidePortrait.raycastTarget = false;
            var validFrames = EnsureValidGuideIdleFrames();
            if (validFrames.Length > 0) _guidePortrait.sprite = validFrames[0];

            _dialoguePanel = CreateRect(_dialogueCluster, "IntroDialoguePanel", new Vector2(0.185f, 0f), new Vector2(1f, 1f));
            NoticeTheme.Panel(_dialoguePanel.gameObject.AddComponent<Image>(), false);
            Hand.PreserveExpandedHand.Attach(_dialoguePanel.gameObject);

            _dialoguePanelTapButton = _dialoguePanel.gameObject.AddComponent<Button>();
            _dialoguePanelTapButton.transition = Selectable.Transition.None;
            _dialoguePanelTapButton.onClick.AddListener(OnDialoguePanelTapped);

            var speaker = CreateLabel(_dialoguePanel, "Speaker", "개방 방주", 22, GoldColor, TextAnchor.MiddleLeft);
            PlaceRect(speaker.rectTransform, new Vector2(0f, 0.72f), new Vector2(0.65f, 1f));
            speaker.rectTransform.offsetMin = new Vector2(20f, 0f);
            speaker.rectTransform.offsetMax = new Vector2(-8f, -2f);

            _dialogueText = CreateLabel(_dialoguePanel, "DialogueText", string.Empty, 25, DialogueTextColor, TextAnchor.MiddleLeft);
            PlaceRect(_dialogueText.rectTransform, new Vector2(0f, 0.06f), new Vector2(0.80f, 0.74f));
            _dialogueText.rectTransform.offsetMin = new Vector2(20f, 6f);
            _dialogueText.rectTransform.offsetMax = new Vector2(-10f, -2f);
            _dialogueText.resizeTextForBestFit = true;
            _dialogueText.resizeTextMinSize = 16;
            _dialogueText.resizeTextMaxSize = 25;

            _actionButton = CreateButton(_dialoguePanel, "IntroActionButton", "다음", OnActionButtonClicked, 24);
            PlaceRect((RectTransform)_actionButton.transform, new Vector2(0.815f, 0.16f), new Vector2(0.975f, 0.68f));
            _actionButtonLabel = _actionButton.GetComponentInChildren<Text>();
            if (_actionButtonLabel != null)
            {
                _actionButtonLabel.resizeTextForBestFit = true;
                _actionButtonLabel.resizeTextMinSize = 16;
                _actionButtonLabel.resizeTextMaxSize = 24;
            }
        }

        private void PrepareDialoguePagesForStep(IntroTutorialStep step)
        {
            if (step.Cue == _lastPreparedCue && _pages.Count > 0)
            {
                return;
            }

            _lastPreparedCue = step.Cue;
            _pages.Clear();
            _pageIndex = 0;

            if (!string.IsNullOrWhiteSpace(step.Dialogue))
            {
                var split = IntroDialoguePaginator.Split(step.Dialogue);
                for (var i = 0; i < split.Count; i++) _pages.Add(split[i]);

                if (step.Cue == IntroCue.Mulligan && _pages.Count > 0)
                {
                    _retainedMulliganInstruction = _pages[_pages.Count - 1];
                }
            }
            else if (step.Cue == IntroCue.ConfirmMulligan && !string.IsNullOrWhiteSpace(_retainedMulliganInstruction))
            {
                // 07 keeps 06's instruction without adding new dialogue.
                _pages.Add(_retainedMulliganInstruction);
            }
            // Note: 22 LastHit intentionally has empty dialogue and clears the stale "20 남았네" box.

            if (_pages.Count > 1 && _cuesReachedLastPage.Contains(step.Cue))
            {
                // Returning after a selection cancel (e.g. ConfirmMulligan -> Mulligan) skips re-reading page 1.
                _pageIndex = _pages.Count - 1;
            }
            else if (_pages.Count <= 1)
            {
                _cuesReachedLastPage.Add(step.Cue);
            }
        }

        private void RefreshDialogueUi()
        {
            if (_dialogueCluster == null || _session == null) return;

            var hideAll = _completionShown || !_session.IsActive || _isAnimatingDeckFill || _isWaitingForVictoryBanner;
            var hasText = !hideAll && _pages.Count > 0 && _pageIndex >= 0 && _pageIndex < _pages.Count;

            // Hide dialogue during enemy automatic animation beats unless Assist explicitly speaks.
            if (!hideAll && _session.IsActive && _session.Current.Input == IntroInput.Automatic &&
                string.IsNullOrWhiteSpace(_session.Current.Dialogue))
            {
                hasText = false;
            }

            _dialogueCluster.gameObject.SetActive(hasText);
            if (_skipButton != null) _skipButton.gameObject.SetActive(!_completionShown);

            if (hasText)
            {
                _dialogueText.text = _pages[_pageIndex];

                var isIntermediatePage = _pageIndex < _pages.Count - 1;
                var input = _session.Current.Input;
                var expectsButton = input == IntroInput.Next || input == IntroInput.Continue || input == IntroInput.Finish;
                var showButton = isIntermediatePage || expectsButton;

                _actionButton.gameObject.SetActive(showButton);
                _actionButton.interactable = showButton && CanAdvanceOrAct;
                if (_actionButtonLabel != null)
                {
                    _actionButtonLabel.text = !isIntermediatePage && input == IntroInput.Continue ? "계속" : "다음";
                }

                // Expand dialogue text across full width when [다음] is hidden during practice.
                PlaceRect(
                    _dialogueText.rectTransform,
                    new Vector2(0f, 0.06f),
                    new Vector2(showButton ? 0.80f : 0.975f, 0.74f));
                _dialogueText.rectTransform.offsetMin = new Vector2(20f, 6f);
                _dialogueText.rectTransform.offsetMax = new Vector2(-10f, -2f);

                if (_dialoguePanelTapButton != null)
                {
                    _dialoguePanelTapButton.interactable = showButton && CanAdvanceOrAct;
                }
            }

            RefreshPracticeInputBlocker();
            SyncSceneInteractability();
        }

        private void OnDialoguePanelTapped()
        {
            if (_actionButton != null && _actionButton.gameObject.activeSelf && _actionButton.interactable)
            {
                OnActionButtonClicked();
            }
        }

        private void OnActionButtonClicked()
        {
            if (!CanAdvanceOrAct) return;
            _pointerView?.NotifyInteractionStarted();

            if (_pageIndex < _pages.Count - 1)
            {
                _pageIndex++;
                if (_pageIndex >= _pages.Count - 1 && _session != null && _session.IsActive)
                {
                    _cuesReachedLastPage.Add(_session.Cue);
                }
                RefreshDialogueUi();
                ConfigureStepGuidance();
                return;
            }

            var capturedCue = _session.Cue;
            var input = _session.Current.Input;

            if (capturedCue == IntroCue.CompleteDeck)
            {
                StartDeckAutoComplete();
                return;
            }

            if (input == IntroInput.Next || input == IntroInput.Finish)
            {
                if (_session.TryProceed(capturedCue))
                {
                    PresentCurrentStep();
                }
            }
        }

        private bool IsMulliganOpeningDealActive()
        {
            if (_practiceBattle == null || _practiceBattle.CurrentBattleState?.Phase != PhaseType.Mulligan)
                return false;
            var confirmRect = _practiceBattle.TutorialScreen?.TutorialMulligan?.TutorialConfirmRect;
            if (confirmRect == null || !confirmRect.gameObject.activeInHierarchy) return true;
            var btn = confirmRect.GetComponent<Button>();
            return btn != null && !btn.interactable;
        }

        private void TickIntroPointer()
        {
            if (_pointerView == null) return;
            var hidePointer =
                _completionShown ||
                !CanPractice ||
                IsAnyCardPreviewOpen() ||
                IsMulliganOpeningDealActive() ||
                (_practiceBattle != null && (_practiceBattle.IsBusy ||
                    (_practiceBattle.IsMulliganPresentationActive && _practiceBattle.CurrentBattleState?.Phase != PhaseType.Mulligan)));
            _pointerView.SetTemporarilyHidden(hidePointer);
            _pointerView.Tick(Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f));
        }

        private static bool IsAnyCardPreviewOpen()
        {
            return DeckCardPreviewOverlay.IsAnyVisible || TileTextView.VisibleCardPreviewArtwork != null;
        }

        private void RefreshPracticeInputBlocker()
        {
            if (_practiceInputBlocker == null) return;

            if (_completionShown || _exiting)
            {
                _practiceInputBlocker.gameObject.SetActive(false);
                return;
            }

            // During animations, deck auto-fill, Assist, Victory wait, or intermediate reading pages,
            // block all background clicks cleanly (Skip & DialoguePanel sit above the blocker).
            if (!CanPractice)
            {
                _practiceInputBlocker.gameObject.SetActive(true);
                return;
            }

            var input = _session.Current.Input;
            var isButtonOnly = input == IntroInput.Next || input == IntroInput.Continue || input == IntroInput.Finish || input == IntroInput.Automatic;
            if (isButtonOnly)
            {
                _practiceInputBlocker.gameObject.SetActive(true);
                return;
            }

            // Deck building picks allow native long-press card previews on offers and deck list;
            // DraftOverlayPresenter already disables reroll & hides back button in intro mode.
            if (_session.Cue == IntroCue.Legendary || _session.Cue == IntroCue.SecondPick)
            {
                _practiceInputBlocker.gameObject.SetActive(false);
                return;
            }

            // For StartRun, StartBattle, Mulligan, and Battle commands, gate raycasts selectively.
            _practiceInputBlocker.gameObject.SetActive(true);
        }

        private void RefreshIntroLayouts()
        {
            if (!_initialized || _exiting || _safeRoot == null) return;

            var previewOpen = IsAnyCardPreviewOpen();
            var animating =
                _completionShown ||
                _isAnimatingDeckFill ||
                _isWaitingForVictoryBanner ||
                IsMulliganOpeningDealActive() ||
                (_practiceBattle != null && (_practiceBattle.IsIntroResolving || _practiceBattle.IsBusy ||
                    (_practiceBattle.IsMulliganPresentationActive && _practiceBattle.CurrentBattleState?.Phase != PhaseType.Mulligan)));

            RefreshSkipButtonPlacement();

            // Keep tile long-press previews (order 5000), Spell VFX (4900), and Damage Popups (4975)
            // completely unobstructed whenever active.
            _spotlightView?.RefreshLayout(temporarilyHidden: previewOpen || animating);
            _pointerView?.RefreshPositionOnly();

            // If a tile card preview is open on Battle (sorting order 5000 < overlay 29500),
            // hide dialogue cluster temporarily so the player can read the preview cleanly.
            if (_dialogueCluster != null && _dialogueCluster.gameObject.activeSelf && TileTextView.VisibleCardPreviewArtwork != null)
            {
                _dialogueCluster.localScale = Vector3.zero;
            }
            else if (_dialogueCluster != null)
            {
                _dialogueCluster.localScale = Vector3.one;
                RefreshIntroDialogueAutoPlacement();
            }
        }

        private void RefreshIntroDialogueAutoPlacement()
        {
            if (_dialogueCluster == null || !_dialogueCluster.gameObject.activeSelf || _safeRoot == null) return;
            var safe = _safeRoot.rect;
            if (safe.width <= 10f || safe.height <= 10f) return;

            // Responsive compact cluster dimensions for 4:3, 16:9, 18:9, 19.5:9, 20:9.
            var aspect = safe.width / Mathf.Max(1f, safe.height);
            var cue = _session != null ? _session.Cue : IntroCue.Welcome;
            var isCompactHeader = cue == IntroCue.StartBattle;
            var isMulliganCorner = cue == IntroCue.Mulligan || cue == IntroCue.ConfirmMulligan;
            var isBattleMain = !isMulliganCorner && _practiceBattle != null &&
                               cue != IntroCue.Victory && cue != IntroCue.Gift;
            var clusterW = isMulliganCorner
                ? Mathf.Clamp(safe.width * 0.36f, 520f, 680f)
                : isBattleMain
                    ? Mathf.Clamp(safe.width * (aspect < 1.5f ? 0.50f : 0.40f), 580f, 760f)
                    : Mathf.Clamp(safe.width * (aspect < 1.5f ? 0.56f : 0.45f), 620f, 860f);
            var clusterH = isCompactHeader
                ? Mathf.Clamp(safe.height * 0.132f, 128f, 144f)
                : isBattleMain
                    ? Mathf.Clamp(safe.height * 0.138f, 134f, 152f)
                    : Mathf.Clamp(safe.height * 0.155f, 144f, 174f);
            _dialogueCluster.sizeDelta = new Vector2(clusterW, clusterH);

            var avoidRects = BuildAvoidRectsInSafeSpace();
            var candidates = BuildDialogueCandidateCenters(safe, clusterW, clusterH);

            var bestIndex = 0;
            var bestScore = float.PositiveInfinity;
            var minX = safe.xMin + clusterW * 0.5f + 16f;
            var maxX = safe.xMax - clusterW * 0.5f - 16f;
            var minY = safe.yMin + clusterH * 0.5f + 14f;
            var maxY = safe.yMax - clusterH * 0.5f - 14f;

            for (var i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                c.x = Mathf.Clamp(c.x, minX, Mathf.Max(minX, maxX));
                c.y = Mathf.Clamp(c.y, minY, Mathf.Max(minY, maxY));

                var candidateRect = new Rect(c.x - clusterW * 0.5f, c.y - clusterH * 0.5f, clusterW, clusterH);
                var overlap = 0f;
                for (var a = 0; a < avoidRects.Count; a++)
                {
                    overlap += ComputeOverlapArea(candidateRect, avoidRects[a]);
                }

                // Small preference bias keeps slot order stable when multiple slots have zero overlap.
                var score = overlap + i * 25f + (i == _lastChosenSlot ? -15f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            _lastChosenSlot = bestIndex;
            var chosen = candidates[bestIndex];
            chosen.x = Mathf.Clamp(chosen.x, minX, Mathf.Max(minX, maxX));
            chosen.y = Mathf.Clamp(chosen.y, minY, Mathf.Max(minY, maxY));
            _dialogueCluster.anchorMin = _dialogueCluster.anchorMax = _safeRoot.pivot;
            _dialogueCluster.anchoredPosition = chosen;
        }

        private List<Rect> BuildAvoidRectsInSafeSpace()
        {
            var list = new List<Rect>(12);

            // Avoid top-right Skip + Settings Gear zone.
            var safe = _safeRoot.rect;
            list.Add(Rect.MinMaxRect(safe.xMax - 270f, safe.yMax - 116f, safe.xMax, safe.yMax));

            // Avoid all active spotlight targets.
            if (_spotlightView != null)
            {
                var count = _spotlightView.ResolvedTargetRects.Count;
                for (var i = 0; i < count; i++)
                {
                    if (_spotlightView.TryGetTargetRectIn(_safeRoot, i, out var r))
                    {
                        list.Add(ExpandRect(r, 12f));
                    }
                }
            }

            // Avoid scene-specific critical elements.
            if (_practiceDraft != null && _session != null &&
                (_session.Cue == IntroCue.Legendary || _session.Cue == IntroCue.SecondPick || _session.Cue == IntroCue.CompleteDeck))
            {
                if (_practiceDraft.TutorialDeckPanelRect != null && _practiceDraft.TutorialDeckPanelRect.gameObject.activeInHierarchy)
                    AddRectInSafeSpace(list, _practiceDraft.TutorialDeckPanelRect, null, 10f);
                for (var i = 0; i < _practiceDraft.TutorialOfferRects.Count; i++)
                {
                    var art = _practiceDraft.GetTutorialOfferArtwork(i);
                    var rect = art != null ? art.rectTransform : _practiceDraft.TutorialOfferRects[i];
                    if (rect != null && rect.gameObject.activeInHierarchy)
                        AddRectInSafeSpace(list, rect, art, 10f);
                }
            }

            if (_practiceBattle != null && _practiceBattle.TutorialScreen != null)
            {
                var screen = _practiceBattle.TutorialScreen;
                var state = _practiceBattle.CurrentBattleState;
                if (state != null && state.Phase == PhaseType.Mulligan && screen.TutorialMulligan != null)
                {
                    if (screen.TutorialMulligan.TutorialConfirmRect != null)
                        AddRectInSafeSpace(list, screen.TutorialMulligan.TutorialConfirmRect, null, 14f);
                    for (var i = 0; i < 5; i++)
                    {
                        var art = screen.TutorialMulligan.TutorialCardArtwork(i);
                        if (art != null && art.gameObject.activeInHierarchy)
                            AddRectInSafeSpace(list, art.rectTransform, art, 10f);
                    }
                }
                else if (_session != null && _session.Cue != IntroCue.Victory && _session.Cue != IntroCue.Gift)
                {
                    // On battle screen, keep EndTurn, top CombatLog, Turn badge, and both 5x2 boards clear.
                    if (screen.TutorialEndTurnRect != null && screen.TutorialEndTurnRect.gameObject.activeInHierarchy)
                        AddRectInSafeSpace(list, screen.TutorialEndTurnRect, null, 10f);
                    var combatLog = FindInScene<CombatLogTextView>(_practiceScene);
                    if (combatLog != null && combatLog.gameObject.activeInHierarchy && !combatLog.IsLogHidden)
                    {
                        var logRect = combatLog.GetComponent<RectTransform>();
                        if (logRect != null) AddRectInSafeSpace(list, logRect, null, 8f);
                    }
                    // Top-right TURN badge band (x = 0.74..1.0, y = 0.91..1.0)
                    list.Add(Rect.MinMaxRect(safe.xMin + safe.width * 0.74f, safe.yMax - 92f, safe.xMax, safe.yMax));
                    var boardRectPlayer = ComputeBoardUnionRect(PlayerId.Player);
                    var boardRectAi = ComputeBoardUnionRect(PlayerId.AI);
                    if (boardRectPlayer.HasValue) list.Add(ExpandRect(boardRectPlayer.Value, 8f));
                    if (boardRectAi.HasValue) list.Add(ExpandRect(boardRectAi.Value, 8f));
                }
            }

            return list;
        }

        private List<Vector2> BuildDialogueCandidateCenters(Rect safe, float w, float h)
        {
            var list = new List<Vector2>(6);
            var cue = _session != null ? _session.Cue : IntroCue.Welcome;

            if (cue == IntroCue.Victory || cue == IntroCue.Gift)
            {
                // Cleanly below the Victory banner crest.
                list.Add(new Vector2(safe.center.x, safe.yMin + h * 0.5f + 26f));
                return list;
            }

            if (cue == IntroCue.Legendary || cue == IntroCue.SecondPick || cue == IntroCue.CompleteDeck)
            {
                // Bottom-left below the 3 offered cards and left of DeckPanel.
                list.Add(new Vector2(safe.xMin + safe.width * 0.37f, safe.yMin + h * 0.5f + 16f));
                list.Add(new Vector2(safe.xMin + safe.width * 0.37f, safe.yMax - h * 0.5f - 24f));
                return list;
            }

            if (cue == IntroCue.Welcome || cue == IntroCue.StartRun)
            {
                // Top-center / upper-left clear of central 33OR3 logo & Start button.
                list.Add(new Vector2(safe.xMin + safe.width * 0.42f, safe.yMax - h * 0.5f - 24f));
                list.Add(new Vector2(safe.xMin + safe.width * 0.36f, safe.yMin + h * 0.5f + 24f));
                return list;
            }

            if (cue == IntroCue.StartBattle)
            {
                // Clean top header strip above both Deck & Run Record panels on Draft_VSlice.
                list.Add(new Vector2(safe.xMin + safe.width * 0.44f, safe.yMax - h * 0.5f - 10f));
                list.Add(new Vector2(safe.xMin + safe.width * 0.36f, safe.yMin + h * 0.5f + 16f));
                return list;
            }

            if (cue == IntroCue.Mulligan || cue == IntroCue.ConfirmMulligan)
            {
                // Bottom-right open corner clear of Resources, Opening Hand title, all 5 cards, and centered Confirm button!
                list.Add(new Vector2(safe.xMax - w * 0.5f - 22f, safe.yMin + h * 0.5f + 18f));
                list.Add(new Vector2(safe.xMax - w * 0.5f - 22f, safe.yMax - h * 0.5f - 96f));
                return list;
            }

            // Battle main combat: sit in the clean dark-stone gap right of CombatLog,
            // below the top Turn badge, and cleanly above both 5x2 boards across 4:3 / 16:9 / 20:9.
            var belowTopHudY = safe.yMax - h * 0.5f - 88f;
            list.Add(new Vector2(safe.xMin + safe.width * 0.68f, belowTopHudY));
            list.Add(new Vector2(safe.xMin + safe.width * 0.58f, belowTopHudY));
            list.Add(new Vector2(safe.xMin + safe.width * 0.34f, belowTopHudY));
            list.Add(new Vector2(safe.center.x, safe.yMin + h * 0.5f + 20f));
            list.Add(new Vector2(safe.xMin + safe.width * 0.34f, safe.yMin + h * 0.5f + 20f));
            return list;
        }

        private void RefreshSkipButtonPlacement()
        {
            if (_skipButton == null) return;
            var rect = (RectTransform)_skipButton.transform;
            var isStartScene = _session != null && (_session.Cue == IntroCue.Welcome || _session.Cue == IntroCue.StartRun);
            var isBattleScene = _practiceBattle != null && string.Equals(PracticeSceneName, "Battle_VSlice", System.StringComparison.Ordinal);
            // On GameStart_VSlice, sit cleanly below GearButton to clear GiftInbox + Wallet.
            // On Battle_VSlice, sit cleanly below the top-right TURN badge (left of OpponentDeck).
            // On DeckBuilding & Draft, sit cleanly to the left of GearButton.
            rect.anchoredPosition = isStartScene
                ? new Vector2(-24f, -124f)
                : isBattleScene
                    ? new Vector2(-132f, -72f)
                    : new Vector2(-126f, -24f);
        }

        private void AddRectInSafeSpace(List<Rect> list, RectTransform target, Image artwork, float pad)
        {
            if (TryGetSafeSpaceRect(target, artwork, out var rect))
            {
                list.Add(ExpandRect(rect, pad));
            }
        }

        private bool TryGetSafeSpaceRect(RectTransform target, Image artwork, out Rect result)
        {
            result = default;
            if (_safeRoot == null || target == null || !target.gameObject.activeInHierarchy) return false;
            var local = artwork != null
                ? Hand.HandCardStatOverlayLayout.CalculateRenderedSpriteRect(artwork)
                : target.rect;
            if (local.width <= 1f || local.height <= 1f) return false;

            var srcCam = EventCameraFor(target);
            var dstCam = EventCameraFor(_safeRoot);
            var bl = ScreenToSafe(target, local.min, srcCam, dstCam);
            var br = ScreenToSafe(target, new Vector2(local.xMax, local.yMin), srcCam, dstCam);
            var tl = ScreenToSafe(target, new Vector2(local.xMin, local.yMax), srcCam, dstCam);
            var tr = ScreenToSafe(target, local.max, srcCam, dstCam);
            var min = Vector2.Min(Vector2.Min(bl, br), Vector2.Min(tl, tr));
            var max = Vector2.Max(Vector2.Max(bl, br), Vector2.Max(tl, tr));
            result = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return result.width > 1f && result.height > 1f;
        }

        private Vector2 ScreenToSafe(RectTransform source, Vector2 localPt, Camera srcCam, Camera dstCam)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(srcCam, source.TransformPoint(localPt));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_safeRoot, screen, dstCam, out var pt);
            return pt;
        }

        private static Camera EventCameraFor(RectTransform target)
        {
            var canvas = target != null ? target.GetComponentInParent<Canvas>() : null;
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        }

        private static Rect ExpandRect(Rect r, float pad) =>
            Rect.MinMaxRect(r.xMin - pad, r.yMin - pad, r.xMax + pad, r.yMax + pad);

        private static float ComputeOverlapArea(Rect a, Rect b)
        {
            var x0 = Mathf.Max(a.xMin, b.xMin);
            var x1 = Mathf.Min(a.xMax, b.xMax);
            var y0 = Mathf.Max(a.yMin, b.yMin);
            var y1 = Mathf.Min(a.yMax, b.yMax);
            return x1 > x0 && y1 > y0 ? (x1 - x0) * (y1 - y0) : 0f;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            PlaceRect(rect, min, max);
            return rect;
        }

        private static void PlaceRect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Text CreateLabel(Transform parent, string name, string content, int size, Color color, TextAnchor anchor)
        {
            var label = CreateRect(parent, name, Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
            NoticeTheme.Text(label, size);
            if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = content;
            label.color = color;
            label.alignment = anchor;
            label.raycastTarget = false;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        private static Button CreateButton(Transform parent, string name, string text, UnityEngine.Events.UnityAction onClick, int fontSize)
        {
            var rect = CreateRect(parent, name, Vector2.zero, Vector2.one);
            rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            var label = CreateLabel(rect, "Label", text, fontSize, Color.white, TextAnchor.MiddleCenter);
            label.rectTransform.offsetMin = new Vector2(8f, 2f);
            label.rectTransform.offsetMax = new Vector2(-8f, -2f);
            NoticeTheme.Button(button);
            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }
    }
}
