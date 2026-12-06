using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // 비급:흡성대법 cast cue on the target unit or master (2026-11-28): a violet sigil forms at its feet, qi streams
    // spiral into the body, a crimson implosion, then a crimson ring and blood drops for the granted 흡혈.
    // A successful cast cue only: no persistent object or battle-state writes. The 64 px sheet cell is laid over
    // the target's visual cell (same grain and feet line as unit sprites). Sheet from
    // Tools/Art/PixelStyle/Vfx/StarAbsorbing/star_absorbing_vfx.py.
    public sealed class StarAbsorbingTomeVfx : MonoBehaviour
    {
        public const string FramesResourcePath = "Project333/SpellEffects/StarAbsorbingTome/Absorb";
        public const int FrameCount = 10;
        public const float FramesPerSecond = 12f;
        public const float AnimationDurationSeconds = FrameCount / FramesPerSecond;
        public const float FadeDurationSeconds = .12f;
        public const float DurationSeconds = AnimationDurationSeconds + FadeDurationSeconds;
        private static Sprite[] s_frames;
        private TileTextView _view;
        private TileView _tile;
        private Image _bodyImage, _image;
        private RectTransform _root;
        private string _runtimeId;
        private float _startedAt;
        private bool _playing;
        internal bool IsPlaying => _playing;

        internal float Play(TileTextView view, string runtimeId)
        {
            Cancel();
            if (!isActiveAndEnabled || view == null || !view.isActiveAndEnabled ||
                string.IsNullOrEmpty(runtimeId) || view.VisualRuntimeId != runtimeId) return 0f;
            _view = view; _tile = view.GetComponent<TileView>(); _runtimeId = runtimeId;
            _bodyImage = view.OccupantVisualImage;
            if (!HasCurrentVisibleTarget()) { Cancel(); return 0f; }
            var canvas = view.GetVisualRootCanvas();
            if (canvas == null || !canvas.isActiveAndEnabled || !LoadFrames()) { Cancel(); return 0f; }
            EnsureOverlay(canvas.rootCanvas);
            if (!UpdateLayout()) { Cancel(); return 0f; }
            _startedAt = Time.unscaledTime; _playing = true;
            _image.sprite = s_frames[0]; _image.color = Color.white;
            _root.gameObject.SetActive(true);
            // Unity resets nested Canvas sorting on parenting and activation.
            var overlay = _root.GetComponent<Canvas>(); overlay.overrideSorting = true; overlay.sortingOrder = 4908;
            return DurationSeconds;
        }

        private bool HasCurrentVisibleTarget()
        {
            var occupant = _tile == null ? null : _tile.CurrentOccupant;
            return _view != null && _view.isActiveAndEnabled && !_view.IsDeathPresentation &&
                _tile != null && _tile.CurrentOccupantRuntimeId == _runtimeId &&
                _view.VisualRuntimeId == _runtimeId && occupant != null && occupant.IsAlive &&
                (occupant.Kind == OccupantKind.Unit || occupant.Kind == OccupantKind.Master) &&
                !occupant.IsSealbound &&
                !(occupant.OwnerId == PlayerId.AI && occupant.IsHiding) &&
                _bodyImage != null && _bodyImage.isActiveAndEnabled && _bodyImage.sprite != null;
        }

        public static Sprite[] LoadFramesForTests() => LoadFrames() ? s_frames : Array.Empty<Sprite>();

        private static bool LoadFrames()
        {
            if (s_frames != null && s_frames.Length == FrameCount && s_frames[0] != null) return true;
            s_frames = Resources.LoadAll<Sprite>(FramesResourcePath);
            Array.Sort(s_frames, (a, b) => FrameIndex(a).CompareTo(FrameIndex(b)));
            return s_frames.Length == FrameCount;
        }

        private static int FrameIndex(Sprite sprite)
        {
            var name = sprite.name;
            var underscore = name.LastIndexOf('_');
            return underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out var index) ? index : 0;
        }

        private void EnsureOverlay(Canvas canvas)
        {
            if (_root == null)
            {
                var host = new GameObject("StarAbsorbingTomeOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                host.SetActive(false); _root = host.GetComponent<RectTransform>();
                var group = host.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
                _image = new GameObject("StarAbsorbingTomeCue", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                _image.rectTransform.SetParent(_root, false); _image.raycastTarget = false; _image.preserveAspect = false;
                _image.rectTransform.anchorMin = _image.rectTransform.anchorMax = Vector2.one * .5f;
                _image.rectTransform.pivot = Vector2.one * .5f;
            }
            _root.SetParent(canvas.transform, false); _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
            var overlay = _root.GetComponent<Canvas>(); overlay.overrideSorting = true; overlay.sortingOrder = 4908;
        }

        private bool UpdateLayout()
        {
            if (!HasCurrentVisibleTarget() || _root == null || _root.parent == null ||
                !_root.parent.gameObject.activeInHierarchy || _root.rect.width <= 0 || _root.rect.height <= 0) return false;
            // Cover the target's visual cell exactly; the overlay never inherits occupant scale or mirroring.
            var bottomLeft = (Vector2)_root.InverseTransformPoint(_view.GetVisualNormalizedWorldPosition(Vector2.zero));
            var bottomRight = (Vector2)_root.InverseTransformPoint(_view.GetVisualNormalizedWorldPosition(Vector2.right));
            var side = Vector2.Distance(bottomLeft, bottomRight);
            if (side < 1f) return false;
            _image.rectTransform.anchoredPosition = _root.InverseTransformPoint(_view.GetVisualNormalizedWorldPosition(Vector2.one * .5f));
            _image.rectTransform.sizeDelta = Vector2.one * side;
            _image.rectTransform.localScale = Vector3.one;
            _image.rectTransform.localRotation = Quaternion.identity;
            return true;
        }

        private void LateUpdate()
        {
            if (!_playing) return;
            var age = Mathf.Max(0f, Time.unscaledTime - _startedAt);
            if (age >= DurationSeconds) { Cancel(); return; }
            if (!UpdateLayout()) { Cancel(); return; }
            _image.sprite = s_frames[Mathf.Min(FrameCount - 1, Mathf.FloorToInt(age * FramesPerSecond))];
            var alpha = age < AnimationDurationSeconds ? 1f : Mathf.Clamp01((DurationSeconds - age) / FadeDurationSeconds);
            _image.color = new Color(1f, 1f, 1f, alpha);
        }

        internal void Cancel()
        {
            _playing = false; _view = null; _tile = null; _bodyImage = null; _runtimeId = null;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            if (_root != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_root.gameObject);
                else DestroyImmediate(_root.gameObject);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { s_frames = null; }
    }
}
