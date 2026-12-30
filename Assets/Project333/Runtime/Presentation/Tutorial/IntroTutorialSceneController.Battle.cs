using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.HUD;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Tutorial
{
    public sealed partial class IntroTutorialSceneController
    {
        private readonly List<IntroSpotlightTargetSpec> _targetSpecs = new List<IntroSpotlightTargetSpec>(6);
        private readonly List<RectTransform> _extraAllowedInputRects = new List<RectTransform>(4);
        private readonly List<Image> _assistParticles = new List<Image>(18);

        private Coroutine _assistRoutine;
        private Coroutine _victoryWaitRoutine;
        private bool _isPlayingAssist;
        private bool _isWaitingForVictoryBanner;
        private bool _lastBattleBusy;
        private IntroCue _comparisonCue;
        private float _nextComparisonAt;
        private int _comparisonPhase;
        private const float ComparisonInterval = 0.85f;
        private bool _lastBattleMulliganActive;
        private TileTextView _assistTargetTile;

        public bool IsPlayingAssist => _isPlayingAssist;
        public bool IsWaitingForVictoryBanner => _isWaitingForVictoryBanner;

        private void OnIntroBattleChanged()
        {
            if (!_initialized || _exiting) return;
            PresentCurrentStep();
        }

        private void RefreshIntroBattleDynamicState()
        {
            if (_practiceBattle == null || _session == null || !_session.IsActive) return;

            var busy = _practiceBattle.IsIntroResolving || _practiceBattle.IsBusy;
            // Show each side in dialogue order, then leave both visible without blocking Next.
            if (!busy && _pageIndex == 0 && _comparisonCue == _session.Cue &&
                (_comparisonCue == IntroCue.Boards || _comparisonCue == IntroCue.Resources) &&
                _comparisonPhase < 2 && Time.unscaledTime >= _nextComparisonAt)
            {
                _comparisonPhase++;
                _nextComparisonAt = Time.unscaledTime + ComparisonInterval;
                ConfigureStepGuidance();
            }

            var mulliganActive = _practiceBattle.IsMulliganPresentationActive;
            if (busy != _lastBattleBusy || mulliganActive != _lastBattleMulliganActive)
            {
                _lastBattleBusy = busy;
                _lastBattleMulliganActive = mulliganActive;
                RefreshDialogueUi();
                ConfigureStepGuidance();
            }

            // On 16 AttackGoblin and 22 FinishFight/LastHit, keep pointer updated if player cancels selection.
            if (!busy && !_isPlayingAssist && !_isWaitingForVictoryBanner &&
                _session.Cue == IntroCue.WaitForVictory && _victoryWaitRoutine == null)
            {
                TriggerAutomaticStepIfNeeded();
            }
        }

        private void TriggerAutomaticStepIfNeeded()
        {
            if (!_initialized || _exiting || _session == null || !_session.IsActive || !IsPracticeSceneReady)
                return;

            if (_session.Cue == IntroCue.Assist && !_isPlayingAssist && _assistRoutine == null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    _assistRoutine = StartCoroutine(PlayArkAssistRoutine());
                }
                return;
            }

            if (_session.Cue == IntroCue.WaitForVictory && !_isWaitingForVictoryBanner && _victoryWaitRoutine == null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    _victoryWaitRoutine = StartCoroutine(WaitForVictoryBannerRoutine());
                }
            }
        }

        private void ConfigureStepGuidance()
        {
            _targetSpecs.Clear();
            _extraAllowedInputRects.Clear();

            if (!_initialized || _exiting || _completionShown || _session == null || !_session.IsActive ||
                !IsPracticeSceneReady || _isAnimatingDeckFill || _isWaitingForVictoryBanner)
            {
                _spotlightView?.Clear();
                _pointerView?.HideImmediate();
                return;
            }

            if (_practiceBattle != null && (_practiceBattle.IsIntroResolving || _practiceBattle.IsBusy))
            {
                _spotlightView?.Clear();
                _pointerView?.HideImmediate();
                return;
            }

            var cue = _session.Cue;
            if (_comparisonCue != cue)
            {
                _comparisonCue = cue;
                _comparisonPhase = 0;
                _nextComparisonAt = Time.unscaledTime + ComparisonInterval;
            }
            var onLastPage = IsOnLastDialoguePage;

            // Default sorting order sits cleanly below Spell VFX (4900), Value Popups (4975), Tile Preview (5000).
            var spotlightOrder = BoardSpotlightSortingOrder;
            if (cue == IntroCue.Mulligan || cue == IntroCue.ConfirmMulligan)
                spotlightOrder = MulliganSpotlightSortingOrder;
            else if (cue == IntroCue.Resources || cue == IntroCue.Income || cue == IntroCue.Payment)
                spotlightOrder = ResourceSpotlightSortingOrder;
            _spotlightView?.SetSortingOrder(spotlightOrder);

            switch (cue)
            {
                case IntroCue.Welcome:
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: false);
                    _pointerView?.HideImmediate();
                    return;

                case IntroCue.StartRun:
                    if (_practiceStart != null && _practiceStart.TutorialStartButtonRect != null)
                    {
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(_practiceStart.TutorialStartButtonRect, null, 10f));
                        _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, _practiceStart.TutorialStartButtonRect);
                    }
                    return;

                case IntroCue.Legendary:
                case IntroCue.SecondPick:
                    if (_practiceDraft != null)
                    {
                        for (var i = 0; i < _practiceDraft.TutorialOfferRects.Count; i++)
                        {
                            var art = _practiceDraft.GetTutorialOfferArtwork(i);
                            var rect = art != null ? art.rectTransform : _practiceDraft.TutorialOfferRects[i];
                            _targetSpecs.Add(new IntroSpotlightTargetSpec(rect, art, 8f));
                        }
                        _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                        var midArt = _practiceDraft.GetTutorialOfferArtwork(1);
                        var midRect = midArt != null ? midArt.rectTransform
                            : (_practiceDraft.TutorialOfferRects.Count > 1 ? _practiceDraft.TutorialOfferRects[1] : null);
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, midRect, midArt);
                    }
                    return;

                case IntroCue.CompleteDeck:
                    if (_practiceDraft != null && _practiceDraft.TutorialDeckPanelRect != null)
                    {
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(_practiceDraft.TutorialDeckPanelRect, null, 8f));
                        _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    }
                    _pointerView?.HideImmediate();
                    return;

                case IntroCue.StartBattle:
                    if (_practiceLobby != null && _practiceLobby.TutorialBattleButtonRect != null)
                    {
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(_practiceLobby.TutorialBattleButtonRect, null, 10f));
                        _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, _practiceLobby.TutorialBattleButtonRect);
                    }
                    return;

                default:
                    ConfigureBattleStepGuidance(cue, onLastPage);
                    return;
            }
        }

        private void ConfigureBattleStepGuidance(IntroCue cue, bool onLastPage)
        {
            if (_practiceBattle == null || _practiceBattle.TutorialScreen == null)
            {
                _spotlightView?.Clear();
                _pointerView?.HideImmediate();
                return;
            }

            var screen = _practiceBattle.TutorialScreen;
            var resources = FindInScene<ResourceBarTextView>(_practiceScene);

            switch (cue)
            {
                case IntroCue.Mulligan:
                {
                    var goblinIndex = FindOpeningHandIndex("Goblin");
                    var goblinArt = screen.TutorialMulligan?.TutorialCardArtwork(goblinIndex);
                    if (goblinArt != null)
                    {
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(goblinArt.rectTransform, goblinArt, 10f));
                        _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, goblinArt.rectTransform, goblinArt);
                    }
                    return;
                }

                case IntroCue.ConfirmMulligan:
                {
                    var confirmRect = screen.TutorialMulligan?.TutorialConfirmRect;
                    var goblinIndex = FindOpeningHandIndex("Goblin");
                    var goblinArt = screen.TutorialMulligan?.TutorialCardArtwork(goblinIndex);
                    if (confirmRect != null)
                    {
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(confirmRect, null, 10f));
                        _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, confirmRect);
                    }
                    // Keep Goblin clickable so player can cancel selection and return to 06 cleanly.
                    if (goblinArt != null) _extraAllowedInputRects.Add(goblinArt.rectTransform);
                    return;
                }

                case IntroCue.Goal:
                {
                    var myMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.Player);
                    var enemyMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.AI);
                    if (myMaster != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(myMaster, null, 10f));
                    if (enemyMaster != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(enemyMaster, null, 10f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    _pointerView?.SetGuidance(IntroPointerMode.Point, enemyMaster, null, null, null);
                    return;
                }

                case IntroCue.Boards:
                {
                    var playerBoardRect = ComputeBoardUnionRect(PlayerId.Player);
                    var aiBoardRect = ComputeBoardUnionRect(PlayerId.AI);
                    if ((_pageIndex > 0 || _comparisonPhase != 1) && playerBoardRect.HasValue)
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(playerBoardRect.Value, 10f));
                    if (_pageIndex == 0 && _comparisonPhase > 0 && aiBoardRect.HasValue)
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(aiBoardRect.Value, 10f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    _pointerView?.HideImmediate();
                    return;
                }

                case IntroCue.Resources:
                {
                    var pointToOpponent = _pageIndex == 0 && _comparisonPhase == 1;
                    if (!pointToOpponent && resources?.TutorialPlayerResourcesRect != null)
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(resources.TutorialPlayerResourcesRect, null, 10f));
                    if (_pageIndex == 0 && _comparisonPhase > 0 && resources?.TutorialOpponentResourcesRect != null)
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(resources.TutorialOpponentResourcesRect, null, 10f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    _pointerView?.SetGuidance(IntroPointerMode.Point,
                        pointToOpponent ? resources?.TutorialOpponentResourcesRect : resources?.TutorialPlayerResourcesRect);
                    return;
                }

                case IntroCue.SelectWeaver:
                {
                    EnsureHandExpanded();
                    var weaver = FindHandArtwork("ManaWeaver");
                    var weaverTile = FindTileAnchor(IntroTutorialBattle.WeaverTile, PlayerId.Player);
                    if (weaver != null)
                    {
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(weaver.rectTransform, weaver, 8f));
                        _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, weaver.rectTransform, weaver);
                    }
                    // Allow direct drag from SelectWeaver straight onto WeaverTile!
                    if (weaverTile != null) _extraAllowedInputRects.Add(weaverTile);
                    return;
                }

                case IntroCue.SummonWeaver:
                {
                    var weaver = FindHandArtwork("ManaWeaver");
                    var weaverTile = FindTileAnchor(IntroTutorialBattle.WeaverTile, PlayerId.Player);
                    if (weaver != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(weaver.rectTransform, weaver, 8f));
                    if (weaverTile != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(weaverTile, null, 8f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    if (weaver != null && weaverTile != null)
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Drag, weaver.rectTransform, weaver, weaverTile);
                    else
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, weaverTile);
                    return;
                }

                case IntroCue.EndFirst:
                case IntroCue.EndSecond:
                {
                    var endTurn = screen.TutorialEndTurnRect;
                    if (endTurn != null)
                    {
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(endTurn, null, 10f));
                        _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, endTurn);
                    }
                    return;
                }

                case IntroCue.Income:
                {
                    var weaverTile = FindTileAnchor(IntroTutorialBattle.WeaverTile, PlayerId.Player);
                    if (weaverTile != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(weaverTile, null, 8f));
                    if (resources?.TutorialPlayerResourcesRect != null)
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(resources.TutorialPlayerResourcesRect, null, 10f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    _pointerView?.HideImmediate();
                    return;
                }

                case IntroCue.SelectMaster:
                {
                    var myMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.Player);
                    var enemyMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.AI);
                    if (myMaster != null)
                    {
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(myMaster, null, 10f));
                        _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, myMaster);
                    }
                    if (enemyMaster != null) _extraAllowedInputRects.Add(enemyMaster);
                    return;
                }

                case IntroCue.BlockedAttack:
                {
                    var myMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.Player);
                    var enemyMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.AI);
                    if (myMaster != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(myMaster, null, 8f));
                    if (enemyMaster != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(enemyMaster, null, 10f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Attack, myMaster, null, enemyMaster);
                    return;
                }

                case IntroCue.AttackGoblin:
                {
                    var myMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.Player);
                    var goblin = FindTileAnchor(IntroTutorialBattle.GoblinTile, PlayerId.AI);
                    var enemyMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.AI);
                    if (myMaster != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(myMaster, null, 8f));
                    if (goblin != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(goblin, null, 10f));
                    if (enemyMaster != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(enemyMaster, null, 6f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Attack, myMaster, null, goblin);
                    return;
                }

                case IntroCue.Counter:
                {
                    var myMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.Player);
                    var goblin = FindTileAnchor(IntroTutorialBattle.GoblinTile, PlayerId.AI);
                    if (myMaster != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(myMaster, null, 8f));
                    if (goblin != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(goblin, null, 8f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    _pointerView?.HideImmediate();
                    return;
                }

                case IntroCue.SummonArcher:
                {
                    EnsureHandExpanded();
                    var archer = FindHandArtwork("SkeletonArcher");
                    var archerTile = FindTileAnchor(IntroTutorialBattle.ArcherTile, PlayerId.Player);
                    if (archer != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(archer.rectTransform, archer, 8f));
                    if (archerTile != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(archerTile, null, 8f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    if (archer != null && archerTile != null)
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Drag, archer.rectTransform, archer, archerTile);
                    else
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Tap, archerTile);
                    return;
                }

                case IntroCue.Payment:
                {
                    if (resources?.TutorialPlayerResourcesRect != null)
                        _targetSpecs.Add(new IntroSpotlightTargetSpec(resources.TutorialPlayerResourcesRect, null, 10f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    _pointerView?.HideImmediate();
                    return;
                }

                case IntroCue.Spell:
                {
                    var weaverTile = FindTileAnchor(IntroTutorialBattle.WeaverTile, PlayerId.Player);
                    if (weaverTile != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(weaverTile, null, 8f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);
                    _pointerView?.HideImmediate();
                    return;
                }

                case IntroCue.Assist:
                {
                    var enemyMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.AI);
                    if (enemyMaster != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(enemyMaster, null, 12f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: false);
                    _pointerView?.HideImmediate();
                    return;
                }

                case IntroCue.FinishFight:
                case IntroCue.LastHit:
                {
                    var battle = _session.Battle;
                    var archerReady = battle != null && !battle.ArcherUsed;
                    var fireReady = battle != null && !battle.FireballUsed;
                    if (fireReady) EnsureHandExpanded();

                    var archerTile = archerReady ? FindTileAnchor(IntroTutorialBattle.ArcherTile, PlayerId.Player) : null;
                    var fireArt = fireReady ? FindHandArtwork("firebolt") : null;
                    var enemyMaster = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.AI);

                    if (archerTile != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(archerTile, null, 8f));
                    if (fireArt != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(fireArt.rectTransform, fireArt, 8f));
                    if (enemyMaster != null) _targetSpecs.Add(new IntroSpotlightTargetSpec(enemyMaster, null, 10f));
                    _spotlightView?.SetTargets(_targetSpecs, dimOutside: true);

                    if (archerReady && archerTile != null && enemyMaster != null)
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Attack, archerTile, null, enemyMaster);
                    else if (fireReady && fireArt != null && enemyMaster != null)
                        SetPointerIfOnLastPage(onLastPage, IntroPointerMode.Drag, fireArt.rectTransform, fireArt, enemyMaster);
                    else
                        _pointerView?.HideImmediate();
                    return;
                }

                default:
                    _spotlightView?.Clear();
                    _pointerView?.HideImmediate();
                    return;
            }
        }

        private void SetPointerIfOnLastPage(
            bool onLastPage,
            IntroPointerMode mode,
            RectTransform from,
            Image fromArt = null,
            RectTransform to = null,
            Image toArt = null)
        {
            if (!onLastPage || !CanPractice || from == null)
            {
                _pointerView?.HideImmediate();
                return;
            }

            _pointerView?.SetGuidance(mode, from, fromArt, to, toArt, resetIdleDelay: false);
        }

        private bool IsPointerOverIntroHandCard(Vector2 screenPoint)
        {
            var hand = _practiceBattle?.TutorialScreen?.TutorialHand;
            if (hand == null || hand.HandCardViews == null) return false;
            foreach (var card in hand.HandCardViews)
            {
                if (card == null || !card.HasCard || !card.gameObject.activeInHierarchy) continue;
                var art = card.GetComponent<HandCardTextView>()?.TutorialArtwork;
                var rect = art != null ? art.rectTransform : card.transform as RectTransform;
                if (rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, EventCameraFor(rect)))
                    return true;
            }
            return false;
        }

        private bool AllowsIntroPointer(Vector2 screenPoint, Camera eventCamera)
        {
            if (_practiceBattle != null && CanAdvanceOrAct && _practiceBattle.TutorialAllowsHandToggle() &&
                IsPointerOverIntroHandCard(screenPoint))
            {
                return true;
            }

            if (!CanPractice) return false;
            var input = _session.Current.Input;
            if (input == IntroInput.Next || input == IntroInput.Continue || input == IntroInput.Finish || input == IntroInput.Automatic)
                return false;

            if (_spotlightView != null && _spotlightView.ContainsScreenPoint(screenPoint, extraMargin: 14f))
                return true;

            for (var i = 0; i < _extraAllowedInputRects.Count; i++)
            {
                var r = _extraAllowedInputRects[i];
                if (r != null && r.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(r, screenPoint, EventCameraFor(r)))
                {
                    return true;
                }
            }

            // On battle steps where a card or unit is already selected, allow cancelling selection
            // by tapping the active card/unit or background? Only allow tapping the active card/unit
            // to keep stray clicks from triggering unrelated UI.
            return false;
        }

        private void EnsureHandExpanded()
        {
            var hand = _practiceBattle?.TutorialScreen?.TutorialHand;
            if (hand != null && !hand.IsExpanded)
            {
                hand.SetExpanded(true);
            }
        }

        private int FindOpeningHandIndex(string cardId)
        {
            var handIds = _session?.Battle?.State?.Player?.Hand?.CardIds;
            if (handIds != null)
            {
                for (var i = 0; i < handIds.Count; i++)
                {
                    if (string.Equals(handIds[i], cardId, StringComparison.Ordinal)) return i;
                }
            }
            return 1;
        }

        private Image FindHandArtwork(string cardId)
        {
            var hand = _practiceBattle?.TutorialScreen?.TutorialHand;
            if (hand == null) return null;
            foreach (var view in hand.HandCardViews)
            {
                if (view != null && view.HasCard && string.Equals(view.CardId, cardId, StringComparison.Ordinal))
                {
                    return view.GetComponent<HandCardTextView>()?.TutorialArtwork;
                }
            }
            return null;
        }

        private RectTransform FindTileAnchor(TileCoord coord, PlayerId owner)
        {
            return FindTileTextView(coord, owner)?.ActiveEffectButtonAnchor;
        }

        private TileTextView FindTileTextView(TileCoord coord, PlayerId owner)
        {
            var board = _practiceBattle?.TutorialScreen?.BoardPresenter;
            if (board == null) return null;
            var tiles = owner == PlayerId.Player ? board.PlayerTileViews : board.AITileViews;
            foreach (var tile in tiles)
            {
                if (tile != null && tile.Coord.Equals(coord)) return tile.GetComponent<TileTextView>();
            }
            return null;
        }

        private Rect? ComputeBoardUnionRect(PlayerId owner)
        {
            var board = _practiceBattle?.TutorialScreen?.BoardPresenter;
            if (board == null || _spotlightView == null) return null;
            var tiles = owner == PlayerId.Player ? board.PlayerTileViews : board.AITileViews;
            var hasAny = false;
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);

            foreach (var tile in tiles)
            {
                var anchor = tile?.GetComponent<TileTextView>()?.ActiveEffectButtonAnchor;
                if (anchor == null || !_spotlightView.TryGetLocalBoundsFor(anchor, null, out var rect)) continue;
                min = Vector2.Min(min, rect.min);
                max = Vector2.Max(max, rect.max);
                hasAny = true;
            }

            return hasAny ? Rect.MinMaxRect(min.x, min.y, max.x, max.y) : (Rect?)null;
        }

        /// <summary>
        /// Stage 6 — Ark's Assist (Script 21):
        /// Golden pixel particles travel from 개방 방주 to the Enemy Master, then calls
        /// <see cref="IntroTutorialSession.TryProceed"/>(Assist) ONCE and visually interpolates
        /// the existing heart &amp; HP number from 333 → 20 over ~0.8s in gold tint before
        /// restoring the normal color. Zero extra HP bars, zero -313 popup, zero hit clip, zero log.
        /// </summary>
        private IEnumerator PlayArkAssistRoutine()
        {
            _isPlayingAssist = true;
            RefreshDialogueUi();
            ConfigureStepGuidance();

            var enemyTile = FindTileTextView(IntroTutorialBattle.MasterTile, PlayerId.AI);
            _assistTargetTile = enemyTile;
            var startHp = _session?.Battle?.State?.AIBoard?.GetOccupant(IntroTutorialBattle.MasterTile)?.CurrentHp ?? 333;

            try
            {
                // Hold displayed HP at 333 while golden particles travel from Ark to Enemy Master.
                enemyTile?.SetTutorialHpDisplayOverride(startHp, goldHighlight: false);

                var scale = Mathf.Max(0.1f, _presentationTimeScale);
                var readBeat = 0.55f / scale;
                var t = 0f;
                while (t < readBeat && !_exiting)
                {
                    t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    yield return null;
                }
                if (_exiting) yield break;

                // Golden particles stream from 개방 방주 portrait to Enemy Master tile.
                yield return AnimateGoldenParticlesToEnemyMaster(0.75f / scale);
                if (_exiting) yield break;

                // Authoritative state change happens ONCE here (no damage popup, no hit clip, no combat log).
                var capturedCue = _session.Cue;
                if (capturedCue != IntroCue.Assist || !_session.TryProceed(IntroCue.Assist))
                {
                    yield break;
                }

                var targetHp = IntroTutorialBattle.AssistedHp;
                _practiceBattle?.RefreshIntroPresenter();

                // Interpolate displayed HP 333 → 20 over ~0.8s with golden heart + number highlight.
                var interpDuration = 0.80f / scale;
                var elapsed = 0f;
                while (elapsed < interpDuration && !_exiting)
                {
                    elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    var p = Mathf.Clamp01(elapsed / interpDuration);
                    var eased = 1f - Mathf.Pow(1f - p, 3f);
                    var displayed = Mathf.RoundToInt(Mathf.Lerp(startHp, targetHp, eased));
                    enemyTile?.SetTutorialHpDisplayOverride(displayed, goldHighlight: true);
                    yield return null;
                }

                if (!_exiting)
                {
                    enemyTile?.SetTutorialHpDisplayOverride(targetHp, goldHighlight: true);
                    var settle = 0.16f / scale;
                    var w = 0f;
                    while (w < settle && !_exiting)
                    {
                        w += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                        yield return null;
                    }
                }
            }
            finally
            {
                ClearAssistParticles();
                ClearAssistHpOverride();
                _assistRoutine = null;
                _isPlayingAssist = false;
            }

            if (!_exiting)
            {
                _practiceBattle?.RefreshIntroPresenter();
                PresentCurrentStep();
            }
        }

        private IEnumerator AnimateGoldenParticlesToEnemyMaster(float duration)
        {
            ClearAssistParticles();
            if (_safeRoot == null) yield break;

            var startCenter = _guidePortrait != null && TryGetSafeSpaceRect(_guidePortrait.rectTransform, null, out var gRect)
                ? gRect.center
                : new Vector2(_safeRoot.rect.xMin + 120f, _safeRoot.rect.yMax - 120f);
            var endAnchor = FindTileAnchor(IntroTutorialBattle.MasterTile, PlayerId.AI);
            var endCenter = endAnchor != null && TryGetSafeSpaceRect(endAnchor, null, out var eRect)
                ? eRect.center
                : new Vector2(_safeRoot.rect.xMax - 220f, _safeRoot.rect.center.y);

            const int count = 16;
            var offsets = new Vector2[count];
            var arcHeights = new float[count];
            var delays = new float[count];

            for (var i = 0; i < count; i++)
            {
                var go = new GameObject("AssistGoldParticle_" + i, typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(_safeRoot, false);
                rect.anchorMin = rect.anchorMax = _safeRoot.pivot;
                var size = (i % 3 == 0) ? 14f : (i % 2 == 0 ? 10f : 8f);
                rect.sizeDelta = new Vector2(size, size);
                var img = go.GetComponent<Image>();
                img.color = i % 2 == 0 ? new Color(1f, 0.90f, 0.34f, 1f) : new Color(1f, 0.98f, 0.72f, 1f);
                img.raycastTarget = false;
                _assistParticles.Add(img);

                var angle = (i / (float)count) * Mathf.PI * 2f;
                offsets[i] = new Vector2(Mathf.Cos(angle) * 34f, Mathf.Sin(angle) * 34f);
                arcHeights[i] = 45f + (i % 5) * 26f;
                delays[i] = (i / (float)count) * 0.24f;
            }

            var elapsed = 0f;
            while (elapsed < duration && !_exiting)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                var normalized = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                for (var i = 0; i < _assistParticles.Count; i++)
                {
                    var img = _assistParticles[i];
                    if (img == null) continue;
                    var p = Mathf.Clamp01((normalized - delays[i]) / Mathf.Max(0.15f, 1f - delays[i]));
                    var smooth = p * p * (3f - 2f * p);
                    var origin = startCenter + offsets[i];
                    var pos = Vector2.Lerp(origin, endCenter, smooth);
                    pos.y += Mathf.Sin(smooth * Mathf.PI) * arcHeights[i];
                    img.rectTransform.anchoredPosition = pos;
                    var c = img.color;
                    c.a = p <= 0.01f ? 0f : (p > 0.85f ? 1f - (p - 0.85f) / 0.15f : 1f);
                    img.color = c;
                }
                yield return null;
            }

            ClearAssistParticles();
        }

        private void ClearAssistParticles()
        {
            for (var i = 0; i < _assistParticles.Count; i++)
            {
                if (_assistParticles[i] == null) continue;
                var go = _assistParticles[i].gameObject;
                if (UnityEngine.Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            _assistParticles.Clear();
        }

        private void ClearAssistHpOverride()
        {
            if (_assistTargetTile != null)
            {
                _assistTargetTile.SetTutorialHpDisplayOverride(null, goldHighlight: false);
                _assistTargetTile = null;
            }
        }

        private IEnumerator WaitForVictoryBannerRoutine()
        {
            _isWaitingForVictoryBanner = true;
            _spotlightView?.Clear();
            _pointerView?.HideImmediate();
            RefreshDialogueUi();

            try
            {
                // Wait for final hit presentation to finish so BattleOutcomeTextView triggers Victory banner + SFX.
                while (!_exiting && _practiceBattle != null &&
                       (_practiceBattle.IsBusy || _practiceBattle.IsIntroResolving || _practiceBattle.IsOpponentPlayedCardRevealPending))
                {
                    yield return null;
                }

                // Allow real BattleOutcomeBannerView Victory animation & sound to complete cleanly.
                var waitSeconds = 2.4f / Mathf.Max(0.1f, _presentationTimeScale);
                var elapsed = 0f;
                while (elapsed < waitSeconds && !_exiting)
                {
                    elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    yield return null;
                }
            }
            finally
            {
                _victoryWaitRoutine = null;
                _isWaitingForVictoryBanner = false;
            }

            if (!_exiting && _session != null && _session.IsActive && _session.Cue == IntroCue.WaitForVictory)
            {
                if (_session.TryProceed(IntroCue.WaitForVictory))
                {
                    PresentCurrentStep();
                }
            }
        }
    }
}
