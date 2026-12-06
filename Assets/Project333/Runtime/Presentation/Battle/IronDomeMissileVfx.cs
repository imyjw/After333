using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // The gateway has already canceled the attack and resolved destruction. The
    // flight and blast retain the confirmed bodies until the orchestrator starts Death.
    public sealed class IronDomeMissileVfx : MonoBehaviour
    {
        // Pixel-art interceptor (2026-11-23): MissileSheet frames 0-1 = missile with flickering exhaust,
        // frame 2 = trail smoke puff; Explosion = 16 frames (0-1 the nose sticks in, 4 = peak).
        public const string MissileResourcePath = "Project333/Vfx/IronDome/MissileSheet";
        public const string ExplosionResourcePath = "Project333/Vfx/IronDome/Explosion";
        public const int ExplosionFrameCount = 16;
        public const float FlightDurationSeconds = .5f;
        public const float ExplosionDurationSeconds = TimedBombPresentationVfx.ExplosionDuration;
        public const float ImpactDelaySeconds = FlightDurationSeconds + ExplosionDurationSeconds * 4f / ExplosionFrameCount;
        public const float TailDurationSeconds = ExplosionDurationSeconds * 12f / ExplosionFrameCount;
        public const float DurationSeconds = FlightDurationSeconds + ExplosionDurationSeconds;
        public const float StuckDurationSeconds = ExplosionDurationSeconds * 2f / ExplosionFrameCount;
        private const int TrailPuffCount = 10;
        private const float TrailSpawnInterval = .04f;
        private const float TrailLifetime = .4f;
        // Missile cells are 32 native px; the nose tip sits 11.5 px right of the cell centre.
        private const float NoseOffsetInCell = 11.5f / 32f;
        private static Sprite[] s_missileFrames;
        private static Sprite[] s_explosionFrames;
        private static Dictionary<string, Rect> s_manifest;
        private static readonly Dictionary<Sprite, Rect> s_bounds = new Dictionary<Sprite, Rect>();

        private readonly TileTextView[] _views = new TileTextView[2];
        private readonly TileView[] _tiles = new TileView[2];
        private readonly string[] _runtimeIds = new string[2];
        private readonly Image[] _bodyImages = new Image[2];
        private readonly RectTransform[] _anchors = new RectTransform[2];
        private readonly Canvas[] _sourceCanvases = new Canvas[2];
        private readonly Rect[] _bodyBounds = new Rect[2];
        private readonly Rect[] _projectedBodies = new Rect[2];
        private readonly Vector3[] _corners = new Vector3[4];
        private Canvas _canvas;
        private RectTransform _root;
        private Image _missile;
        private Image _explosion;
        private readonly Image[] _trail = new Image[TrailPuffCount];
        private readonly float[] _trailBornAt = new float[TrailPuffCount];
        private readonly Vector2[] _trailPosition = new Vector2[TrailPuffCount];
        private int _nextTrail;
        private float _lastTrailAt;
        private Vector2 _endPosition;
        private float _endRotation, _missileSize;
        private float _startedAt, _impactStartedAt, _endsAt;
        private bool _playing, _hasImpacted;

        internal bool IsPlaying => _playing;
        internal bool HasImpacted => _hasImpacted;
        internal float RemainingDurationSeconds => _playing ? Mathf.Max(0f, _endsAt - Time.unscaledTime) : 0f;

        internal float Play(TileTextView master, string masterRuntimeId, TileTextView attacker, string attackerRuntimeId)
        {
            Cancel();
            if (!isActiveAndEnabled || master == null || attacker == null ||
                string.IsNullOrWhiteSpace(masterRuntimeId) || string.IsNullOrWhiteSpace(attackerRuntimeId) ||
                masterRuntimeId == attackerRuntimeId || !LoadSprites()) return 0f;
            _views[0] = master; _views[1] = attacker;
            _runtimeIds[0] = masterRuntimeId; _runtimeIds[1] = attackerRuntimeId;
            for (var index = 0; index < 2; index++)
            {
                var view = _views[index];
                _tiles[index] = view.GetComponent<TileView>();
                if (!MatchesConfirmedView(index)) { Cancel(); return 0f; }
                var body = view.OccupantVisualImage;
                _bodyImages[index] = body != null && body.isActiveAndEnabled && body.sprite != null ? body : null;
                _anchors[index] = _bodyImages[index] != null ? body.rectTransform
                    : view.ActiveEffectButtonAnchor ?? view.transform as RectTransform;
                var canvas = _anchors[index]?.GetComponentInParent<Canvas>() ?? view.GetVisualRootCanvas();
                if (_anchors[index] == null || canvas == null || !canvas.isActiveAndEnabled)
                { Cancel(); return 0f; }
                _sourceCanvases[index] = canvas.rootCanvas;
                _bodyBounds[index] = _bodyImages[index] == null ? new Rect(0, 0, 1, 1)
                    : BodyBounds(body.sprite, view.VisualControllerName, _tiles[index]?.CurrentOccupantCardId);
            }
            var overlayCanvas = master.ActiveEffectButtonAnchor?.GetComponentInParent<Canvas>();
            _canvas = overlayCanvas != null ? overlayCanvas.rootCanvas : _sourceCanvases[0];
            EnsureOverlay(_canvas);
            _startedAt = Time.unscaledTime; _endsAt = _startedAt + DurationSeconds;
            _hasImpacted = false; _playing = true;
            if (!UpdateLayout(0f)) { Cancel(); return 0f; }
            _missile.sprite = s_missileFrames[0]; _missile.color = Color.white; _missile.gameObject.SetActive(true);
            for (var i = 0; i < TrailPuffCount; i++) { _trailBornAt[i] = -10f; _trail[i].gameObject.SetActive(false); }
            _nextTrail = 0; _lastTrailAt = _startedAt;
            _explosion.gameObject.SetActive(false); _root.gameObject.SetActive(true);
            var overlay = _root.GetComponent<Canvas>(); overlay.overrideSorting = true; overlay.sortingOrder = 4908;
            return DurationSeconds;
        }

        // Interceptor arc: rises above the straight line (peak at mid-flight) and dives into the target body.
        internal static float ArcHeight(Vector2 direction) => Mathf.Clamp(direction.magnitude * .3f, 30f, 240f);

        internal static bool TryBuildLayout(Rect masterBody, Rect attackerBody, float progress,
            out Vector2 missilePosition, out float rotationDegrees, out float missileCellSize, out float explosionCellSize)
        {
            missilePosition = Vector2.zero; rotationDegrees = 0f; missileCellSize = explosionCellSize = 0f;
            if (masterBody.width <= 0f || masterBody.height <= 0f || attackerBody.width <= 0f || attackerBody.height <= 0f) return false;
            var direction = attackerBody.center - masterBody.center;
            if (direction.sqrMagnitude <= .0001f) return false;
            var p = Mathf.Clamp01(progress);
            var arc = ArcHeight(direction);
            missilePosition = Vector2.Lerp(masterBody.center, attackerBody.center, p) + Vector2.up * (arc * 4f * p * (1f - p));
            var tangent = direction + Vector2.up * (arc * (4f - 8f * p));
            rotationDegrees = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
            missileCellSize = Mathf.Clamp(Mathf.Max(masterBody.width, attackerBody.width) * 1.2f, 40f, 220f);
            // The peak frame fills roughly 90% of its 512 cell; its disk covers the attacker's body.
            explosionCellSize = Mathf.Max(attackerBody.width, attackerBody.height) * 2.6f;
            return true;
        }
        private bool MatchesConfirmedView(int index)
        {
            var view = _views[index]; var tile = _tiles[index];
            return view != null && view.isActiveAndEnabled && view.VisualRuntimeId == _runtimeIds[index] &&
                   tile != null && tile.CurrentOccupantRuntimeId == _runtimeIds[index];
        }

        private static bool LoadSprites()
        {
            if (s_missileFrames == null || s_missileFrames.Length != 3)
            {
                s_missileFrames = Resources.LoadAll<Sprite>(MissileResourcePath);
                Array.Sort(s_missileFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
            }
            if (s_explosionFrames == null || s_explosionFrames.Length != ExplosionFrameCount)
            {
                s_explosionFrames = Resources.LoadAll<Sprite>(ExplosionResourcePath);
                Array.Sort(s_explosionFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
            }
            return s_missileFrames.Length == 3 && s_explosionFrames.Length == ExplosionFrameCount;
        }

        private void EnsureOverlay(Canvas canvas)
        {
            if (_root == null)
            {
                var host = new GameObject("IronDomeMissileOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                host.SetActive(false); _root = host.GetComponent<RectTransform>();
                var group = host.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
                for (var i = 0; i < TrailPuffCount; i++) _trail[i] = CreateImage("IronDomeSmoke" + i);   // behind the missile
                _missile = CreateImage("IronDomeMissile"); _explosion = CreateImage("IronDomeExplosion");
            }
            _root.SetParent(canvas.transform, false); _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
        }

        private Image CreateImage(string name)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(_root, false); image.raycastTarget = false; image.preserveAspect = true;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.one * .5f;
            image.rectTransform.pivot = Vector2.one * .5f; return image;
        }

        private bool UpdateLayout(float flightProgress)
        {
            if (_root == null || _canvas == null || !_canvas.isActiveAndEnabled || _root.parent == null ||
                !_root.parent.gameObject.activeInHierarchy || _root.rect.width <= 0f || _root.rect.height <= 0f) return false;
            for (var index = 0; index < 2; index++)
            {
                if (!MatchesConfirmedView(index) || _anchors[index] == null || !_anchors[index].gameObject.activeInHierarchy ||
                    _sourceCanvases[index] == null || !_sourceCanvases[index].isActiveAndEnabled) return false;
                var anchor = _anchors[index];
                var draw = _bodyImages[index] == null ? anchor.rect : _bodyImages[index].GetPixelAdjustedRect();
                if (_bodyImages[index] != null && _bodyImages[index].preserveAspect)
                {
                    var sprite = _bodyImages[index].sprite;
                    if (sprite == null) return false;
                    var size = sprite.rect.size; size *= Mathf.Min(draw.width / size.x, draw.height / size.y);
                    draw = new Rect(draw.center - size * .5f, size);
                }
                var bounds = _bodyBounds[index];
                var min = draw.min + Vector2.Scale(bounds.min, draw.size);
                var max = draw.min + Vector2.Scale(bounds.max, draw.size);
                _corners[0] = anchor.TransformPoint(new Vector3(min.x, min.y));
                _corners[1] = anchor.TransformPoint(new Vector3(min.x, max.y));
                _corners[2] = anchor.TransformPoint(new Vector3(max.x, max.y));
                _corners[3] = anchor.TransformPoint(new Vector3(max.x, min.y));
                var minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                var maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                foreach (var corner in _corners)
                {
                    if (!TryProjectPoint(index, corner, out var point)) return false;
                    minimum = Vector2.Min(minimum, point); maximum = Vector2.Max(maximum, point);
                }
                _projectedBodies[index] = Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
            }
            if (!TryBuildLayout(_projectedBodies[0], _projectedBodies[1], flightProgress,
                out var position, out var rotation, out var missileSize, out var explosionSize)) return false;
            _missile.rectTransform.anchoredPosition = position;
            _missile.rectTransform.sizeDelta = Vector2.one * missileSize;
            _missileSize = missileSize;
            if (flightProgress >= 1f)
            {
                // Stuck: keep the dive angle and push the cell back so the nose tip sits in the body centre.
                var dive = Quaternion.Euler(0, 0, rotation) * Vector3.right;
                _endRotation = rotation;
                _endPosition = position - (Vector2)dive * (missileSize * NoseOffsetInCell);
            }
            _missile.rectTransform.localScale = Vector3.one;
            _missile.rectTransform.localRotation = Quaternion.Euler(0, 0, rotation);
            _explosion.rectTransform.anchoredPosition = _projectedBodies[1].center;
            _explosion.rectTransform.sizeDelta = Vector2.one * explosionSize;
            _explosion.rectTransform.localScale = Vector3.one;
            _explosion.rectTransform.localRotation = Quaternion.identity;
            return true;
        }

        private bool TryProjectPoint(int index, Vector3 worldPoint, out Vector2 localPoint)
        {
            var source = _sourceCanvases[index];
            if (source == _canvas) { localPoint = _root.InverseTransformPoint(worldPoint); return true; }
            var sourceCamera = source.renderMode == RenderMode.ScreenSpaceOverlay ? null : source.worldCamera;
            var targetCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            var point = RectTransformUtility.WorldToScreenPoint(sourceCamera, worldPoint);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, point, targetCamera, out localPoint);
        }

        private static Rect BodyBounds(Sprite sprite, string controllerName, string cardId)
        {
            if (s_bounds.TryGetValue(sprite, out var cached)) return cached;
            if (s_manifest == null)
            {
                s_manifest = new Dictionary<string, Rect>(StringComparer.Ordinal);
                var manifest = Resources.Load<StatusSpriteBoundsAsset>(ActionDebuffStatusVfx.BoundsResourcePath);
                if (manifest != null) foreach (var entry in manifest.Entries)
                    s_manifest[StatusSpriteBoundsAsset.CreateKey(entry.VisualKey, entry.TextureName, entry.SpriteName, entry.SpriteRect)] = entry.NormalizedBounds;
            }
            var key = StatusSpriteBoundsAsset.CreateKey(string.IsNullOrEmpty(controllerName) ? cardId : controllerName,
                sprite.texture.name, sprite.name, sprite.rect);
            if (!s_manifest.TryGetValue(key, out var result))
            {
                key = StatusSpriteBoundsAsset.CreateKey(cardId, sprite.texture.name, sprite.name, sprite.rect);
                if (!s_manifest.TryGetValue(key, out result) &&
                    !(cardId == "master" && s_manifest.TryGetValue(StatusSpriteBoundsAsset.CreateKey(
                        "unit:Assets/Unit/Master", sprite.texture.name, sprite.name, sprite.rect), out result)))
                {
                    // Master is a special card outside the normal catalog. Its baked
                    // alpha bounds retain the unit-directory key instead of a CardId.
                    var min = (Vector2)sprite.bounds.min * sprite.pixelsPerUnit + sprite.pivot;
                    var max = (Vector2)sprite.bounds.max * sprite.pixelsPerUnit + sprite.pivot;
                    result = Rect.MinMaxRect(Mathf.Clamp01(min.x / sprite.rect.width), Mathf.Clamp01(min.y / sprite.rect.height),
                        Mathf.Clamp01(max.x / sprite.rect.width), Mathf.Clamp01(max.y / sprite.rect.height));
                }
            }
            if (result.width <= 0 || result.height <= 0) result = new Rect(0, 0, 1, 1);
            s_bounds.Add(sprite, result); return result;
        }

        private void LateUpdate()
        {
            if (!_playing) return;
            var elapsed = Mathf.Max(0f, Time.unscaledTime - _startedAt);
            if (!UpdateLayout(Mathf.Clamp01(elapsed / FlightDurationSeconds))) { Cancel(); return; }
            UpdateTrail(elapsed);
            if (elapsed < FlightDurationSeconds)
            {
                _missile.sprite = s_missileFrames[Mathf.FloorToInt(elapsed * 20f) % 2];
                _missile.gameObject.SetActive(true); _explosion.gameObject.SetActive(false); return;
            }
            // The nose sticks into the body for the first two explosion frames, shaking slightly.
            var stuck = !_hasImpacted && elapsed < FlightDurationSeconds + StuckDurationSeconds;
            if (stuck)
            {
                var shake = Mathf.Sin(elapsed * 90f) * _missileSize * .02f;
                _missile.rectTransform.anchoredPosition = _endPosition + new Vector2(shake, 0f);
                _missile.rectTransform.localRotation = Quaternion.Euler(0, 0, _endRotation);
                _missile.sprite = s_missileFrames[0];
            }
            _missile.gameObject.SetActive(stuck); _explosion.gameObject.SetActive(true);
            if (!_hasImpacted)
            {
                // Hold the growing blast on a slow frame until Death can begin at its peak.
                var frame = Mathf.Clamp(Mathf.FloorToInt((elapsed - FlightDurationSeconds) * ExplosionFrameCount / ExplosionDurationSeconds), 0, 3);
                _explosion.sprite = s_explosionFrames[frame]; _explosion.color = Color.white; return;
            }
            if (Time.unscaledTime >= _endsAt) { Cancel(); return; }
            var age = Mathf.Max(0f, Time.unscaledTime - _impactStartedAt);
            _explosion.sprite = s_explosionFrames[Mathf.Min(ExplosionFrameCount - 1,
                4 + Mathf.FloorToInt(age * ExplosionFrameCount / ExplosionDurationSeconds))];
            _explosion.color = new Color(1, 1, 1, Mathf.Clamp01((_endsAt - Time.unscaledTime) / .2f));
        }

        private void UpdateTrail(float elapsed)
        {
            var now = Time.unscaledTime;
            if (elapsed < FlightDurationSeconds && now - _lastTrailAt >= TrailSpawnInterval)
            {
                // Drop a puff just behind the exhaust.
                var back = Quaternion.Euler(0, 0, _missile.rectTransform.localEulerAngles.z) * Vector3.left;
                _trailPosition[_nextTrail] = _missile.rectTransform.anchoredPosition + (Vector2)back * (_missileSize * .3f);
                _trailBornAt[_nextTrail] = now; _nextTrail = (_nextTrail + 1) % TrailPuffCount; _lastTrailAt = now;
            }
            for (var i = 0; i < TrailPuffCount; i++)
            {
                var age = now - _trailBornAt[i];
                var puff = _trail[i];
                if (age < 0f || age >= TrailLifetime) { puff.gameObject.SetActive(false); continue; }
                var t = age / TrailLifetime;
                puff.sprite = s_missileFrames[2];
                puff.rectTransform.anchoredPosition = _trailPosition[i] + Vector2.up * (_missileSize * .15f * t);
                puff.rectTransform.sizeDelta = Vector2.one * (_missileSize * (.35f + .45f * t));
                puff.rectTransform.localRotation = Quaternion.identity;
                puff.color = new Color(1f, 1f, 1f, 1f - t);
                puff.gameObject.SetActive(true);
            }
        }

        internal bool TryBeginExplosion()
        {
            if (!_playing || !isActiveAndEnabled || !UpdateLayout(1f)) { Cancel(); return false; }
            if (_hasImpacted) return true;
            if (Time.unscaledTime - _startedAt < ImpactDelaySeconds) return false;
            _hasImpacted = true; _impactStartedAt = Time.unscaledTime;
            _endsAt = Mathf.Max(_endsAt, _impactStartedAt + TailDurationSeconds);
            _missile.gameObject.SetActive(false); _explosion.gameObject.SetActive(true);
            _explosion.sprite = s_explosionFrames[4]; _explosion.color = Color.white;
            return true;
        }

        internal void Cancel()
        {
            _playing = false; _hasImpacted = false; _endsAt = 0f; _canvas = null;
            for (var index = 0; index < 2; index++)
            { _views[index] = null; _tiles[index] = null; _runtimeIds[index] = null; _bodyImages[index] = null; _anchors[index] = null; _sourceCanvases[index] = null; }
            if (_root != null) _root.gameObject.SetActive(false);
        }
        private void OnDisable() => Cancel();
        private void OnDestroy()
        {
            Cancel();
            if (_root != null)
            { if (UnityEngine.Application.isPlaying) Destroy(_root.gameObject); else DestroyImmediate(_root.gameObject); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { s_missileFrames = null; s_explosionFrames = null; s_manifest = null; s_bounds.Clear(); }
    }
}
