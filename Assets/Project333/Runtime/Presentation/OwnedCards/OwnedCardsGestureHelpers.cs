using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>
    /// Detects horizontal swipe gestures cleanly while disambiguating from tap, long-press, and vertical scroll.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnedCardsSwipeHandler : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float DefaultSwipeThresholdPx = 50f;
        private const float HorizontalDominanceRatio = 1.25f;

        private Func<bool> _canSwipe;
        private Action _onSwipeLeft;
        private Action _onSwipeRight;
        private Action _onHorizontalDragStarted;
        private Vector2 _startPos;
        private bool _tracking;
        private bool _lockedHorizontal;
        private int _suppressClickFrame = -1;
        private float _threshold = DefaultSwipeThresholdPx;

        public bool SuppressClick => _lockedHorizontal || Time.frameCount <= _suppressClickFrame + 1;

        public void Configure(Func<bool> canSwipe, Action onSwipeLeft, Action onSwipeRight,
            Action onHorizontalDragStarted = null, float thresholdPx = DefaultSwipeThresholdPx)
        {
            _canSwipe = canSwipe;
            _onSwipeLeft = onSwipeLeft;
            _onSwipeRight = onSwipeRight;
            _onHorizontalDragStarted = onHorizontalDragStarted;
            _threshold = Mathf.Max(20f, thresholdPx);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _tracking = false;
            _lockedHorizontal = false;
            if (eventData == null || (_canSwipe != null && !_canSwipe())) return;
            // A fast flick can cross the entire threshold before the first drag event.
            _startPos = eventData.pressPosition;
            _tracking = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_tracking || eventData == null) return;
            if (_canSwipe != null && !_canSwipe())
            {
                _tracking = false;
                _lockedHorizontal = false;
                return;
            }

            var delta = eventData.position - _startPos;
            var absX = Mathf.Abs(delta.x);
            var absY = Mathf.Abs(delta.y);
            if (!_lockedHorizontal && absX > 18f && absX > absY * HorizontalDominanceRatio)
            {
                _lockedHorizontal = true;
                _suppressClickFrame = Time.frameCount;
                _onHorizontalDragStarted?.Invoke();
            }
            else if (_lockedHorizontal)
            {
                _suppressClickFrame = Time.frameCount;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_tracking || eventData == null)
            {
                _tracking = false;
                _lockedHorizontal = false;
                return;
            }

            var delta = eventData.position - _startPos;
            var wasHorizontal = _lockedHorizontal ||
                (Mathf.Abs(delta.x) >= _threshold && Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * HorizontalDominanceRatio);
            _tracking = false;
            _lockedHorizontal = false;

            if (!wasHorizontal) return;
            _suppressClickFrame = Time.frameCount;
            if (_canSwipe != null && !_canSwipe()) return;

            if (delta.x <= -_threshold) _onSwipeLeft?.Invoke();
            else if (delta.x >= _threshold) _onSwipeRight?.Invoke();
        }
    }

    /// <summary>
    /// Allows tapping or horizontally scrubbing across the page dots indicator to jump directly to any page.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnedCardsPageDotsScrubber : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private Func<int> _getPageCount;
        private Action<int> _onSelectPage;
        private bool _dragging;

        public void Configure(Func<int> getPageCount, Action<int> onSelectPage)
        {
            _getPageCount = getPageCount;
            _onSelectPage = onSelectPage;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
            _dragging = true;
            SelectFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || eventData == null) return;
            SelectFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _dragging = false;
        }

        private void SelectFromPointer(PointerEventData eventData)
        {
            var pageCount = _getPageCount != null ? _getPageCount() : 0;
            if (pageCount <= 1 || _onSelectPage == null) return;
            var rt = transform as RectTransform;
            if (rt == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out var local))
                return;

            // Find closest active dot by X position for pinpoint tap/drag accuracy.
            var bestIndex = -1;
            var bestDist = float.MaxValue;
            var activeSeen = 0;
            for (var i = 0; i < rt.childCount && activeSeen < pageCount; i++)
            {
                var child = rt.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf) continue;
                var d = Mathf.Abs(local.x - child.localPosition.x);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIndex = activeSeen;
                }
                activeSeen++;
            }

            if (bestIndex < 0)
            {
                var width = Mathf.Max(1f, rt.rect.width);
                var t = Mathf.Clamp01((local.x - rt.rect.xMin) / width);
                bestIndex = Mathf.Clamp(Mathf.RoundToInt(t * (pageCount - 1)), 0, pageCount - 1);
            }

            _onSelectPage(bestIndex);
        }
    }

    /// <summary>
    /// Shows a vertical scrollbar and bottom/top fade cues ONLY when content actually overflows the viewport,
    /// hiding the bottom fade at the end of scroll and top fade at the top.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnedCardsScrollCueController : MonoBehaviour
    {
        private ScrollRect _scroll;
        private Scrollbar _scrollbar;
        private GameObject _bottomFade;
        private GameObject _topFade;

        public void Bind(ScrollRect scroll, Scrollbar scrollbar, GameObject bottomFade, GameObject topFade = null)
        {
            if (_scroll != null) _scroll.onValueChanged.RemoveListener(HandleScrolled);
            _scroll = scroll;
            _scrollbar = scrollbar;
            _bottomFade = bottomFade;
            _topFade = topFade;
            if (_scroll != null) _scroll.onValueChanged.AddListener(HandleScrolled);
            Refresh();
        }

        private void OnDestroy()
        {
            if (_scroll != null) _scroll.onValueChanged.RemoveListener(HandleScrolled);
        }

        private void HandleScrolled(Vector2 _) => Refresh();

        public void Refresh()
        {
            if (_scroll == null || _scroll.viewport == null || _scroll.content == null) return;
            var viewportHeight = _scroll.viewport.rect.height;
            var contentHeight = _scroll.content.rect.height;
            var scrollable = viewportHeight > 1f && contentHeight > viewportHeight + 4f;
            var norm = _scroll.verticalNormalizedPosition;
            if (_scrollbar != null) _scrollbar.gameObject.SetActive(scrollable);
            if (_bottomFade != null) _bottomFade.SetActive(scrollable && norm > 0.02f);
            if (_topFade != null) _topFade.SetActive(scrollable && norm < 0.98f);
        }

        public static void ComputeVisibility(float contentHeight, float viewportHeight, float verticalNormalizedPos,
            out bool showScrollbar, out bool showBottomFade, out bool showTopFade)
        {
            showScrollbar = viewportHeight > 1f && contentHeight > viewportHeight + 4f;
            showBottomFade = showScrollbar && verticalNormalizedPos > 0.02f;
            showTopFade = showScrollbar && verticalNormalizedPos < 0.98f;
        }
    }
}
