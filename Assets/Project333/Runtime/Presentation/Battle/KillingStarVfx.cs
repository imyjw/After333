using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// 천살성 (KillingStar) cast cue on the target unit or master:
    /// a crimson Killing Star descends into the target and erupts into swirling blood-crimson
    /// demonic flames as Berserker is granted. Presentation only; never modifies battle state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KillingStarVfx : MonoBehaviour
    {
        public const string SheetResourcePath = "Project333/SpellEffects/KillingStar/KillingStarSheet";
        public const int FrameCount = 8;
        public const float FramesPerSecond = 11f;
        public const float AnimationDurationSeconds = FrameCount / FramesPerSecond;
        public const float FadeDurationSeconds = 0.12f;
        public const float DurationSeconds = AnimationDurationSeconds + FadeDurationSeconds;

        private static Sprite[] s_frames;

        private TileTextView _view;
        private TileView _tile;
        private Image _bodyImage;
        private Image _image;
        private RectTransform _root;
        private string _runtimeId;
        private float _startedAt;
        private bool _playing;

        internal bool IsPlaying => _playing;

        public static Sprite[] LoadFramesForTests() => LoadFrames() ? s_frames : Array.Empty<Sprite>();

        internal float Play(TileTextView view, string runtimeId)
        {
            Cancel();
            if (!isActiveAndEnabled || view == null || !view.isActiveAndEnabled ||
                string.IsNullOrEmpty(runtimeId) || view.VisualRuntimeId != runtimeId)
            {
                return 0f;
            }

            _view = view;
            _tile = view.GetComponent<TileView>();
            _runtimeId = runtimeId;
            _bodyImage = view.OccupantVisualImage;
            if (!HasCurrentVisibleTarget())
            {
                Cancel();
                return 0f;
            }

            var canvas = view.GetVisualRootCanvas();
            if (canvas == null || !canvas.isActiveAndEnabled || !LoadFrames())
            {
                Cancel();
                return 0f;
            }

            EnsureOverlay(canvas.rootCanvas);
            _root.gameObject.SetActive(true);
            var overlay = _root.GetComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 4908;

            if (!UpdateLayout())
            {
                Cancel();
                return 0f;
            }

            _startedAt = Time.unscaledTime;
            _playing = true;
            _image.sprite = s_frames[0];
            _image.color = Color.white;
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

        private static bool LoadFrames()
        {
            if (s_frames != null && s_frames.Length == FrameCount && s_frames[0] != null) return true;
            var texture = Resources.Load<Texture2D>(SheetResourcePath);
            if (texture == null || texture.width < FrameCount || texture.height <= 0) return false;

            var frames = new Sprite[FrameCount];
            var width = (float)texture.width / FrameCount;
            var height = (float)texture.height;
            for (var i = 0; i < FrameCount; i++)
            {
                frames[i] = Sprite.Create(
                    texture,
                    new Rect(i * width, 0f, width, height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect);
                frames[i].name = texture.name + "_" + i;
                frames[i].hideFlags = HideFlags.DontSave;
            }

            s_frames = frames;
            return true;
        }

        private void EnsureOverlay(Canvas canvas)
        {
            if (_root == null)
            {
                var host = new GameObject("KillingStarOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                host.SetActive(false);
                _root = host.GetComponent<RectTransform>();
                var group = host.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                _image = new GameObject("KillingStarCue", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                _image.rectTransform.SetParent(_root, false);
                _image.raycastTarget = false;
                _image.preserveAspect = false;
                _image.rectTransform.anchorMin = _image.rectTransform.anchorMax = Vector2.one * 0.5f;
                _image.rectTransform.pivot = Vector2.one * 0.5f;
            }

            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
            var overlay = _root.GetComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 4908;
        }

        private bool UpdateLayout()
        {
            if (!HasCurrentVisibleTarget() || _root == null || _root.parent == null ||
                !_root.parent.gameObject.activeInHierarchy || _root.rect.width <= 0f || _root.rect.height <= 0f)
            {
                return false;
            }

            var bottomLeft = (Vector2)_root.InverseTransformPoint(_view.GetVisualNormalizedWorldPosition(Vector2.zero));
            var bottomRight = (Vector2)_root.InverseTransformPoint(_view.GetVisualNormalizedWorldPosition(Vector2.right));
            var side = Vector2.Distance(bottomLeft, bottomRight);
            if (side < 1f) return false;

            var center = _root.InverseTransformPoint(_view.GetVisualNormalizedWorldPosition(Vector2.one * 0.5f));
            _image.rectTransform.localPosition = new Vector3(center.x, center.y, 0f);
            _image.rectTransform.sizeDelta = Vector2.one * side;
            _image.rectTransform.localScale = Vector3.one;
            _image.rectTransform.localRotation = Quaternion.identity;
            return true;
        }

        private void LateUpdate()
        {
            if (!_playing) return;
            var age = Mathf.Max(0f, Time.unscaledTime - _startedAt);
            if (age >= DurationSeconds)
            {
                Cancel();
                return;
            }

            if (!UpdateLayout())
            {
                Cancel();
                return;
            }

            _image.sprite = s_frames[Mathf.Min(FrameCount - 1, Mathf.FloorToInt(age * FramesPerSecond))];
            var alpha = age < AnimationDurationSeconds
                ? 1f
                : Mathf.Clamp01((DurationSeconds - age) / FadeDurationSeconds);
            _image.color = new Color(1f, 1f, 1f, alpha);
        }

        internal void Cancel()
        {
            _playing = false;
            _view = null;
            _tile = null;
            _bodyImage = null;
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            if (s_frames == null) return;
            foreach (var frame in s_frames)
            {
                if (frame == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(frame);
                else DestroyImmediate(frame);
            }

            s_frames = null;
        }
    }
}
