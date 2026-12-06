using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Transient RPG-7 launch, straight-line rocket flight, and impact explosion VFX for Allah's Wand ("RPG").
    /// Spawns the launcher at screen horizontal center on the target's Y-axis pointing toward the target,
    /// fires a rocket straight into the target, and plays the 8-frame detonation on impact.
    /// Combat packets and legality remain gateway-owned.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RpgLauncherVfx : MonoBehaviour
    {
        public const string CardId = "RPG";
        public const string EffectId = "rpg";

        public const string LauncherSheetResourcePath = "Project333/Presentation/Rpg/RpgLauncherSheet";
        public const string RocketSheetResourcePath = "Project333/Presentation/Rpg/RpgRocketSheet";
        public const string ExplosionSheetResourcePath = "Project333/Presentation/Rpg/RpgExplosionSheet";

        public const int LauncherFrameCount = 4;
        public const int RocketFrameCount = 4;
        public const int ExplosionFrameCount = 8;

        public const float LauncherFadeInSeconds = 0.08f;
        public const float LauncherAimHoldSeconds = 0.24f;
        public const float RocketFlightSeconds = 0.32f;
        public const float ImpactDelaySeconds = LauncherAimHoldSeconds + RocketFlightSeconds;
        public const float RocketFramesPerSecond = 18f;
        public const float ExplosionFramesPerSecond = 14f;
        public const float ExplosionDurationSeconds = ExplosionFrameCount / ExplosionFramesPerSecond;
        public const float DurationSeconds = ImpactDelaySeconds + ExplosionDurationSeconds;

        // Native art alignment from rpg_launcher_vfx.py (128x64 launcher cell, 64x64 rocket cell):
        // Launcher center = x 64; rocket cell origin offset = +63 => rocket center = x 95 (+31/64 * unitSize).
        // Rocket nose tip = x 58 in 64x64 cell (+26/64 * unitSize ahead of rocket center).
        private const float RocketSpawnCenterOffsetRatio = 31f / 64f;
        private const float RocketNoseOffsetRatio = 26f / 64f;
        private const float UnitSizeTileScale = 1.45f;
        private const float MinUnitSize = 110f;
        private const float MaxUnitSize = 220f;
        private const float ExplosionSizeMultiplier = 1.25f;
        private const int OverlaySortingOrder = 4908;

        private readonly Vector3[] _corners = new Vector3[4];
        private BoardPresenter _board;
        private TileView _targetTile;
        private RectTransform _targetAnchor;
        private Canvas _targetCanvas;
        private Canvas _overlayRootCanvas;
        private RectTransform _root;
        private Image _launcherImage;
        private Image _rocketImage;
        private Image _explosionImage;

        private PlayerId _targetOwnerId;
        private TileCoord _targetCoord;
        private float _screenCenterX;
        private Vector2 _targetCenter;
        private float _facingSign = 1f;
        private float _unitSize = 140f;
        private float _rocketStartX;
        private float _rocketImpactX;

        private float _startedAt;
        private float _impactStartedAt;
        private float _endsAt;
        private bool _playing;
        private bool _hasImpacted;

        public static IReadOnlyList<Sprite> LauncherFrames =>
            SangunClawSlashVfx.GetFrames(LauncherSheetResourcePath, LauncherFrameCount);

        public static IReadOnlyList<Sprite> RocketFrames =>
            SangunClawSlashVfx.GetFrames(RocketSheetResourcePath, RocketFrameCount);

        public static IReadOnlyList<Sprite> ExplosionFrames =>
            SangunClawSlashVfx.GetFrames(ExplosionSheetResourcePath, ExplosionFrameCount);

        public RectTransform OverlayRoot => _root;
        public Image LauncherImage => _launcherImage;
        public Image RocketImage => _rocketImage;
        public Image ExplosionImage => _explosionImage;
        public bool IsPlaying => _playing;
        public bool HasImpacted => _hasImpacted;
        public float FacingDirection => _facingSign;
        public float RemainingDurationSeconds => _playing ? Mathf.Max(0f, _endsAt - Time.unscaledTime) : 0f;

        public float Play(BoardPresenter board, PlayerId targetOwnerId, TileCoord targetCoord)
        {
            Cancel();
            if (!isActiveAndEnabled || board == null) return 0f;
            if (!ResolveTargetAnchor(board, targetOwnerId, targetCoord, out var overlayCanvas)) return 0f;

            var launcherFrames = LauncherFrames;
            var rocketFrames = RocketFrames;
            var explosionFrames = ExplosionFrames;
            if (launcherFrames == null || launcherFrames.Count != LauncherFrameCount ||
                rocketFrames == null || rocketFrames.Count != RocketFrameCount ||
                explosionFrames == null || explosionFrames.Count != ExplosionFrameCount)
            {
                return 0f;
            }

            _board = board;
            _targetOwnerId = targetOwnerId;
            _targetCoord = targetCoord;
            _overlayRootCanvas = overlayCanvas;
            EnsureOverlay(overlayCanvas);
            if (!UpdateLayout())
            {
                Cancel();
                return 0f;
            }

            _startedAt = Time.unscaledTime;
            _impactStartedAt = 0f;
            _endsAt = _startedAt + DurationSeconds;
            _hasImpacted = false;
            _playing = true;
            _root.gameObject.SetActive(true);
            var canvas = _root.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = OverlaySortingOrder;

            ApplyVisualAtElapsed(0f, launcherFrames, rocketFrames, explosionFrames);
            return DurationSeconds;
        }

        public bool TryBeginImpact()
        {
            if (!_playing || !isActiveAndEnabled || _board == null || !UpdateLayout())
            {
                Cancel();
                return false;
            }

            if (_hasImpacted) return true;
            var explosionFrames = ExplosionFrames;
            if (explosionFrames == null || explosionFrames.Count != ExplosionFrameCount)
            {
                Cancel();
                return false;
            }

            _hasImpacted = true;
            _impactStartedAt = Time.unscaledTime;
            _endsAt = Mathf.Max(_endsAt, _impactStartedAt + ExplosionDurationSeconds);
            _launcherImage.enabled = false;
            _rocketImage.enabled = false;
            _explosionImage.enabled = true;
            _explosionImage.color = Color.white;
            _explosionImage.sprite = explosionFrames[0];
            _explosionImage.rectTransform.localPosition = new Vector3(_targetCenter.x, _targetCenter.y, 0f);
            return true;
        }

        public void EvaluateAtElapsedForTest(float elapsedSeconds)
        {
            if (!_playing) return;
            var launcherFrames = LauncherFrames;
            var rocketFrames = RocketFrames;
            var explosionFrames = ExplosionFrames;
            if (launcherFrames == null || rocketFrames == null || explosionFrames == null || !UpdateLayout())
            {
                Cancel();
                return;
            }

            if (elapsedSeconds >= DurationSeconds)
            {
                Cancel();
                return;
            }

            _hasImpacted = elapsedSeconds >= ImpactDelaySeconds;
            ApplyVisualAtElapsed(elapsedSeconds, launcherFrames, rocketFrames, explosionFrames);
        }

        private bool ResolveTargetAnchor(BoardPresenter board, PlayerId targetOwnerId, TileCoord targetCoord, out Canvas overlayCanvas)
        {
            overlayCanvas = null;
            _targetTile = null;
            _targetAnchor = null;
            _targetCanvas = null;

            var tiles = targetOwnerId == PlayerId.Player ? board.PlayerTileViews : board.AITileViews;
            if (tiles == null || tiles.Length == 0) return false;

            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                if (tile != null && tile.OwnerId == targetOwnerId && tile.Coord == targetCoord)
                {
                    _targetTile = tile;
                    break;
                }
            }

            if (_targetTile == null) return false;
            var view = _targetTile.GetComponent<TileTextView>();
            _targetAnchor = view != null && view.ActiveEffectButtonAnchor != null
                ? view.ActiveEffectButtonAnchor
                : _targetTile.transform as RectTransform;
            if (_targetAnchor == null) return false;

            var tileCanvas = _targetAnchor.GetComponentInParent<Canvas>(true);
            if (tileCanvas == null && view != null) tileCanvas = view.GetVisualRootCanvas();
            if (tileCanvas == null) return false;

            _targetCanvas = tileCanvas.rootCanvas;
            overlayCanvas = _targetCanvas;
            return overlayCanvas != null && overlayCanvas.transform is RectTransform;
        }

        private void EnsureOverlay(Canvas canvas)
        {
            var canvasRect = (RectTransform)canvas.transform;
            if (_root == null)
            {
                var rootGo = new GameObject("RpgLauncherOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                rootGo.SetActive(false);
                _root = rootGo.GetComponent<RectTransform>();
                var effectCanvas = rootGo.GetComponent<Canvas>();
                effectCanvas.overrideSorting = true;
                effectCanvas.sortingOrder = OverlaySortingOrder;
                var group = rootGo.GetComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;

                _launcherImage = CreateOverlayImage("RpgLauncher", _root);
                _rocketImage = CreateOverlayImage("RpgRocket", _root);
                _explosionImage = CreateOverlayImage("RpgExplosion", _root);
            }

            _root.SetParent(canvasRect, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;
        }

        private static Image CreateOverlayImage(string objectName, RectTransform parent)
        {
            var image = new GameObject(objectName, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.one * 0.5f;
            image.rectTransform.pivot = Vector2.one * 0.5f;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }

        private bool UpdateLayout()
        {
            if (_root == null || _overlayRootCanvas == null || !_overlayRootCanvas.gameObject.activeInHierarchy ||
                _targetAnchor == null || !_targetAnchor.gameObject.activeInHierarchy ||
                _targetCanvas == null || !_targetCanvas.gameObject.activeInHierarchy)
            {
                return false;
            }

            _targetAnchor.GetWorldCorners(_corners);
            var minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (var i = 0; i < _corners.Length; i++)
            {
                if (!TryProjectTargetPoint(_corners[i], out var projected)) return false;
                minimum = Vector2.Min(minimum, projected);
                maximum = Vector2.Max(maximum, projected);
            }

            _targetCenter = (minimum + maximum) * 0.5f;
            var tileBounds = maximum - minimum;
            var tileSize = Mathf.Max(tileBounds.x, tileBounds.y);
            if (tileSize <= 0.01f) tileSize = 96f;

            _screenCenterX = _root.rect.center.x;
            var deltaX = _targetCenter.x - _screenCenterX;
            if (Mathf.Abs(deltaX) > 1f)
            {
                _facingSign = deltaX > 0f ? 1f : -1f;
            }
            else
            {
                _facingSign = _targetOwnerId == PlayerId.AI ? 1f : -1f;
            }

            _unitSize = Mathf.Clamp(tileSize * UnitSizeTileScale, MinUnitSize, MaxUnitSize);
            _rocketStartX = _screenCenterX + _facingSign * (RocketSpawnCenterOffsetRatio * _unitSize);
            _rocketImpactX = _targetCenter.x - _facingSign * (RocketNoseOffsetRatio * _unitSize);

            // Prevent backward flight if the target tile is unusually close to screen center.
            if (_facingSign * (_rocketImpactX - _rocketStartX) < 8f)
            {
                _rocketStartX = _screenCenterX;
                if (_facingSign * (_rocketImpactX - _rocketStartX) < 8f)
                {
                    _rocketImpactX = _targetCenter.x;
                }
            }

            var facingScale = new Vector3(_facingSign, 1f, 1f);
            _launcherImage.rectTransform.sizeDelta = new Vector2(_unitSize * 2f, _unitSize);
            _launcherImage.rectTransform.localScale = facingScale;
            _launcherImage.rectTransform.localPosition = new Vector3(_screenCenterX, _targetCenter.y, 0f);

            _rocketImage.rectTransform.sizeDelta = new Vector2(_unitSize, _unitSize);
            _rocketImage.rectTransform.localScale = facingScale;

            var explosionSize = _unitSize * ExplosionSizeMultiplier;
            _explosionImage.rectTransform.sizeDelta = new Vector2(explosionSize, explosionSize);
            _explosionImage.rectTransform.localScale = Vector3.one;
            _explosionImage.rectTransform.localPosition = new Vector3(_targetCenter.x, _targetCenter.y, 0f);
            return true;
        }

        private bool TryProjectTargetPoint(Vector3 worldPoint, out Vector2 localPoint)
        {
            if (_targetCanvas == _overlayRootCanvas)
            {
                localPoint = _root.InverseTransformPoint(worldPoint);
                return true;
            }

            var sourceCamera = _targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _targetCanvas.worldCamera;
            var overlayCamera = _overlayRootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _overlayRootCanvas.worldCamera;
            var screenPoint = RectTransformUtility.WorldToScreenPoint(sourceCamera, worldPoint);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPoint, overlayCamera, out localPoint);
        }

        private void ApplyVisualAtElapsed(
            float elapsed,
            IReadOnlyList<Sprite> launcherFrames,
            IReadOnlyList<Sprite> rocketFrames,
            IReadOnlyList<Sprite> explosionFrames)
        {
            if (elapsed < LauncherAimHoldSeconds)
            {
                // Phase 1: RPG-7 appears at screen center on the target's Y-axis pointing toward the target.
                var alpha = LauncherFadeInSeconds > 0f ? Mathf.Clamp01(elapsed / LauncherFadeInSeconds) : 1f;
                _launcherImage.enabled = true;
                _launcherImage.sprite = launcherFrames[0];
                _launcherImage.color = new Color(1f, 1f, 1f, alpha);
                _launcherImage.rectTransform.localPosition = new Vector3(_screenCenterX, _targetCenter.y, 0f);
                _rocketImage.enabled = false;
                _explosionImage.enabled = false;
                return;
            }

            if (elapsed < ImpactDelaySeconds)
            {
                // Phase 2: Launcher fires (L1 muzzle flash + backblast -> L2 -> L3 smoke fade) while rocket flies straight.
                var flightElapsed = elapsed - LauncherAimHoldSeconds;
                var flightT = Mathf.Clamp01(flightElapsed / RocketFlightSeconds);

                int launcherFrameIndex;
                var launcherAlpha = 1f;
                if (flightT < 0.25f)
                {
                    launcherFrameIndex = 1;
                }
                else if (flightT < 0.62f)
                {
                    launcherFrameIndex = 2;
                }
                else
                {
                    launcherFrameIndex = 3;
                    launcherAlpha = Mathf.Clamp01(1f - ((flightT - 0.62f) / 0.38f));
                }

                _launcherImage.enabled = launcherAlpha > 0.01f;
                _launcherImage.sprite = launcherFrames[launcherFrameIndex];
                _launcherImage.color = new Color(1f, 1f, 1f, launcherAlpha);
                _launcherImage.rectTransform.localPosition = new Vector3(_screenCenterX, _targetCenter.y, 0f);

                var rocketX = Mathf.Lerp(_rocketStartX, _rocketImpactX, flightT);
                var rocketFrameIndex = Mathf.FloorToInt(flightElapsed * RocketFramesPerSecond) % rocketFrames.Count;
                _rocketImage.enabled = true;
                _rocketImage.sprite = rocketFrames[rocketFrameIndex];
                _rocketImage.color = Color.white;
                _rocketImage.rectTransform.localPosition = new Vector3(rocketX, _targetCenter.y, 0f);

                _explosionImage.enabled = false;
                return;
            }

            // Phase 3: Detonation explosion at target tile center.
            var impactElapsed = elapsed - ImpactDelaySeconds;
            var explosionIndex = Mathf.Min(
                explosionFrames.Count - 1,
                Mathf.FloorToInt(impactElapsed * ExplosionFramesPerSecond));
            _launcherImage.enabled = false;
            _rocketImage.enabled = false;
            _explosionImage.enabled = true;
            _explosionImage.sprite = explosionFrames[explosionIndex];
            _explosionImage.color = Color.white;
            _explosionImage.rectTransform.localPosition = new Vector3(_targetCenter.x, _targetCenter.y, 0f);
        }

        private void LateUpdate()
        {
            if (!_playing) return;
            var launcherFrames = LauncherFrames;
            var rocketFrames = RocketFrames;
            var explosionFrames = ExplosionFrames;
            if (launcherFrames == null || rocketFrames == null || explosionFrames == null || !UpdateLayout())
            {
                Cancel();
                return;
            }

            var elapsed = Mathf.Max(0f, Time.unscaledTime - _startedAt);
            if (!_hasImpacted && elapsed >= ImpactDelaySeconds)
            {
                TryBeginImpact();
                return;
            }

            if (_hasImpacted)
            {
                if (Time.unscaledTime >= _endsAt)
                {
                    Cancel();
                    return;
                }

                var impactAge = Mathf.Max(0f, Time.unscaledTime - _impactStartedAt);
                ApplyVisualAtElapsed(ImpactDelaySeconds + impactAge, launcherFrames, rocketFrames, explosionFrames);
                return;
            }

            ApplyVisualAtElapsed(elapsed, launcherFrames, rocketFrames, explosionFrames);
        }

        public void Cancel()
        {
            _playing = false;
            _hasImpacted = false;
            _endsAt = 0f;
            _board = null;
            _targetTile = null;
            _targetAnchor = null;
            _targetCanvas = null;
            _overlayRootCanvas = null;
            if (_launcherImage != null) _launcherImage.enabled = false;
            if (_rocketImage != null) _rocketImage.enabled = false;
            if (_explosionImage != null) _explosionImage.enabled = false;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            if (_root == null) return;
            if (UnityEngine.Application.isPlaying)
            {
                Destroy(_root.gameObject);
            }
            else
            {
                DestroyImmediate(_root.gameObject);
            }
        }
    }
}
