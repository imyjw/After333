using System;
using System.Collections.Generic;
using Project333.Runtime.Presentation.Draft;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>
    /// Opens the shared card long-press preview when the player holds on a highlighted battle keyword
    /// inside the owned-card effect box, while letting drag gestures scroll the box normally (user 2026-12-02).
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Text))]
    public sealed class OwnedCardKeywordHoldPreview : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerMoveHandler
    {
        private const float HoldDurationSeconds = .4f;
        private const float HitPadding = 12f;

        private Text _text;
        private Func<string> _identity;
        private Action<Component> _show;
        private PointerEventData _pointer;
        private string _heldIdentity;
        private Vector2 _startPosition;
        private float _pressedAt;
        private bool _previewTriggered;
        private readonly List<Vector2Int> _keywordRanges = new List<Vector2Int>();

        public void Configure(Func<string> identity, Action<Component> show)
        {
            _text = GetComponent<Text>();
            _identity = identity;
            _show = show;
            if (_pointer != null && _heldIdentity != _identity?.Invoke()) CancelHold();
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data == null || data.button != PointerEventData.InputButton.Left || _pointer != null) return;
            CancelHold();
            var identity = _identity?.Invoke();
            if (string.IsNullOrEmpty(identity)) return;
            if (!IsPointerOnHighlightedKeyword(data)) return;

            _pointer = data;
            _heldIdentity = identity;
            _startPosition = data.position;
            _pressedAt = Time.unscaledTime;
            _previewTriggered = false;
        }

        private void Update()
        {
            if (_pointer == null) return;
            if (_heldIdentity != _identity?.Invoke() || HasMoved(_pointer))
            {
                CancelHold();
                return;
            }

            if (_previewTriggered || Time.unscaledTime - _pressedAt < HoldDurationSeconds) return;
            _show?.Invoke(this);
            _previewTriggered = true;
        }

        public void OnPointerMove(PointerEventData data)
        {
            if (Owns(data) && HasMoved(data)) CancelHold();
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (Owns(data)) CancelHold();
        }

        public void OnPointerExit(PointerEventData data)
        {
            if (Owns(data)) CancelHold();
        }

        public void CancelHold()
        {
            DeckCardPreviewOverlay.HideFor(this);
            _pointer = null;
            _heldIdentity = null;
            _previewTriggered = false;
        }

        private bool Owns(PointerEventData data) =>
            _pointer != null && data != null && data.pointerId == _pointer.pointerId;

        private bool HasMoved(PointerEventData data)
        {
            var threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 12;
            return (data.position - _startPosition).sqrMagnitude > threshold * threshold;
        }

        private bool IsPointerOnHighlightedKeyword(PointerEventData data)
        {
            if (_text == null) _text = GetComponent<Text>();
            if (_text == null || string.IsNullOrEmpty(_text.text)) return false;
            var rect = _text.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out var localPoint))
                return false;
            return IsLocalPointOnHighlightedKeyword(_text, localPoint, HitPadding, _keywordRanges);
        }

        public static bool IsLocalPointOnHighlightedKeyword(Text text, Vector2 localPoint, float padding = HitPadding, List<Vector2Int> scratch = null)
        {
            if (text == null || string.IsNullOrEmpty(text.text)) return false;
            var ranges = scratch ?? new List<Vector2Int>();
            OwnedCardEffectTextFormatter.FindHighlightedKeywordRanges(text.text, ranges);
            if (ranges.Count == 0) return false;

            var generator = text.cachedTextGenerator;
            if (generator == null || generator.characterCount == 0 || generator.lineCount == 0) return false;
            var chars = generator.characters;
            var lines = generator.lines;
            var unitsPerPixel = text.pixelsPerUnit > 0f ? 1f / text.pixelsPerUnit : 1f;

            for (var r = 0; r < ranges.Count; r++)
            {
                var start = ranges[r].x;
                var end = Mathf.Min(ranges[r].y, chars.Count);
                for (var i = start; i < end; i++)
                {
                    var ch = chars[i];
                    if (ch.charWidth <= 0f) continue;
                    var lineIndex = FindLineIndex(lines, i);
                    var line = lines[lineIndex];
                    var left = ch.cursorPos.x * unitsPerPixel - padding;
                    var right = (ch.cursorPos.x + ch.charWidth) * unitsPerPixel + padding;
                    var top = line.topY * unitsPerPixel + padding;
                    var bottom = (line.topY - line.height) * unitsPerPixel - padding;
                    if (localPoint.x >= left && localPoint.x <= right &&
                        localPoint.y >= bottom && localPoint.y <= top)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static int FindLineIndex(IList<UILineInfo> lines, int charIndex)
        {
            var found = 0;
            for (var i = 0; i < lines.Count; i++)
            {
                if (lines[i].startCharIdx <= charIndex) found = i;
                else break;
            }

            return found;
        }

        private void OnDisable() => CancelHold();
        private void OnApplicationFocus(bool focused) { if (!focused) CancelHold(); }
        private void OnApplicationPause(bool paused) { if (paused) CancelHold(); }
    }
}
