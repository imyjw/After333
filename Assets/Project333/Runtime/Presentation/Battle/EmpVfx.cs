using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Transient opponent-battlefield-center EMP detonation overlay. Battle services remain authoritative.
    public sealed class EmpVfx : MonoBehaviour
    {
        public const string SheetResourcePath = "Project333/Presentation/Emp/EmpExplosionSheet";
        public const int FrameCount = 8;
        public const float FramesPerSecond = 12f;
        public const float DurationSeconds = FrameCount / FramesPerSecond;
        public const float FieldSizeMultiplier = 1.25f;

        private readonly Vector3[] _corners = new Vector3[4];
        private RectTransform[] _anchors;
        private RectTransform _root;
        private RectTransform _canvasRect;
        private Image _image;
        private float _startedAt;
        private bool _playing;

        public static IReadOnlyList<Sprite> ImpactFrames =>
            SangunClawSlashVfx.GetFrames(SheetResourcePath, FrameCount);

        public RectTransform OverlayRoot => _root;
        public Image BurstImage => _image;
        public bool IsPlaying => _playing;

        public float Play(BoardPresenter board, PlayerId casterOwnerId)
        {
            Cancel();
            if (!isActiveAndEnabled || board == null) return 0f;
            var tiles = casterOwnerId == PlayerId.Player ? board.AITileViews : board.PlayerTileViews;
            if (!ResolveAnchors(tiles, out var canvas)) return 0f;
            var frames = ImpactFrames;
            if (frames == null || frames.Count != FrameCount) return 0f;
            EnsureOverlay(canvas);
            if (!UpdateLayout())
            {
                Cancel();
                return 0f;
            }

            _startedAt = Time.unscaledTime;
            _playing = true;
            _image.color = Color.white;
            _image.sprite = frames[0];
            _root.gameObject.SetActive(true);
            var overlayCanvas = _root.GetComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 4907;
            return DurationSeconds;
        }

        private bool ResolveAnchors(TileView[] tiles, out Canvas canvas)
        {
            canvas = null;
            if (tiles == null || tiles.Length == 0) return false;
            _anchors = new RectTransform[tiles.Length];
            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                if (tile == null) continue;
                var view = tile.GetComponent<TileTextView>();
                var anchor = view != null ? view.ActiveEffectButtonAnchor : tile.transform as RectTransform;
                if (anchor == null) continue;
                _anchors[i] = anchor;
                if (canvas == null)
                {
                    var tileCanvas = anchor.GetComponentInParent<Canvas>(true);
                    if (tileCanvas == null && view != null) tileCanvas = view.GetVisualRootCanvas();
                    canvas = tileCanvas == null ? null : tileCanvas.rootCanvas;
                }
            }

            return canvas != null && canvas.transform is RectTransform;
        }

        private void EnsureOverlay(Canvas canvas)
        {
            _canvasRect = (RectTransform)canvas.transform;
            if (_root == null)
            {
                var root = new GameObject("EmpOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                root.SetActive(false);
                _root = root.GetComponent<RectTransform>();
                var effectCanvas = root.GetComponent<Canvas>();
                effectCanvas.overrideSorting = true;
                effectCanvas.sortingOrder = 4907;
                var group = root.GetComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;
                _image = new GameObject("EmpBurst", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                _image.rectTransform.SetParent(_root, false);
                _image.rectTransform.anchorMin = _image.rectTransform.anchorMax = Vector2.one * 0.5f;
                _image.rectTransform.pivot = Vector2.one * 0.5f;
                _image.preserveAspect = true;
                _image.raycastTarget = false;
            }

            _root.SetParent(_canvasRect, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
        }

        private bool UpdateLayout()
        {
            if (_root == null || _canvasRect == null || !_canvasRect.gameObject.activeInHierarchy) return false;
            var minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            var found = false;
            foreach (var anchor in _anchors)
            {
                if (anchor == null || !anchor.gameObject.activeInHierarchy) continue;
                anchor.GetWorldCorners(_corners);
                for (var i = 0; i < _corners.Length; i++)
                {
                    var point = (Vector2)_root.InverseTransformPoint(_corners[i]);
                    minimum = Vector2.Min(minimum, point);
                    maximum = Vector2.Max(maximum, point);
                }
                found = true;
            }

            if (!found) return false;
            var center = (minimum + maximum) * 0.5f;
            var fieldSize = maximum - minimum;
            var size = Mathf.Max(140f, Mathf.Min(fieldSize.x, fieldSize.y) * FieldSizeMultiplier);
            _image.rectTransform.localPosition = new Vector3(center.x, center.y, 0f);
            _image.rectTransform.sizeDelta = Vector2.one * size;
            return true;
        }

        private void LateUpdate()
        {
            if (!_playing) return;
            var elapsed = Mathf.Max(0f, Time.unscaledTime - _startedAt);
            var frames = ImpactFrames;
            if (elapsed >= DurationSeconds || frames == null || frames.Count == 0 || !UpdateLayout())
            {
                Cancel();
                return;
            }

            var index = Mathf.Min(frames.Count - 1, Mathf.FloorToInt(elapsed * FramesPerSecond));
            _image.sprite = frames[index];
        }

        public void Cancel()
        {
            _playing = false;
            _anchors = null;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            if (_root == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(_root.gameObject);
            else DestroyImmediate(_root.gameObject);
        }
    }
}
