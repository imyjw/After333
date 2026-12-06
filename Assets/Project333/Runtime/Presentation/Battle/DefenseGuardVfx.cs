using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Transient translucent sky-blue shield barrier overlay played when defense-specialized
    // summons (such as Shieldbearer) take damage directly or intercept rear-row damage.
    public sealed class DefenseGuardVfx : MonoBehaviour
    {
        public const string SheetResourcePath = "Project333/Presentation/Common/DefenseGuardSheet";
        public const string ShieldbearerCardId = "Shieldbearer";
        public const int FrameCount = 6;
        public const float FramesPerSecond = 13f;
        public const float DurationSeconds = FrameCount / FramesPerSecond;
        public const float TileSizeMultiplier = 0.88f;

        private TileTextView _target;
        private string _runtimeId;
        private RectTransform _root;
        private Image _image;
        private float _startedAt;
        private bool _playing;

        public static bool UsesDefenseGuardVfx(string cardId)
        {
            return string.Equals(cardId, ShieldbearerCardId, StringComparison.Ordinal);
        }

        public static IReadOnlyList<Sprite> Frames =>
            SangunClawSlashVfx.GetFrames(SheetResourcePath, FrameCount);

        public RectTransform OverlayRoot => _root;
        public Image ShieldImage => _image;
        public bool IsPlaying => _playing;

        public float Play(TileTextView target)
        {
            Cancel();
            if (!isActiveAndEnabled || target == null || !target.isActiveAndEnabled || target.IsDeathPresentation)
            {
                return 0f;
            }

            var frames = Frames;
            if (frames == null || frames.Count != FrameCount)
            {
                return 0f;
            }

            var canvas = target.GetVisualRootCanvas();
            if (canvas == null || !canvas.isActiveAndEnabled)
            {
                return 0f;
            }

            _target = target;
            _runtimeId = target.VisualRuntimeId;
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
            overlayCanvas.sortingOrder = 4908;
            return DurationSeconds;
        }

        private void EnsureOverlay(Canvas canvas)
        {
            var canvasRect = canvas.transform as RectTransform;
            if (_root == null)
            {
                var rootObject = new GameObject("DefenseGuardOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                rootObject.SetActive(false);
                _root = rootObject.GetComponent<RectTransform>();
                var effectCanvas = rootObject.GetComponent<Canvas>();
                effectCanvas.overrideSorting = true;
                effectCanvas.sortingOrder = 4908;
                var group = rootObject.GetComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;

                _image = new GameObject("DefenseGuardShield", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                _image.rectTransform.SetParent(_root, false);
                _image.rectTransform.anchorMin = _image.rectTransform.anchorMax = Vector2.one * 0.5f;
                _image.rectTransform.pivot = Vector2.one * 0.5f;
                _image.preserveAspect = true;
                _image.raycastTarget = false;
            }

            if (canvasRect != null && _root.parent != canvasRect)
            {
                _root.SetParent(canvasRect, false);
            }

            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
        }

        private bool UpdateLayout()
        {
            if (_root == null || _target == null || !_target.isActiveAndEnabled || _target.IsDeathPresentation)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(_runtimeId) && _target.VisualRuntimeId != _runtimeId)
            {
                return false;
            }

            var tileWidth = Vector3.Distance(
                _root.InverseTransformPoint(_target.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(_target.GetVisualNormalizedWorldPosition(Vector2.right)));
            tileWidth = Mathf.Max(80f, tileWidth);

            var impactLocal = _root.InverseTransformPoint(_target.GetVisualImpactWorldPosition());
            // Center the translucent shield slightly above the lowered hit anchor so it frames the unit's body cleanly.
            var shieldPosition = new Vector3(impactLocal.x, impactLocal.y + tileWidth * 0.12f, 0f);
            var size = Mathf.Max(92f, tileWidth * TileSizeMultiplier);

            _image.rectTransform.localPosition = shieldPosition;
            _image.rectTransform.sizeDelta = Vector2.one * size;
            return true;
        }

        private void LateUpdate()
        {
            if (!_playing) return;
            var elapsed = Mathf.Max(0f, Time.unscaledTime - _startedAt);
            var frames = Frames;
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
            _target = null;
            _runtimeId = null;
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
