using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // Start-screen connection state shown while a saved login is restored or the
    // server cannot be reached (2026-12-08). It blocks the menu underneath; the
    // settings gear (sorting 30000) stays usable so the player can still quit.
    [DisallowMultipleComponent]
    public sealed class StartConnectionOverlay : MonoBehaviour
    {
        public const string ObjectName = "StartConnectionOverlayCanvas";
        public const float DefaultShowDelaySeconds = 0.35f;
        private const float DotIntervalSeconds = 0.45f;

        private Canvas _canvas;
        private Image _backdrop;
        private Image _panel;
        private Text _titleText;
        private Text _detailText;
        private string _title = string.Empty;
        private bool _animateDots;
        private bool _requested;
        private float _requestedSince;
        private float _showDelay;
        private int _dotCount;
        private float _nextDotAt;

        public bool IsRequested => _requested;
        public bool IsShowing => _canvas != null && _canvas.enabled;
        public string TitleText => _titleText == null ? string.Empty : _titleText.text;
        public string DetailText => _detailText == null ? string.Empty : _detailText.text;

        public static StartConnectionOverlay EnsureUnder(Transform parent)
        {
            if (parent == null) return null;
            var existing = parent.Find(ObjectName);
            var overlay = existing != null ? existing.GetComponent<StartConnectionOverlay>() : null;
            if (overlay == null)
            {
                var root = existing != null
                    ? existing.gameObject
                    : new GameObject(ObjectName, typeof(RectTransform));
                root.transform.SetParent(parent, false);
                overlay = root.AddComponent<StartConnectionOverlay>();
            }

            overlay.EnsureVisuals();
            return overlay;
        }

        public void Show(string title, string detail, bool animateDots, float showDelay = DefaultShowDelaySeconds)
        {
            EnsureVisuals();
            if (!_requested)
            {
                _requested = true;
                _requestedSince = Time.unscaledTime;
                _showDelay = Mathf.Max(0f, showDelay);
            }

            _title = title ?? string.Empty;
            _animateDots = animateDots;
            _detailText.text = detail ?? string.Empty;
            ApplyTitle();
            ApplyVisibility();
        }

        public void Hide()
        {
            _requested = false;
            if (_canvas != null) _canvas.enabled = false;
            if (_backdrop != null) _backdrop.raycastTarget = false;
        }

        private void Update()
        {
            if (!_requested) return;
            ApplyVisibility();
            if (_animateDots && Time.unscaledTime >= _nextDotAt)
            {
                _dotCount = (_dotCount + 1) % 4;
                _nextDotAt = Time.unscaledTime + DotIntervalSeconds;
                ApplyTitle();
            }
        }

        private void ApplyVisibility()
        {
            // A fast restore finishes before the delay, so the menu does not flash a dialog.
            var visible = _requested && Time.unscaledTime - _requestedSince >= _showDelay;
            _canvas.enabled = visible;
            // Input is blocked from the first frame of the request, even before it is drawn.
            _backdrop.raycastTarget = _requested;
        }

        private void ApplyTitle()
        {
            _titleText.text = _animateDots ? _title + new string('.', _dotCount) : _title;
        }

        private void EnsureVisuals()
        {
            if (_canvas != null && _backdrop != null && _panel != null && _titleText != null && _detailText != null)
                return;

            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            // Same layer as the login gate; the two are never requested together.
            _canvas.sortingOrder = AccountLoginGateView.SortingOrder;
            _canvas.enabled = false;
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            // Extends past the safe area so cutout strips are dimmed too.
            _backdrop = CreateImage("Backdrop", transform, new Vector2(-0.5f, -0.5f), new Vector2(1.5f, 1.5f));
            _backdrop.color = new Color(0f, 0f, 0f, 0.55f);
            _backdrop.raycastTarget = false;

            _panel = CreateImage("Panel", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _panel.rectTransform.sizeDelta = new Vector2(720f, 230f);
            NoticeTheme.Panel(_panel, true);

            _titleText = CreateText("TitleText", _panel.transform, new Vector2(0f, 0.52f), new Vector2(1f, 0.92f));
            NoticeTheme.Text(_titleText, 34);
            _detailText = CreateText("DetailText", _panel.transform, new Vector2(0f, 0.08f), new Vector2(1f, 0.52f));
            NoticeTheme.Text(_detailText, 24);
            _detailText.color = new Color(0.78f, 0.84f, 0.9f, 1f);
            // A long cached notice shrinks instead of spilling out of the panel.
            _detailText.resizeTextForBestFit = true;
            _detailText.resizeTextMinSize = 16;
            _detailText.resizeTextMaxSize = 24;
            _detailText.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static Image CreateImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var existing = parent.Find(name);
            var image = existing != null ? existing.GetComponent<Image>() : null;
            if (image != null) return image;
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go.GetComponent<Image>();
        }

        private static Text CreateText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var existing = parent.Find(name);
            var text = existing != null ? existing.GetComponent<Text>() : null;
            if (text != null) return text;
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(28f, 0f);
            rect.offsetMax = new Vector2(-28f, 0f);
            return go.GetComponent<Text>();
        }
    }
}
