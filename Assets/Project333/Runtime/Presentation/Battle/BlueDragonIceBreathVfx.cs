using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// BlueDragon end-of-turn straight-line Ice Breath VFX (6 frames, 896x224 each, 5376x224 sheet).
    /// Sweeps horizontally from BlueDragon's mouth across the opposing column (front and rear rows)
    /// to freeze opposing occupants. Projects across independent per-tile Canvases safely.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BlueDragonIceBreathVfx : MonoBehaviour
    {
        public const string SheetResourcePath = "Project333/Presentation/BlueDragon/BlueDragonIceBreathVfx";
        public const int FrameCount = 6;
        public const float FramesPerSecond = 11f;
        public const float DurationSeconds = FrameCount / FramesPerSecond;
        public const float ImpactDelaySeconds = 0.20f;

        // Normalized horizontal coordinates inside the 112x28 native art grid
        public const float Inlet = 3f / 112f;
        public const float FrontTarget = 52f / 112f;
        public const float RearTarget = 98f / 112f;
        public const float Aspect = 28f / 112f;

        // Matches BlueDragonWaterCannon's mouth origin on the rebuilt BlueDragon Attack.png (2026-12-21).
        public static readonly Vector2 MouthAnchor = new Vector2(0.90f, 0.38f);

        private static Sprite[] _frames;

        private Canvas _overlayCanvas;
        private RectTransform _root;
        private Image _stream;
        private TileTextView _sourceView;
        private TileTextView _frontView;
        private TileTextView _rearView;
        private float _startedAt;
        private bool _playing;

        internal bool IsPlaying => _playing;
        internal float RemainingDurationSeconds => _playing
            ? Mathf.Max(0f, DurationSeconds - (Time.unscaledTime - _startedAt)) : 0f;

        public static Sprite[] Frames
        {
            get
            {
                if (_frames == null)
                {
                    var tex = Resources.Load<Texture2D>(SheetResourcePath);
                    if (tex != null) _frames = SliceFrames(tex, FrameCount);
                }

                return _frames;
            }
        }

        internal static Sprite[] SliceFrames(Texture2D texture, int columns)
        {
            var frames = new Sprite[columns];
            var width = (float)texture.width / columns;
            var height = (float)texture.height;
            for (var i = 0; i < columns; i++)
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

            return frames;
        }

        internal float Play(
            BoardPresenter board,
            PlayerId casterOwnerId,
            PlayerId targetOwnerId,
            int targetColumn,
            int? preferredSourceRow = null)
        {
            Cancel();
            if (!isActiveAndEnabled || board == null ||
                targetColumn < 0 || targetColumn >= BoardState.ColumnCount ||
                (casterOwnerId != PlayerId.Player && casterOwnerId != PlayerId.AI) ||
                (targetOwnerId != PlayerId.Player && targetOwnerId != PlayerId.AI))
            {
                return 0f;
            }

            var frames = Frames;
            if (frames == null || frames.Length != FrameCount) return 0f;

            var sourceColumn = BoardState.ColumnCount - 1 - targetColumn;
            var sourceView = FindBlueDragonSourceView(board, casterOwnerId, sourceColumn, preferredSourceRow);
            var frontView = FindTileTextView(board, targetOwnerId, targetColumn, 0);
            var rearView = FindTileTextView(board, targetOwnerId, targetColumn, 1);
            if (sourceView == null || frontView == null || rearView == null) return 0f;

            var overlayCanvas = ResolveTileCanvas(frontView) ?? ResolveTileCanvas(sourceView);
            if (overlayCanvas == null || !overlayCanvas.isActiveAndEnabled) return 0f;

            _overlayCanvas = overlayCanvas;
            _sourceView = sourceView;
            _frontView = frontView;
            _rearView = rearView;

            EnsureOverlay(overlayCanvas);
            _root.gameObject.SetActive(true);
            var activeCanvas = _root.GetComponent<Canvas>();
            activeCanvas.overrideSorting = true;
            activeCanvas.sortingOrder = 4908;

            if (!UpdateLayout())
            {
                Cancel();
                return 0f;
            }

            // No combat sequence follows this cue, so the dragon must restore Idle itself.
            sourceView.PlayAttackAnimationThenIdle();

            _stream.sprite = frames[0];
            _stream.color = Color.white;
            _stream.gameObject.SetActive(true);

            _startedAt = Time.unscaledTime;
            _playing = true;
            return DurationSeconds;
        }

        internal void Cancel()
        {
            _playing = false;
            _sourceView = null;
            _frontView = null;
            _rearView = null;
            _overlayCanvas = null;
            if (_stream != null) _stream.gameObject.SetActive(false);
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!_playing) return;
            var frames = Frames;
            if (frames == null || frames.Length != FrameCount)
            {
                Cancel();
                return;
            }

            var elapsed = Mathf.Max(0f, Time.unscaledTime - _startedAt);
            if (elapsed >= DurationSeconds || !UpdateLayout())
            {
                Cancel();
                return;
            }

            var index = Mathf.Clamp(Mathf.FloorToInt(elapsed * FramesPerSecond), 0, FrameCount - 1);
            _stream.sprite = frames[index];
        }

        private void OnDisable()
        {
            Cancel();
        }

        private void OnDestroy()
        {
            Cancel();
            if (_root == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(_root.gameObject);
            else DestroyImmediate(_root.gameObject);
        }

        private void EnsureOverlay(Canvas canvas)
        {
            if (_root == null)
            {
                var root = new GameObject("BlueDragonIceBreathOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                root.SetActive(false);
                _root = (RectTransform)root.transform;
                var group = root.GetComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;

                var imgGo = new GameObject("BlueDragonIceBreathStream", typeof(RectTransform), typeof(Image));
                imgGo.transform.SetParent(_root, false);
                _stream = imgGo.GetComponent<Image>();
                _stream.raycastTarget = false;
                _stream.preserveAspect = false;
                _stream.rectTransform.anchorMin = _stream.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _stream.rectTransform.pivot = new Vector2(Inlet, 0.5f);
                _stream.gameObject.SetActive(false);
            }

            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
        }

        private bool UpdateLayout()
        {
            if (_root == null || _stream == null || _overlayCanvas == null || !_overlayCanvas.isActiveAndEnabled ||
                _sourceView == null || _frontView == null || _rearView == null ||
                _root.parent == null || !_root.parent.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (!TryGetSourceMouthLocalPoint(_sourceView, out var from) ||
                !TryGetTileTargetLocalPoint(_rearView, out var rear))
            {
                return false;
            }

            var delta = rear - from;
            var distance = delta.magnitude;
            if (distance < 1f) return false;

            var dir = delta / distance;
            var length = Mathf.Max(96f, distance / (RearTarget - Inlet));
            var height = Mathf.Max(48f, length * Aspect);
            var angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            var rt = _stream.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(Inlet, 0.5f);
            rt.localPosition = new Vector3(from.x, from.y, 0f);
            rt.sizeDelta = new Vector2(length, height);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            rt.localScale = new Vector3(1f, dir.x < 0f ? -1f : 1f, 1f);
            return true;
        }

        private bool TryGetSourceMouthLocalPoint(TileTextView view, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            if (view == null) return false;

            Vector3 worldPoint;
            Canvas sourceCanvas;
            if (!string.IsNullOrEmpty(view.VisualRuntimeId) && view.OccupantVisualRoot != null &&
                view.OccupantVisualRoot.gameObject.activeInHierarchy)
            {
                worldPoint = view.GetVisualNormalizedWorldPosition(MouthAnchor);
                sourceCanvas = view.GetVisualRootCanvas() ?? ResolveTileCanvas(view);
            }
            else
            {
                var anchor = view.ActiveEffectButtonAnchor ?? view.transform as RectTransform;
                if (anchor == null) return false;
                worldPoint = anchor.TransformPoint(anchor.rect.center);
                sourceCanvas = ResolveTileCanvas(view);
            }

            return TryProjectPoint(sourceCanvas, worldPoint, out localPoint);
        }

        private bool TryGetTileTargetLocalPoint(TileTextView view, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            if (view == null) return false;

            // Occupied tiles use the shared visual impact point; empty tiles fall back to their tile anchor center.
            Vector3 worldPoint;
            Canvas sourceCanvas;
            if (!string.IsNullOrEmpty(view.VisualRuntimeId) && view.OccupantVisualRoot != null &&
                view.OccupantVisualRoot.gameObject.activeInHierarchy)
            {
                worldPoint = view.GetVisualImpactWorldPosition();
                sourceCanvas = view.GetVisualRootCanvas() ?? ResolveTileCanvas(view);
            }
            else
            {
                var anchor = view.ActiveEffectButtonAnchor ?? view.transform as RectTransform;
                if (anchor == null) return false;
                worldPoint = anchor.TransformPoint(anchor.rect.center);
                sourceCanvas = ResolveTileCanvas(view);
            }

            return TryProjectPoint(sourceCanvas, worldPoint, out localPoint);
        }

        private bool TryProjectPoint(Canvas sourceCanvas, Vector3 worldPoint, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            if (_root == null || _overlayCanvas == null) return false;
            var sourceRoot = sourceCanvas != null ? sourceCanvas.rootCanvas : null;
            if (sourceRoot == null || sourceRoot == _overlayCanvas)
            {
                localPoint = _root.InverseTransformPoint(worldPoint);
                return true;
            }

            var sourceCamera = sourceRoot.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : (sourceRoot.worldCamera != null ? sourceRoot.worldCamera : Camera.main);
            var overlayCamera = _overlayCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : (_overlayCanvas.worldCamera != null ? _overlayCanvas.worldCamera : Camera.main);
            var screenPoint = RectTransformUtility.WorldToScreenPoint(sourceCamera, worldPoint);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPoint, overlayCamera, out localPoint);
        }

        private static Canvas ResolveTileCanvas(TileTextView view)
        {
            if (view == null) return null;
            var anchor = view.ActiveEffectButtonAnchor ?? view.transform as RectTransform;
            var tileCanvas = anchor != null ? anchor.GetComponentInParent<Canvas>(true) : null;
            if (tileCanvas == null) tileCanvas = view.GetVisualRootCanvas();
            if (tileCanvas == null) tileCanvas = view.GetComponentInParent<Canvas>(true);
            return tileCanvas != null ? tileCanvas.rootCanvas : null;
        }

        private static TileTextView FindBlueDragonSourceView(BoardPresenter board, PlayerId ownerId, int column, int? preferredRow)
        {
            if (preferredRow.HasValue)
            {
                var preferred = FindTileTextView(board, ownerId, column, preferredRow.Value);
                if (preferred != null) return preferred;
            }

            var front = FindTileTextView(board, ownerId, column, 0);
            if (front != null && !string.IsNullOrEmpty(front.VisualRuntimeId)) return front;
            var rear = FindTileTextView(board, ownerId, column, 1);
            if (rear != null && !string.IsNullOrEmpty(rear.VisualRuntimeId)) return rear;
            return front ?? rear;
        }

        private static TileTextView FindTileTextView(BoardPresenter board, PlayerId ownerId, int column, int row)
        {
            var tiles = ownerId == PlayerId.Player ? board.PlayerTileViews : board.AITileViews;
            if (tiles == null) return null;
            foreach (var tile in tiles)
            {
                if (tile != null && tile.OwnerId == ownerId &&
                    tile.Coord.Column == column && tile.Coord.Row == row)
                {
                    return tile.GetComponent<TileTextView>();
                }
            }

            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            if (_frames == null) return;
            foreach (var frame in _frames)
            {
                if (frame == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(frame);
                else DestroyImmediate(frame);
            }

            _frames = null;
        }
    }
}
