using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Ranged arrow projectile VFX for ElfLongbowScout (straight shot) and ElfElder
    /// (piercing two-segment bent shot when both front and rear targets exist in the column,
    /// otherwise straight shot). Always uses fixed tile-relative sizing independent of target size.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ElfArrowVfx : MonoBehaviour
    {
        public const string ElfLongbowScoutCardId = "ElfLongbowScout";
        public const string ElfElderCardId = "ElfElder";
        public const string ScoutArrowResourcePath = "Project333/Presentation/ElfArrows/Arrow";
        public const string ElderArrowResourcePath = "Project333/Presentation/ElfArrows/ElfElderArrow";

        public const float LaunchDelay = 2f / 12f;
        // 2026-11-30 (user): both arrows use width 60; height follows each sprite's aspect ratio.
        public const float ScoutArrowBaseWidth = 60f;
        public const float ElderArrowBaseWidth = 60f;
        public const float MinFlightDuration = 0.10f;
        public const float MaxFlightDuration = 0.24f;
        public const float SecondsPerTile = 0.065f;
        public const float PierceSegmentDuration = 0.10f;
        public const float MaxTotalDuration = LaunchDelay + MaxFlightDuration + PierceSegmentDuration + 0.05f;

        private static readonly Dictionary<string, Sprite> CachedSpritesByPath = new Dictionary<string, Sprite>();

        private RectTransform _root;
        private Image _arrowImage;
        private Coroutine _strike;
        private int _generation;

        public static bool IsElfArrowAttacker(string cardId) =>
            cardId == ElfLongbowScoutCardId || cardId == ElfElderCardId;

        public static string GetArrowResourcePath(string cardId) =>
            cardId == ElfElderCardId ? ElderArrowResourcePath : ScoutArrowResourcePath;

        public static float GetArrowBaseWidth(string cardId) =>
            cardId == ElfElderCardId ? ElderArrowBaseWidth : ScoutArrowBaseWidth;

        public static Sprite GetArrowSprite(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                return null;
            }

            if (!CachedSpritesByPath.TryGetValue(resourcePath, out var sprite) || sprite == null)
            {
                var texture = Resources.Load<Texture2D>(resourcePath);
                if (texture != null)
                {
                    sprite = Sprite.Create(
                        texture,
                        new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f),
                        100f,
                        0,
                        SpriteMeshType.FullRect);
                    sprite.name = texture.name + "_Sprite";
                    sprite.hideFlags = HideFlags.DontSave;
                    CachedSpritesByPath[resourcePath] = sprite;
                }
            }

            return sprite;
        }

        public static float GetFlightDuration(float distanceInTiles) =>
            Mathf.Clamp(Mathf.Max(0f, distanceInTiles) * SecondsPerTile, MinFlightDuration, MaxFlightDuration);

        public static Vector2 EvaluateStraightPoint(Vector2 start, Vector2 end, float t, out Vector2 direction)
        {
            var delta = end - start;
            direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right;
            return Vector2.Lerp(start, end, Mathf.Clamp01(t));
        }

        public static Vector2 EvaluatePiercingPoint(
            Vector2 start,
            Vector2 frontTarget,
            Vector2 rearTarget,
            float firstDuration,
            float secondDuration,
            float flightElapsed,
            out Vector2 direction)
        {
            var safeFirst = Mathf.Max(0.01f, firstDuration);
            if (flightElapsed < safeFirst)
            {
                return EvaluateStraightPoint(start, frontTarget, flightElapsed / safeFirst, out direction);
            }

            var safeSecond = Mathf.Max(0.01f, secondDuration);
            var secondT = (flightElapsed - safeFirst) / safeSecond;
            return EvaluateStraightPoint(frontTarget, rearTarget, secondT, out direction);
        }

        /// <summary>
        /// Launches the arrow VFX and returns seconds until final target impact (0 when not played).
        /// </summary>
        internal float PlayStrike(
            string cardId,
            TileTextView attacker,
            TileTextView target,
            TileTextView frontTarget = null,
            TileTextView rearTarget = null,
            bool pierceThroughColumn = false)
        {
            Cancel();
            if (!isActiveAndEnabled || !IsElfArrowAttacker(cardId) ||
                attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled)
            {
                return 0f;
            }

            var sprite = GetArrowSprite(GetArrowResourcePath(cardId));
            if (sprite == null || !EnsureOverlay(attacker))
            {
                return 0f;
            }

            var tileUnit = Vector2.Distance(
                _root.InverseTransformPoint(target.GetTileAnchorWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(target.GetTileAnchorWorldPosition(new Vector2(100f, 0f))));
            if (tileUnit < 1f)
            {
                tileUnit = 100f;
            }

            // Fixed tile-relative size: never scales with target occupant sprite/body bounds.
            var baseWidth = GetArrowBaseWidth(cardId);
            var fixedWidth = Vector2.Distance(
                _root.InverseTransformPoint(target.GetTileAnchorWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(target.GetTileAnchorWorldPosition(new Vector2(baseWidth, 0f))));
            // Legibility floors scale with the card's base width, so a smaller arrow is not clamped back up.
            var floorScale = baseWidth / ScoutArrowBaseWidth;
            fixedWidth = Mathf.Max(36f * floorScale, fixedWidth);
            var aspect = sprite.rect.width > 0f ? sprite.rect.height / sprite.rect.width : 0.4f;
            var fixedSize = new Vector2(fixedWidth, Mathf.Max(14f * floorScale, fixedWidth * aspect));

            var start = (Vector2)_root.InverseTransformPoint(attacker.GetVisualImpactWorldPosition());
            var shouldPierce = cardId == ElfElderCardId &&
                               pierceThroughColumn &&
                               frontTarget != null &&
                               rearTarget != null &&
                               frontTarget.isActiveAndEnabled &&
                               rearTarget.isActiveAndEnabled;

            if (shouldPierce)
            {
                var frontPoint = (Vector2)_root.InverseTransformPoint(frontTarget.GetVisualImpactWorldPosition());
                var rearPoint = (Vector2)_root.InverseTransformPoint(rearTarget.GetVisualImpactWorldPosition());
                var firstDuration = GetFlightDuration(Vector2.Distance(start, frontPoint) / tileUnit);
                var secondDuration = PierceSegmentDuration;
                _strike = StartCoroutine(StrikePiercing(sprite, fixedSize, start, frontPoint, rearPoint, firstDuration, secondDuration, _generation));
                return LaunchDelay + firstDuration + secondDuration;
            }

            var end = (Vector2)_root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            var flightDuration = GetFlightDuration(Vector2.Distance(start, end) / tileUnit);
            _strike = StartCoroutine(StrikeStraight(sprite, fixedSize, start, end, flightDuration, _generation));
            return LaunchDelay + flightDuration;
        }

        private IEnumerator StrikeStraight(
            Sprite sprite,
            Vector2 fixedSize,
            Vector2 start,
            Vector2 end,
            float flightDuration,
            int generation)
        {
            var startedAt = Time.unscaledTime;
            var endAt = LaunchDelay + flightDuration;
            _arrowImage.sprite = sprite;
            _arrowImage.rectTransform.sizeDelta = fixedSize;
            try
            {
                while (true)
                {
                    if (generation != _generation) yield break;
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= endAt) break;

                    if (elapsed >= LaunchDelay)
                    {
                        var t = (elapsed - LaunchDelay) / Mathf.Max(0.01f, flightDuration);
                        var pos = EvaluateStraightPoint(start, end, t, out var dir);
                        ApplyArrowTransform(pos, dir);
                        _arrowImage.gameObject.SetActive(true);
                    }
                    else
                    {
                        _arrowImage.gameObject.SetActive(false);
                    }

                    yield return null;
                }
            }
            finally
            {
                if (generation == _generation)
                {
                    Hide();
                    _strike = null;
                }
            }
        }

        private IEnumerator StrikePiercing(
            Sprite sprite,
            Vector2 fixedSize,
            Vector2 start,
            Vector2 frontTarget,
            Vector2 rearTarget,
            float firstDuration,
            float secondDuration,
            int generation)
        {
            var startedAt = Time.unscaledTime;
            var totalFlight = firstDuration + secondDuration;
            var endAt = LaunchDelay + totalFlight;
            _arrowImage.sprite = sprite;
            _arrowImage.rectTransform.sizeDelta = fixedSize;
            try
            {
                while (true)
                {
                    if (generation != _generation) yield break;
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= endAt) break;

                    if (elapsed >= LaunchDelay)
                    {
                        var flightElapsed = elapsed - LaunchDelay;
                        var pos = EvaluatePiercingPoint(start, frontTarget, rearTarget, firstDuration, secondDuration, flightElapsed, out var dir);
                        ApplyArrowTransform(pos, dir);
                        _arrowImage.gameObject.SetActive(true);
                    }
                    else
                    {
                        _arrowImage.gameObject.SetActive(false);
                    }

                    yield return null;
                }
            }
            finally
            {
                if (generation == _generation)
                {
                    Hide();
                    _strike = null;
                }
            }
        }

        private void ApplyArrowTransform(Vector2 position, Vector2 direction)
        {
            _arrowImage.rectTransform.localPosition = position;
            _arrowImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            _arrowImage.rectTransform.localScale = new Vector3(1f, direction.x >= 0f ? 1f : -1f, 1f);
        }

        private bool EnsureOverlay(TileTextView attacker)
        {
            var canvas = attacker.GetVisualRootCanvas();
            if (canvas == null) return false;
            if (_root != null)
            {
                if (_root.parent != canvas.transform)
                {
                    _root.SetParent(canvas.transform, false);
                    var rebound = _root.GetComponent<Canvas>();
                    rebound.overrideSorting = true;
                    rebound.sortingOrder = 4905;
                }

                return true;
            }

            var rootObject = new GameObject("ElfArrowVfxOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>();
            effectCanvas.overrideSorting = true;
            effectCanvas.sortingOrder = 4905;
            var group = rootObject.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var imageObject = new GameObject("ElfArrow", typeof(RectTransform), typeof(Image));
            _arrowImage = imageObject.GetComponent<Image>();
            _arrowImage.rectTransform.SetParent(_root, false);
            _arrowImage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _arrowImage.raycastTarget = false;
            _arrowImage.preserveAspect = true;
            _arrowImage.gameObject.SetActive(false);
            return true;
        }

        private void Hide()
        {
            if (_arrowImage != null)
            {
                _arrowImage.gameObject.SetActive(false);
            }
        }

        internal void Cancel()
        {
            _generation++;
            if (_strike != null)
            {
                StopCoroutine(_strike);
                _strike = null;
            }

            Hide();
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            if (_root != null)
            {
                Destroy(_root.gameObject);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            foreach (var sprite in CachedSpritesByPath.Values)
            {
                if (sprite == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(sprite);
                else DestroyImmediate(sprite);
            }

            CachedSpritesByPath.Clear();
        }
    }
}
