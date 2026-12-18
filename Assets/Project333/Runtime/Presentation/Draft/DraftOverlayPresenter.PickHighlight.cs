using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Draft
{
    // The deck list is sorted by cost, so a new pick can land anywhere in it, even outside the visible part.
    // The list scrolls to that row and the row glows for about a second (user 2026-12-18, CC-20261218-02).
    public sealed partial class DraftOverlayPresenter
    {
        private const float DeckListAutoScrollSeconds = 0.25f;

        private bool _hasShownDeckCards;
        private bool _deckListAutoScrolling;
        private float _deckListAutoScrollElapsed;
        private float _deckListAutoScrollFrom;
        private float _deckListAutoScrollTo;
        private float _deckListAutoScrollLast;

        public string HighlightedDeckCardId
        {
            get
            {
                var columns = _deckListText != null ? _deckListText.GetComponent<DeckListColumnsView>() : null;
                return columns != null ? columns.HighlightedCardId : null;
            }
        }

        // Call before _shownDraftCardIds is replaced. Only one card added to the deck already on screen counts:
        // entering the scene, resuming a saved deck or recovering from an error never highlights.
        private string ResolveJustPickedCardId(IReadOnlyList<string> draftedCardIds)
        {
            var hadShownDeck = _hasShownDeckCards;
            _hasShownDeckCards = draftedCardIds != null && !_isShowingLoading;
            if (!hadShownDeck || !_hasShownDeckCards || _tutorialMode) return null;

            var previous = _shownDraftCardIds ?? Array.Empty<string>();
            if (draftedCardIds.Count != previous.Length + 1) return null;
            for (var i = 0; i < previous.Length; i++)
                if (!string.Equals(previous[i], draftedCardIds[i], StringComparison.Ordinal)) return null;
            return draftedCardIds[previous.Length];
        }

        private void ShowJustPickedCard(string cardId)
        {
            StopDeckListAutoScroll();
            var columns = _deckListText != null ? _deckListText.GetComponent<DeckListColumnsView>() : null;
            if (columns == null || !columns.HighlightCard(cardId)) return;
            if (_deckListScrollRect == null || _deckListScrollRect.content == null ||
                !columns.TryGetRowSpan(cardId, out var top, out var height)) return;

            var viewport = _deckListScrollRect.viewport != null
                ? _deckListScrollRect.viewport
                : _deckListScrollRect.transform as RectTransform;
            if (viewport == null) return;
            var offset = _deckListScrollRect.content.anchoredPosition.y;
            var target = ResolveDeckListScrollOffset(
                offset, top, height, viewport.rect.height, _deckListScrollRect.content.rect.height);
            if (Mathf.Abs(target - offset) < 0.5f) return;

            _deckListScrollRect.StopMovement();
            _deckListAutoScrolling = true;
            _deckListAutoScrollElapsed = 0f;
            _deckListAutoScrollFrom = _deckListAutoScrollLast = offset;
            _deckListAutoScrollTo = target;
        }

        // A fully visible row leaves the list where the player put it; otherwise the row goes to the middle.
        public static float ResolveDeckListScrollOffset(
            float offset, float rowTop, float rowHeight, float viewportHeight, float contentHeight)
        {
            if (rowTop >= offset && rowTop + rowHeight <= offset + viewportHeight) return offset;
            return Mathf.Clamp(
                rowTop + rowHeight * 0.5f - viewportHeight * 0.5f, 0f, Mathf.Max(0f, contentHeight - viewportHeight));
        }

        public void AdvanceDeckListAutoScroll(float deltaSeconds)
        {
            if (!_deckListAutoScrolling) return;
            if (_deckListScrollRect == null || _deckListScrollRect.content == null)
            {
                StopDeckListAutoScroll();
                return;
            }

            var content = _deckListScrollRect.content;
            var position = content.anchoredPosition;
            // The player moved the list meanwhile: theirs wins.
            if (Mathf.Abs(position.y - _deckListAutoScrollLast) > 0.5f)
            {
                StopDeckListAutoScroll();
                return;
            }

            _deckListAutoScrollElapsed += Mathf.Max(0f, deltaSeconds);
            var progress = Mathf.Clamp01(_deckListAutoScrollElapsed / DeckListAutoScrollSeconds);
            position.y = Mathf.Lerp(_deckListAutoScrollFrom, _deckListAutoScrollTo, Mathf.SmoothStep(0f, 1f, progress));
            content.anchoredPosition = position;
            _deckListAutoScrollLast = position.y;
            if (progress >= 1f) StopDeckListAutoScroll();
        }

        private void StopDeckListAutoScroll() => _deckListAutoScrolling = false;
    }
}
