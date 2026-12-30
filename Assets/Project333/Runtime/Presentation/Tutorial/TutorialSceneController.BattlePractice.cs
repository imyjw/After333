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
    public sealed partial class TutorialSceneController
    {
        private Text _practiceResourceNote;
        private void OnBattlePracticeCompleted(TutorialAction action)
        { if (CanPractice && _session.PerformAction(action)) PresentStep(); }
        private void OnMulliganSelectionCanceled()
        { if (CanPractice && _session.CancelMulliganSelection()) PresentStep(); }
        private void RefreshBattlePracticeInput()
        {
            if (_practiceBattle == null || !_session.IsBattleLesson) return;
            RefreshPracticeAdvanceButton();
            if (_session.Chapter == TutorialSession.CombatChapter) { RefreshCombatPracticeGuidance(); return; }
            // A collapsed-hand drag also expands through the common HandPresenter.
            if (CanPractice && _session.CurrentStep.RequiredAction == TutorialAction.ExpandHand &&
                _practiceBattle.TutorialScreen?.TutorialHand?.IsExpanded == true)
                OnBattlePracticeCompleted(TutorialAction.ExpandHand);
        }
        private Image PracticeHandArtwork(string cardId)
        {
            var hand = _practiceBattle?.TutorialScreen?.TutorialHand;
            if (hand == null) return null;
            foreach (var view in hand.HandCardViews)
                if (view != null && view.HasCard && view.CardId == cardId)
                    return view.GetComponent<HandCardTextView>()?.TutorialArtwork;
            return null;
        }
        private RectTransform PracticeTile(TileCoord coord, PlayerId owner = PlayerId.Player)
        {
            var board = _practiceBattle?.TutorialScreen?.BoardPresenter;
            if (board == null) return null;
            foreach (var tile in owner == PlayerId.Player ? board.PlayerTileViews : board.AITileViews)
                if (tile != null && tile.Coord.Equals(coord)) return tile.GetComponent<TileTextView>()?.ActiveEffectButtonAnchor;
            return null;
        }
        private void ConfigureBattlePracticeHighlights()
        {
            var screen = _practiceBattle.TutorialScreen;
            if (screen == null) return;
            if (_session.Chapter == TutorialSession.CombatChapter) { ConfigureCombatPracticeHighlights(); return; }
            var action = _session.CurrentStep.RequiredAction;
            var resources = FindInScene<ResourceBarTextView>(_practiceScene);
            switch (action)
            {
                case TutorialAction.SelectMulliganCard:
                    var card = screen.TutorialMulligan?.TutorialCardArtwork(2);
                    AssignPracticeHighlight(0, card?.rectTransform, card);
                    break;
                case TutorialAction.ConfirmMulligan:
                    AssignPracticeHighlight(0, screen.TutorialMulligan?.TutorialConfirmRect);
                    break;
                case TutorialAction.ExpandHand:
                    var index = 0;
                    foreach (var handCard in screen.TutorialHand.HandCardViews)
                    {
                        if (handCard == null || !handCard.HasCard) continue;
                        var art = handCard.GetComponent<HandCardTextView>()?.TutorialArtwork;
                        AssignPracticeHighlight(index++, art?.rectTransform, art, matchArtworkSorting: true);
                    }
                    break;
                case TutorialAction.SelectGoblin:
                    var goblin = PracticeHandArtwork("Goblin"); AssignPracticeHighlight(0, goblin?.rectTransform, goblin, matchArtworkSorting: true); break;
                case TutorialAction.SummonGoblin:
                    AssignPracticeHighlight(0, PracticeTile(TutorialResourceBattle.GoblinTile)); break;
                case TutorialAction.SelectManaPond:
                    var pond = PracticeHandArtwork("ManaPond"); AssignPracticeHighlight(0, pond?.rectTransform, pond, matchArtworkSorting: true); break;
                case TutorialAction.SummonManaPond:
                    AssignPracticeHighlight(0, PracticeTile(TutorialResourceBattle.PondTile)); break;
                case TutorialAction.EndTurn:
                    AssignPracticeHighlight(0, screen.TutorialEndTurnRect); break;
                default:
                    var cue = _session.CurrentStep.Cue;
                    if (cue == TutorialCue.MasterObjective || cue == TutorialCue.MasterStats)
                    { AssignPracticeHighlight(0, PracticeTile(TutorialResourceBattle.MasterTile)); AssignPracticeHighlight(1, PracticeTile(TutorialResourceBattle.MasterTile, PlayerId.AI)); }
                    else if (cue == TutorialCue.OpponentResources) AssignPracticeHighlight(0, resources?.TutorialOpponentResourcesRect);
                    else if (cue == TutorialCue.DrawReturned)
                    { var fireball = PracticeHandArtwork("firebolt"); AssignPracticeHighlight(0, fireball?.rectTransform, fireball, matchArtworkSorting: true); }
                    else if (cue == TutorialCue.PlayerResources || cue == TutorialCue.TurnIncome || cue == TutorialCue.UniqueResources ||
                        cue == TutorialCue.CarryResources || cue == TutorialCue.GoldSeparation || cue == TutorialCue.PracticeGrant || cue == TutorialCue.ResourcesReturned)
                        AssignPracticeHighlight(0, resources?.TutorialPlayerResourcesRect);
                    break;
            }
        }
        private bool IsPointerOverPracticeHandCard(Vector2 screenPoint)
        {
            var hand = _practiceBattle?.TutorialScreen?.TutorialHand;
            if (hand == null || hand.HandCardViews == null) return false;
            foreach (var card in hand.HandCardViews)
            {
                if (card == null || !card.HasCard || !card.gameObject.activeInHierarchy) continue;
                var art = card.GetComponent<HandCardTextView>()?.TutorialArtwork;
                if (art != null && RectTransformUtility.RectangleContainsScreenPoint(art.rectTransform, screenPoint, EventCameraFor(art.rectTransform)))
                    return true;
                var cardRect = card.transform as RectTransform;
                if (cardRect != null && RectTransformUtility.RectangleContainsScreenPoint(cardRect, screenPoint, EventCameraFor(cardRect)))
                    return true;
            }
            return false;
        }
        private bool AllowsBattlePracticePointer(Vector2 point, Camera eventCamera)
        {
            if (_session.Chapter == TutorialSession.ShopChapter) return AllowsUpgradePracticePointer(point);
            if (_practiceBattle == null || !_session.IsBattleLesson) return false;
            // Allow tapping any hand card during Main phase so the player can freely expand/collapse the hand.
            // Card selection/use itself remains gated by BattleBootstrapper.TutorialHandInputAllowed.
            if (CanPractice && _practiceBattle.TutorialAllowsHandToggle() && IsPointerOverPracticeHandCard(point))
                return true;
            if (!CanPractice || !RequiresPlayerPractice) return false;
            foreach (var highlight in _practiceHighlights)
                if (highlight.Assigned && highlight.Frame.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(highlight.Frame, point, EventCameraFor(highlight.Frame))) return true;
            var action = _session.CurrentStep.RequiredAction;
            // Allow cancel/reselect without spending or accidentally using another card.
            Image card = action == TutorialAction.ConfirmMulligan ? _practiceBattle.TutorialScreen.TutorialMulligan.TutorialCardArtwork(2) :
                action == TutorialAction.SummonGoblin ? PracticeHandArtwork("Goblin") : action == TutorialAction.SummonManaPond ? PracticeHandArtwork("ManaPond") : null;
            return card != null && RectTransformUtility.RectangleContainsScreenPoint(card.rectTransform, point, EventCameraFor(card.rectTransform));
        }
        private void RefreshBattlePracticeDialogueLayout(RectTransform panel)
        {
            var mulligan = _practiceBattle.IsMulliganPresentationActive || _practiceBattle.CurrentBattleState?.Phase == PhaseType.Mulligan;
            var stepCue = IsReviewingDialogue ? DisplayedDialogueStep.Cue : _session.CurrentStep.Cue;
            if (_session.Chapter == TutorialSession.CombatChapter && (TileTextView.VisibleCardPreviewArtwork != null ||
                stepCue == TutorialCue.PracticeVictory || stepCue == TutorialCue.PracticeVictoryIsolation))
            {
                Place(panel, new Vector2(.24f,.018f), new Vector2(.77f,.19f));
                Place(_guidePortrait.rectTransform, new Vector2(.155f,.008f), new Vector2(.235f,.18f));
            }
            else if (mulligan)
            {
                // The real Confirm button stays centered below the cards. Guidance sits to its left.
                var right = .39f;
                var confirm = _practiceBattle.TutorialScreen?.TutorialMulligan?.TutorialConfirmRect;
                if (confirm != null)
                {
                    var bounds = PracticeOverlayBounds(confirm, confirm.rect, EventCameraFor(confirm));
                    right = Mathf.Min(right, (bounds.xMin - _safeRoot.rect.xMin - 18f) / _safeRoot.rect.width);
                }
                Place(panel, new Vector2(.09f,.018f), new Vector2(Mathf.Max(.27f,right),.23f));
                Place(_guidePortrait.rectTransform, new Vector2(.003f,.008f), new Vector2(.085f,.22f));
            }
            else
            {
                // Place the battle dialogue cleanly ABOVE both 5x2 boards and RIGHT of the compact
                // combat log so neither board, summon, hand, resource bar, nor End Turn is ever covered.
                var safe = _safeRoot.rect;
                var boardMaxY = 0.675f;
                var board = _practiceBattle.TutorialScreen?.BoardPresenter;
                if (board != null)
                {
                    foreach (var tile in board.PlayerTileViews)
                    {
                        var target = tile?.GetComponent<TileTextView>()?.ActiveEffectButtonAnchor;
                        if (target == null || !target.gameObject.activeInHierarchy) continue;
                        var bounds = PracticeOverlayBounds(target, target.rect, EventCameraFor(target));
                        boardMaxY = Mathf.Max(boardMaxY, (bounds.yMax + 14f - safe.yMin) / safe.height);
                    }
                    foreach (var tile in board.AITileViews)
                    {
                        var target = tile?.GetComponent<TileTextView>()?.ActiveEffectButtonAnchor;
                        if (target == null || !target.gameObject.activeInHierarchy) continue;
                        var bounds = PracticeOverlayBounds(target, target.rect, EventCameraFor(target));
                        boardMaxY = Mathf.Max(boardMaxY, (bounds.yMax + 14f - safe.yMin) / safe.height);
                    }
                }

                var panelBottom = Mathf.Clamp(boardMaxY, 0.68f, 0.72f);
                var panelTop = Mathf.Min(0.895f, panelBottom + 0.195f);

                var left = 0.50f;
                var combatLog = FindInScene<CombatLogTextView>(_practiceScene);
                if (combatLog != null && combatLog.gameObject.activeInHierarchy && !combatLog.IsLogHidden)
                {
                    var logRect = combatLog.GetComponent<RectTransform>();
                    if (logRect != null)
                    {
                        var logBounds = PracticeOverlayBounds(logRect, logRect.rect, EventCameraFor(logRect));
                        var logRight = (logBounds.xMax + 10f - safe.xMin) / safe.width;
                        if (logRight > 0.25f && logRight < 0.60f) left = Mathf.Max(left, logRight);
                    }
                }

                var right = 0.915f;
                var opponentDeck = FindInScene<OpponentDeckPresenter>(_practiceScene);
                if (opponentDeck != null && opponentDeck.gameObject.activeInHierarchy)
                {
                    var deckRect = opponentDeck.GetComponent<RectTransform>();
                    if (deckRect != null)
                    {
                        var deckBounds = PracticeOverlayBounds(deckRect, deckRect.rect, EventCameraFor(deckRect));
                        var deckLeft = (deckBounds.xMin - 12f - safe.xMin) / safe.width;
                        if (deckLeft > 0.72f && deckLeft < 0.96f) right = Mathf.Min(right, deckLeft);
                    }
                }

                var guideWidth = 0.078f;
                var panelLeft = Mathf.Min(left + guideWidth + 0.004f, right - 0.28f);
                Place(_guidePortrait.rectTransform, new Vector2(panelLeft - guideWidth - 0.004f, panelBottom), new Vector2(panelLeft - 0.004f, panelTop - 0.005f));
                Place(panel, new Vector2(panelLeft, panelBottom), new Vector2(right, panelTop));
            }
            if (_practiceResourceNote == null)
            {
                _practiceResourceNote = Label(_safeRoot, "PracticeResourceNote", string.Empty, 24, Gold, TextAnchor.MiddleCenter);
                Place(_practiceResourceNote.rectTransform, new Vector2(.10f,.70f),new Vector2(.48f,.78f));
            }
            var cue = _session.CurrentStep.Cue;
            _practiceResourceNote.gameObject.SetActive(!IsReviewingDialogue && (cue == TutorialCue.PracticeGrant || cue == TutorialCue.ResourcesReturned));
            _practiceResourceNote.text = cue == TutorialCue.PracticeGrant ? "연습 자원: 마나 +" + _practiceBattle.TutorialManaGrant + " · 골드 +" + _practiceBattle.TutorialGoldGrant : "골드 +3 · 마나 +3 · 카드 +1";
        }
    }
}
