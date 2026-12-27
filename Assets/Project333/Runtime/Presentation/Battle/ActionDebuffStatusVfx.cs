using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Separate Images and an unscaled clock keep these effects moving around a frozen body.
    internal sealed class ActionDebuffStatusVfx : MonoBehaviour
    {
        internal const string StunResourcePath = "Project333/StatusEffects/Stun/OrbitStars";
        internal const string FreezeResourcePath = "Project333/StatusEffects/Freeze/IceCrystal";
        internal const string BoundsResourcePath = "Project333/StatusEffects/BodyBounds";
        internal const string StunImageName = "StunOrbitStars";
        internal const string FreezeImageName = "FreezeIceCrystal";
        internal const float FramesPerSecond = 8f;
        internal const float StunMaximumAlpha = .86f;
        // User decision 2026-11-22: the stun stars keep one size for every summon. The width is a
        // fixed share of the occupant visual frame (same for all cards), not of the drawn body.
        internal const float StunWidthOfVisualFrame = .34f;
        internal const float StunHeightToWidth = .32f;
        internal const float FreezeMinimumAlpha = .68f;
        internal const float FreezeMaximumAlpha = .72f;

        private static Sprite[] s_stunFrames;
        private static Sprite[] s_freezeFrames;
        private static Rect s_stunBounds;
        private static Rect s_freezeBounds;
        private static bool s_manifestLoaded;
        private static readonly Dictionary<Sprite, Dictionary<string, Rect>> s_opaqueBounds =
            new Dictionary<Sprite, Dictionary<string, Rect>>();
        private static readonly Dictionary<string, Rect> s_manifestBounds =
            new Dictionary<string, Rect>(StringComparer.Ordinal);
        private static readonly Dictionary<Texture2D, Color32[]> s_alphaPixels = new Dictionary<Texture2D, Color32[]>();
        private Image _stunImage;
        private Image _freezeImage;
        private OccupantState _boundOccupant;
        private RectTransform _visualRoot;
        private float _stunStartedAt;
        private float _freezeStartedAt;
        private bool _stunWasActive;
        private bool _freezeWasActive;
        private bool _bodyRectCacheValid;
        private Sprite _cachedBodySprite;
        private string _cachedBodyVisualKey;
        private Vector2 _cachedImageRectSize;
        private Vector2 _cachedRootRectSize;
        private Vector3 _cachedImageLocalPos;
        private Vector2 _cachedRootPivot;
        private bool _cachedPreserveAspect;
        private Rect _cachedBodyRect;
        private bool _stunBodyRectCacheValid;
        private Sprite _cachedStunBodySprite;
        private Texture _cachedStunBodyTexture;
        private string _cachedStunBodyVisualKey;
        private Vector2 _cachedStunImageRectSize;
        private Vector2 _cachedStunRootRectSize;
        private Vector3 _cachedStunImageLocalPos;
        private Vector2 _cachedStunRootPivot;
        private bool _cachedStunPreserveAspect;
        private Rect _cachedStunBodyRect;
        private bool _stunLayoutCacheValid;
        private Rect _cachedStunLayoutBodyRect;
        private RectTransform _cachedStunTileBoundsRect;
        private RectTransform _cachedStunStatBarRect;
        private bool _cachedStunStatBarActive;
        private Vector2 _cachedStunTileRectSize;
        private Vector3 _cachedStunTileWorldPos;
        private Vector3 _cachedStunVisualWorldPos;
        private Vector3 _cachedStunVisualLossyScale;
        private Vector2 _cachedStunVisualRectSize;
        private int _cachedStunScreenWidth;
        private int _cachedStunScreenHeight;
        private Vector2 _cachedStunCenter;
        private Vector2 _cachedStunSize;
        private readonly Vector3[] _boundsCorners = new Vector3[4];

        internal int VisualWriteCount { get; private set; }

        internal static IReadOnlyList<Sprite> StunFrames
        {
            get
            {
                if (s_stunFrames == null) s_stunFrames = LoadFrames(StunResourcePath, out s_stunBounds);
                return s_stunFrames;
            }
        }

        internal static IReadOnlyList<Sprite> FreezeFrames
        {
            get
            {
                if (s_freezeFrames == null) s_freezeFrames = LoadFrames(FreezeResourcePath, out s_freezeBounds);
                return s_freezeFrames;
            }
        }

        internal void Refresh(OccupantState occupant, RectTransform visualRoot, Image visualImage,
            bool isVisualActive, bool isDeathPresentation, string controllerName = null, string cardId = null,
            RectTransform tileBoundsRect = null, RectTransform statBarRect = null)
        {
            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled || !isVisualActive ||
                isDeathPresentation || occupant == null || !occupant.IsAlive ||
                (occupant.OwnerId == PlayerId.AI && occupant.IsHiding) ||
                visualRoot == null || !visualRoot.gameObject.activeInHierarchy ||
                visualImage == null || !visualImage.isActiveAndEnabled || visualImage.sprite == null)
            {
                Cancel();
                return;
            }
            if (!occupant.IsStunned && !occupant.IsFrozen)
            {
                Cancel();
                return;
            }
            if (_boundOccupant == null || _visualRoot != visualRoot ||
                !string.Equals(_boundOccupant.RuntimeId, occupant.RuntimeId, StringComparison.Ordinal))
            {
                _stunWasActive = _freezeWasActive = false;
                _bodyRectCacheValid = false;
                _stunBodyRectCacheValid = false;
                _stunLayoutCacheValid = false;
            }
            // Reconnect supplies fresh objects with the same RuntimeId: preserve each effect's phase.
            _boundOccupant = occupant;
            _visualRoot = visualRoot;
            var visualKey = string.IsNullOrEmpty(controllerName) ? cardId : controllerName;

            var freezeFrames = FreezeFrames;
            if (occupant.IsFrozen && freezeFrames.Count > 0)
            {
                if (!_freezeWasActive) _freezeStartedAt = Time.unscaledTime;
                _freezeWasActive = true;
                EnsureImage(ref _freezeImage, FreezeImageName, visualRoot);
                var body = ResolveBodyRectCached(visualImage, visualRoot, visualKey);
                ResolveFreezeCrystalLayout(body, visualRoot, tileBoundsRect, statBarRect, out var center, out var size);
                var elapsed = Time.unscaledTime - _freezeStartedAt;
                var shimmer = .5f + .5f * Mathf.Sin(elapsed * Mathf.PI);
                var wrote = ApplyLayout(_freezeImage, visualRoot, center, size, s_freezeBounds);
                if (ShowFrame(_freezeImage, freezeFrames, elapsed,
                    Mathf.Lerp(FreezeMinimumAlpha, FreezeMaximumAlpha, shimmer))) wrote = true;
                if (wrote) VisualWriteCount++;
            }
            else
            {
                _freezeWasActive = false;
                if (_freezeImage != null && _freezeImage.enabled) _freezeImage.enabled = false;
            }

            var stunFrames = StunFrames;
            if (occupant.IsStunned && stunFrames.Count > 0)
            {
                if (!_stunWasActive)
                {
                    _stunStartedAt = Time.unscaledTime;
                    _stunLayoutCacheValid = false;
                }
                _stunWasActive = true;
                var createdOrReparented = EnsureImage(ref _stunImage, StunImageName, visualRoot);
                EnsureStunAboveFreeze(visualRoot);
                var stunBody = ResolveStunBodyRectCached(visualImage, visualRoot, visualKey);
                var layoutChanged = ResolveStunOrbitLayoutCached(
                    stunBody,
                    visualRoot,
                    tileBoundsRect,
                    statBarRect,
                    out var center,
                    out var size);
                var wrote = false;
                if (createdOrReparented || layoutChanged)
                {
                    wrote = ApplyLayout(_stunImage, visualRoot, center, size, s_stunBounds);
                }
                if (ShowFrame(_stunImage, stunFrames, Time.unscaledTime - _stunStartedAt, StunMaximumAlpha)) wrote = true;
                if (wrote) VisualWriteCount++;
            }
            else
            {
                _stunWasActive = false;
                _stunLayoutCacheValid = false;
                if (_stunImage != null && _stunImage.enabled) _stunImage.enabled = false;
            }
        }

        private void EnsureStunAboveFreeze(RectTransform visualRoot)
        {
            if (_stunImage == null || _freezeImage == null ||
                _stunImage.rectTransform.parent != visualRoot ||
                _freezeImage.rectTransform.parent != visualRoot)
            {
                return;
            }

            var freezeIndex = _freezeImage.rectTransform.GetSiblingIndex();
            var stunIndex = _stunImage.rectTransform.GetSiblingIndex();
            if (stunIndex <= freezeIndex)
            {
                _stunImage.rectTransform.SetSiblingIndex(freezeIndex + 1);
            }
        }

        private bool ResolveStunOrbitLayoutCached(
            Rect body,
            RectTransform visualRoot,
            RectTransform tileBoundsRect,
            RectTransform statBarRect,
            out Vector2 center,
            out Vector2 size)
        {
            var statBarActive = statBarRect != null && statBarRect.gameObject.activeInHierarchy;
            var tileRectSize = tileBoundsRect != null ? tileBoundsRect.rect.size : Vector2.zero;
            var tileWorldPos = tileBoundsRect != null ? tileBoundsRect.position : Vector3.zero;
            var visualWorldPos = visualRoot.position;
            var visualLossyScale = visualRoot.lossyScale;
            var visualRectSize = visualRoot.rect.size;
            var screenWidth = Screen.width;
            var screenHeight = Screen.height;

            if (_stunLayoutCacheValid &&
                _cachedStunLayoutBodyRect == body &&
                ReferenceEquals(_cachedStunTileBoundsRect, tileBoundsRect) &&
                ReferenceEquals(_cachedStunStatBarRect, statBarRect) &&
                _cachedStunStatBarActive == statBarActive &&
                (_cachedStunTileRectSize - tileRectSize).sqrMagnitude < 0.0001f &&
                (_cachedStunTileWorldPos - tileWorldPos).sqrMagnitude < 0.0001f &&
                (_cachedStunVisualWorldPos - visualWorldPos).sqrMagnitude < 0.0001f &&
                (_cachedStunVisualLossyScale - visualLossyScale).sqrMagnitude < 0.000001f &&
                (_cachedStunVisualRectSize - visualRectSize).sqrMagnitude < 0.0001f &&
                _cachedStunScreenWidth == screenWidth &&
                _cachedStunScreenHeight == screenHeight)
            {
                center = _cachedStunCenter;
                size = _cachedStunSize;
                return false;
            }

            ResolveStunOrbitLayout(body, visualRoot, tileBoundsRect, statBarRect, out center, out size);
            _stunLayoutCacheValid = true;
            _cachedStunLayoutBodyRect = body;
            _cachedStunTileBoundsRect = tileBoundsRect;
            _cachedStunStatBarRect = statBarRect;
            _cachedStunStatBarActive = statBarActive;
            _cachedStunTileRectSize = tileRectSize;
            _cachedStunTileWorldPos = tileWorldPos;
            _cachedStunVisualWorldPos = visualWorldPos;
            _cachedStunVisualLossyScale = visualLossyScale;
            _cachedStunVisualRectSize = visualRectSize;
            _cachedStunScreenWidth = screenWidth;
            _cachedStunScreenHeight = screenHeight;
            _cachedStunCenter = center;
            _cachedStunSize = size;
            return true;
        }

        private void ResolveStunOrbitLayout(
            Rect body,
            RectTransform visualRoot,
            RectTransform tileBoundsRect,
            RectTransform statBarRect,
            out Vector2 center,
            out Vector2 size)
        {
            // Keep the fixed stun orbit size for every summon (user decision 2026-11-22).
            size = ResolveStunSize(visualRoot);
            center = new Vector2(body.center.x, body.yMax + body.height * .035f + size.y * .5f);

            if (tileBoundsRect == null || visualRoot == null)
            {
                return;
            }

            if (!TryGetRectInRootSpace(tileBoundsRect, visualRoot, out var tileRect) ||
                tileRect.width <= 1f || tileRect.height <= 1f)
            {
                return;
            }

            // Keep the visible star orbit horizontally within the occupant's own tile so asymmetric
            // sprites (curled tails, outstretched weapons) never spill onto neighboring tiles.
            var sideMargin = Mathf.Clamp(tileRect.width * 0.02f, 2f, 5f);
            var minCenterX = tileRect.xMin + sideMargin + size.x * 0.5f;
            var maxCenterX = tileRect.xMax - sideMargin - size.x * 0.5f;
            if (minCenterX <= maxCenterX)
            {
                center.x = Mathf.Clamp(center.x, minCenterX, maxCenterX);
            }
            else
            {
                center.x = tileRect.center.x;
            }

            // Clamp the visible star top strictly inside the occupant's own tile top (and root screen top)
            // with a small breathing margin. Small/normal summons that already fit stay at their original
            // above-head position; tall/large/high-sprite summons shift down only as much as needed so stars
            // never bleed onto the tile above's feet/stat bar or clip off the top edge of the screen.
            var topMargin = Mathf.Clamp(tileRect.height * 0.03f, 4f, 8f);
            var maxVisibleTop = tileRect.yMax - topMargin;

            var parentCanvas = visualRoot.GetComponentInParent<Canvas>();
            var rootCanvas = parentCanvas != null && parentCanvas.rootCanvas != null ? parentCanvas.rootCanvas : parentCanvas;
            if (rootCanvas != null && rootCanvas.transform is RectTransform canvasRect &&
                TryGetRectInRootSpace(canvasRect, visualRoot, out var screenRect) &&
                screenRect.height > 1f)
            {
                var screenTopMargin = Mathf.Clamp(screenRect.height * 0.005f, 4f, 10f);
                maxVisibleTop = Mathf.Min(maxVisibleTop, screenRect.yMax - screenTopMargin);
            }

            var maxCenterY = maxVisibleTop - size.y * 0.5f;
            if (center.y > maxCenterY)
            {
                var floorY = tileRect.yMin + size.y * 0.5f;
                if (statBarRect != null && statBarRect.gameObject.activeInHierarchy &&
                    TryGetRectInRootSpace(statBarRect, visualRoot, out var statRect))
                {
                    floorY = Mathf.Max(floorY, statRect.yMax + size.y * 0.5f + 2f);
                }

                center.y = Mathf.Max(Mathf.Min(center.y, maxCenterY), Mathf.Min(floorY, maxCenterY));
            }
        }

        private void ResolveFreezeCrystalLayout(
            Rect body,
            RectTransform visualRoot,
            RectTransform tileBoundsRect,
            RectTransform statBarRect,
            out Vector2 center,
            out Vector2 size)
        {
            size = new Vector2(Mathf.Max(body.width * 1.16f, body.height * .38f), body.height * 1.12f);
            center = body.center + Vector2.up * body.height * .02f;

            if (tileBoundsRect == null || visualRoot == null)
            {
                return;
            }

            if (!TryGetRectInRootSpace(tileBoundsRect, visualRoot, out var tileRect) ||
                tileRect.width <= 1f || tileRect.height <= 1f)
            {
                return;
            }

            // Softly clamp ice crystal footprint to the occupant's tile so wide units or narrow 4:3 tiles
            // do not spill heavily over adjacent tiles, while keeping the crystal centered over the body.
            var maxWidth = tileRect.width * 1.06f;
            if (size.x > maxWidth)
            {
                size.x = maxWidth;
            }

            var maxHeight = tileRect.height * 1.16f;
            if (size.y > maxHeight)
            {
                size.y = maxHeight;
            }

            var horizontalSlack = tileRect.width * 0.04f;
            var minCenterX = tileRect.xMin - horizontalSlack + size.x * 0.5f;
            var maxCenterX = tileRect.xMax + horizontalSlack - size.x * 0.5f;
            if (minCenterX <= maxCenterX)
            {
                center.x = Mathf.Clamp(center.x, minCenterX, maxCenterX);
            }
            else
            {
                center.x = tileRect.center.x;
            }

            // Keep the crystal base cleanly above the occupant's stat bar (or tile bottom) without clipping the body.
            var floorY = tileRect.yMin;
            if (statBarRect != null && statBarRect.gameObject.activeInHierarchy &&
                TryGetRectInRootSpace(statBarRect, visualRoot, out var statRect))
            {
                floorY = Mathf.Max(floorY, statRect.yMax + 2f);
            }

            var crystalBottom = center.y - size.y * 0.5f;
            if (crystalBottom < floorY)
            {
                var clampedFloor = Mathf.Min(floorY, body.yMin + body.height * 0.06f);
                var crystalTop = center.y + size.y * 0.5f;
                var adjustedHeight = crystalTop - clampedFloor;
                var minHeight = Mathf.Min(maxHeight, body.height * 0.88f);
                if (adjustedHeight < minHeight)
                {
                    size.y = minHeight;
                    center.y = clampedFloor + size.y * 0.5f;
                }
                else
                {
                    size.y = adjustedHeight;
                    center.y = clampedFloor + size.y * 0.5f;
                }
            }
        }

        private bool TryGetRectInRootSpace(RectTransform source, RectTransform root, out Rect rect)
        {
            rect = default;
            if (source == null || root == null)
            {
                return false;
            }

            source.GetWorldCorners(_boundsCorners);
            var minX = float.PositiveInfinity;
            var minY = float.PositiveInfinity;
            var maxX = float.NegativeInfinity;
            var maxY = float.NegativeInfinity;
            for (var i = 0; i < 4; i++)
            {
                var local = root.InverseTransformPoint(_boundsCorners[i]);
                if (local.x < minX) minX = local.x;
                if (local.y < minY) minY = local.y;
                if (local.x > maxX) maxX = local.x;
                if (local.y > maxY) maxY = local.y;
            }

            if (maxX <= minX || maxY <= minY)
            {
                return false;
            }

            rect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        internal static Vector2 ResolveStunSize(RectTransform visualRoot)
        {
            var width = visualRoot == null ? 0f : Mathf.Abs(visualRoot.rect.width) * StunWidthOfVisualFrame;
            return new Vector2(width, width * StunHeightToWidth);
        }

        internal void Cancel()
        {
            _boundOccupant = null;
            _bodyRectCacheValid = false;
            _stunBodyRectCacheValid = false;
            _stunLayoutCacheValid = false;
            _stunWasActive = _freezeWasActive = false;
            if (_stunImage != null && _stunImage.enabled) _stunImage.enabled = false;
            if (_freezeImage != null && _freezeImage.enabled) _freezeImage.enabled = false;
        }

        private static Sprite[] LoadFrames(string path, out Rect bounds)
        {
            var frames = Resources.LoadAll<Sprite>(path);
            Array.Sort(frames, (left, right) => string.CompareOrdinal(left.name, right.name));
            bounds = new Rect(0f, 0f, 1f, 1f);
            if (frames.Length == 0) return frames;
            bounds = OpaqueBounds(frames[0], retainPixels: true);
            for (var i = 1; i < frames.Length; i++)
            {
                var next = OpaqueBounds(frames[i], retainPixels: true);
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, next.xMin), Mathf.Min(bounds.yMin, next.yMin),
                    Mathf.Max(bounds.xMax, next.xMax), Mathf.Max(bounds.yMax, next.yMax));
            }
            return frames;
        }

        private static bool EnsureImage(ref Image image, string name, RectTransform visualRoot)
        {
            var changed = false;
            if (image == null)
            {
                var overlay = new GameObject(name, typeof(RectTransform), typeof(Image));
                image = overlay.GetComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = false;
                changed = true;
            }
            if (image.rectTransform.parent != visualRoot)
            {
                image.rectTransform.SetParent(visualRoot, false);
                // The status art inherits the body Canvas and remains below stat/preview children.
                image.rectTransform.SetAsFirstSibling();
                changed = true;
            }
            return changed;
        }

        private static bool ShowFrame(Image image, IReadOnlyList<Sprite> frames, float elapsed, float alpha)
        {
            var wrote = false;
            var frame = Mathf.FloorToInt(Mathf.Repeat(elapsed * FramesPerSecond, frames.Count));
            if (image.sprite != frames[frame]) { image.sprite = frames[frame]; wrote = true; }
            if (Mathf.Abs(image.color.a - alpha) > 0.001f ||
                image.color.r != 1f || image.color.g != 1f || image.color.b != 1f)
            {
                image.color = new Color(1f, 1f, 1f, alpha);
                wrote = true;
            }
            if (!image.enabled) { image.enabled = true; wrote = true; }
            return wrote;
        }

        private static bool ApplyLayout(Image image, RectTransform root, Vector2 center, Vector2 visibleSize,
            Rect opaqueBounds)
        {
            var rect = image.rectTransform;
            var anchor = root.pivot;
            var targetPivot = opaqueBounds.center;
            var targetSize = new Vector2(visibleSize.x / Mathf.Max(.001f, opaqueBounds.width),
                visibleSize.y / Mathf.Max(.001f, opaqueBounds.height));
            var wrote = false;
            if (rect.anchorMin != anchor) { rect.anchorMin = anchor; wrote = true; }
            if (rect.anchorMax != anchor) { rect.anchorMax = anchor; wrote = true; }
            if (rect.pivot != targetPivot) { rect.pivot = targetPivot; wrote = true; }
            if ((rect.anchoredPosition - center).sqrMagnitude > 0.0001f) { rect.anchoredPosition = center; wrote = true; }
            if ((rect.sizeDelta - targetSize).sqrMagnitude > 0.0001f) { rect.sizeDelta = targetSize; wrote = true; }
            if (rect.localScale != Vector3.one) { rect.localScale = Vector3.one; wrote = true; }
            if (rect.localRotation != Quaternion.identity) { rect.localRotation = Quaternion.identity; wrote = true; }
            return wrote;
        }

        // Stabilizes the stun anchor across breathing Idle_* frames of the same Idle texture so the
        // orbiting stars do not bob vertically/horizontally during Idle playback while still reacting
        // immediately to clip changes, occupant swaps, or visual/tile layout resizes.
        private Rect ResolveStunBodyRectCached(Image image, RectTransform root, string visualKey)
        {
            var sprite = image.sprite;
            var texture = sprite != null ? sprite.texture : null;
            var isIdleTexture = texture != null &&
                texture.name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0;
            var imageSize = image.rectTransform.rect.size;
            var rootSize = root.rect.size;
            var imageLocalPos = image.rectTransform.localPosition;
            var rootPivot = root.pivot;
            var preserveAspect = image.preserveAspect;
            var spriteMatches = isIdleTexture
                ? ReferenceEquals(_cachedStunBodyTexture, texture)
                : ReferenceEquals(_cachedStunBodySprite, sprite);

            if (_stunBodyRectCacheValid &&
                spriteMatches &&
                string.Equals(_cachedStunBodyVisualKey, visualKey, StringComparison.Ordinal) &&
                _cachedStunImageRectSize == imageSize &&
                _cachedStunRootRectSize == rootSize &&
                _cachedStunImageLocalPos == imageLocalPos &&
                _cachedStunRootPivot == rootPivot &&
                _cachedStunPreserveAspect == preserveAspect)
            {
                return _cachedStunBodyRect;
            }

            _cachedStunBodyRect = ResolveBodyRectCached(image, root, visualKey);
            _stunBodyRectCacheValid = true;
            _cachedStunBodySprite = sprite;
            _cachedStunBodyTexture = texture;
            _cachedStunBodyVisualKey = visualKey;
            _cachedStunImageRectSize = imageSize;
            _cachedStunRootRectSize = rootSize;
            _cachedStunImageLocalPos = imageLocalPos;
            _cachedStunRootPivot = rootPivot;
            _cachedStunPreserveAspect = preserveAspect;
            return _cachedStunBodyRect;
        }

        private Rect ResolveBodyRectCached(Image image, RectTransform root, string visualKey)
        {
            var sprite = image.sprite;
            var imageSize = image.rectTransform.rect.size;
            var rootSize = root.rect.size;
            var imageLocalPos = image.rectTransform.localPosition;
            var rootPivot = root.pivot;
            var preserveAspect = image.preserveAspect;
            if (_bodyRectCacheValid &&
                _cachedBodySprite == sprite &&
                string.Equals(_cachedBodyVisualKey, visualKey, StringComparison.Ordinal) &&
                _cachedImageRectSize == imageSize &&
                _cachedRootRectSize == rootSize &&
                _cachedImageLocalPos == imageLocalPos &&
                _cachedRootPivot == rootPivot &&
                _cachedPreserveAspect == preserveAspect)
            {
                return _cachedBodyRect;
            }

            _cachedBodyRect = ResolveBodyRect(image, root, visualKey);
            _bodyRectCacheValid = true;
            _cachedBodySprite = sprite;
            _cachedBodyVisualKey = visualKey;
            _cachedImageRectSize = imageSize;
            _cachedRootRectSize = rootSize;
            _cachedImageLocalPos = imageLocalPos;
            _cachedRootPivot = rootPivot;
            _cachedPreserveAspect = preserveAspect;
            return _cachedBodyRect;
        }

        private static Rect ResolveBodyRect(Image image, RectTransform root, string visualKey)
        {
            var drawRect = image.GetPixelAdjustedRect();
            var spriteSize = image.sprite.rect.size;
            if (image.preserveAspect && spriteSize.x > 0f && spriteSize.y > 0f)
            {
                var scale = Mathf.Min(drawRect.width / spriteSize.x, drawRect.height / spriteSize.y);
                var drawSize = spriteSize * scale;
                drawRect = new Rect(drawRect.center - drawSize * .5f, drawSize);
            }
            var opaque = OpaqueBounds(image.sprite, visualKey);
            var localMin = drawRect.min + Vector2.Scale(opaque.min, drawRect.size);
            var localMax = drawRect.min + Vector2.Scale(opaque.max, drawRect.size);
            var minimum = root.InverseTransformPoint(image.rectTransform.TransformPoint(localMin));
            var maximum = root.InverseTransformPoint(image.rectTransform.TransformPoint(localMax));
            return Rect.MinMaxRect(Mathf.Min(minimum.x, maximum.x), Mathf.Min(minimum.y, maximum.y),
                Mathf.Max(minimum.x, maximum.x), Mathf.Max(minimum.y, maximum.y));
        }

        private static Rect OpaqueBounds(Sprite sprite, string visualKey = null, bool retainPixels = false)
        {
            visualKey = visualKey ?? string.Empty;
            if (!s_opaqueBounds.TryGetValue(sprite, out var cachedByVisual))
            {
                cachedByVisual = new Dictionary<string, Rect>(StringComparer.Ordinal);
                s_opaqueBounds.Add(sprite, cachedByVisual);
            }
            if (cachedByVisual.TryGetValue(visualKey, out var cached)) return cached;
            EnsureManifest();
            if (TryResolveManifestBounds(visualKey, sprite, out var authored))
            {
                cachedByVisual.Add(visualKey, authored);
                return authored;
            }
            var rect = sprite.rect;
            var result = new Rect(0f, 0f, 1f, 1f);
            if (sprite.texture.isReadable && !sprite.packed)
            {
                var texture = sprite.texture;
                if (!s_alphaPixels.TryGetValue(texture, out var pixels))
                {
                    pixels = texture.GetPixels32();
                    // Only the two small status atlases retain CPU pixels during bounds baking.
                    // Native body art uses the metadata-only manifest, and a readable fallback
                    // keeps just its resulting Rect rather than retaining a whole unit atlas.
                    if (retainPixels) s_alphaPixels.Add(texture, pixels);
                }
                var x0 = Mathf.RoundToInt(rect.x);
                var y0 = Mathf.RoundToInt(rect.y);
                var width = Mathf.RoundToInt(rect.width);
                var height = Mathf.RoundToInt(rect.height);
                var minX = width; var minY = height; var maxX = -1; var maxY = -1;
                for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var index = (y0 + y) * texture.width + x0 + x;
                    if (index < 0 || index >= pixels.Length || pixels[index].a < 16) continue;
                    minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y);
                }
                if (maxX >= minX && maxY >= minY)
                    result = Rect.MinMaxRect((float)minX / width, (float)minY / height,
                        (float)(maxX + 1) / width, (float)(maxY + 1) / height);
            }
            else
            {
                var bounds = sprite.bounds;
                var minimum = new Vector2(bounds.min.x, bounds.min.y) * sprite.pixelsPerUnit + sprite.pivot;
                var maximum = new Vector2(bounds.max.x, bounds.max.y) * sprite.pixelsPerUnit + sprite.pivot;
                result = Rect.MinMaxRect(Mathf.Clamp01(minimum.x / rect.width), Mathf.Clamp01(minimum.y / rect.height),
                    Mathf.Clamp01(maximum.x / rect.width), Mathf.Clamp01(maximum.y / rect.height));
            }
            if (result.width <= 0f || result.height <= 0f) result = new Rect(0f, 0f, 1f, 1f);
            cachedByVisual.Add(visualKey, result);
            return result;
        }

        internal static bool TryGetBakedBodyBounds(Sprite sprite, string visualKey, out Rect bounds)
        {
            bounds = default;
            if (sprite == null || sprite.texture == null)
            {
                return false;
            }

            EnsureManifest();
            return TryResolveManifestBounds(visualKey ?? string.Empty, sprite, out bounds);
        }

        private static bool TryResolveManifestBounds(string visualKey, Sprite sprite, out Rect authored)
        {
            var textureName = sprite.texture.name;
            var spriteName = sprite.name;
            var spriteRect = sprite.rect;
            if (s_manifestBounds.TryGetValue(
                    StatusSpriteBoundsAsset.CreateKey(visualKey, textureName, spriteName, spriteRect),
                    out authored))
            {
                return true;
            }

            if (string.IsNullOrEmpty(visualKey) || visualKey.StartsWith("unit:", StringComparison.Ordinal))
            {
                authored = default;
                return false;
            }

            if (s_manifestBounds.TryGetValue(
                    StatusSpriteBoundsAsset.CreateKey("unit:Assets/Unit/" + visualKey, textureName, spriteName, spriteRect),
                    out authored))
            {
                return true;
            }

            if (string.Equals(visualKey, "master", StringComparison.OrdinalIgnoreCase) &&
                s_manifestBounds.TryGetValue(
                    StatusSpriteBoundsAsset.CreateKey("unit:Assets/Unit/Master", textureName, spriteName, spriteRect),
                    out authored))
            {
                return true;
            }

            // Master weapon override controllers (e.g., "HolySword" or "MasterWeapon_HolySword")
            // are baked in BodyBounds under unit:Assets/Unit/Master/Weapons/<WeaponId>.
            const string masterWeaponPrefix = "MasterWeapon_";
            var weaponFolder = visualKey.StartsWith(masterWeaponPrefix, StringComparison.OrdinalIgnoreCase)
                ? visualKey.Substring(masterWeaponPrefix.Length)
                : visualKey;
            if (!string.IsNullOrEmpty(weaponFolder) &&
                s_manifestBounds.TryGetValue(
                    StatusSpriteBoundsAsset.CreateKey("unit:Assets/Unit/Master/Weapons/" + weaponFolder, textureName, spriteName, spriteRect),
                    out authored))
            {
                return true;
            }

            authored = default;
            return false;
        }

        private static void EnsureManifest()
        {
            if (s_manifestLoaded) return;
            s_manifestLoaded = true;
            var asset = Resources.Load<StatusSpriteBoundsAsset>(BoundsResourcePath);
            if (asset == null || asset.Entries == null) return;
            foreach (var entry in asset.Entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.VisualKey) ||
                    entry.NormalizedBounds.width <= 0f || entry.NormalizedBounds.height <= 0f) continue;
                var key = StatusSpriteBoundsAsset.CreateKey(entry.VisualKey, entry.TextureName,
                    entry.SpriteName, entry.SpriteRect);
                s_manifestBounds[key] = entry.NormalizedBounds;
            }
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            DestroyImage(ref _stunImage);
            DestroyImage(ref _freezeImage);
        }

        private static void DestroyImage(ref Image image)
        {
            if (image == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(image.gameObject);
            else DestroyImmediate(image.gameObject);
            image = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            s_stunFrames = s_freezeFrames = null;
            s_manifestLoaded = false;
            s_opaqueBounds.Clear();
            s_manifestBounds.Clear();
            s_alphaPixels.Clear();
        }
    }
}
