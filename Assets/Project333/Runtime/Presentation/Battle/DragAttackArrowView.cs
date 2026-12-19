using System;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Renders the red targeting arrow: from the attacking ally tile to the drag/touch point during drag-to-attack,
    /// and from the opponent's unit or lifted card back to its target for opponent intents (CC-20261219-08).
    /// CC-20261219-09 (user 2026-12-19, option A): a smooth arched band instead of scattered chevrons — soft drop
    /// shadow, dark outline, red body that thickens toward the head, an orange core of chevrons flowing toward the
    /// target, an outlined arrowhead with a highlight, an origin ring, and a rotating reticle on a legal target.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DragAttackArrowView : MonoBehaviour
    {
        private const int OverlaySortingOrder = 4960;
        private const float FlowCyclesPerSecond = 1.2f;
        private const float RevealSeconds = 0.12f;
        private const float BodyStartWidth = 13f;
        private const float BodyEndWidth = 28f;
        private const float OutlineExtraWidth = 8f;
        private const float CoreWidthFactor = 0.42f;
        private const float CoreTileLength = 30f;
        private const float BaseArrowHeadSize = 100f;
        private const float BaseOriginRingSize = 58f;
        private const float BaseReticleSize = 124f;
        private static readonly Vector2 ShadowOffset = new Vector2(6f, -9f);

        private static readonly Color ShadowColor = new Color(0.04f, 0.03f, 0.03f, 0.42f);
        private static readonly Color OutlineColor = new Color(0.165f, 0.031f, 0.02f, 1f);
        private static readonly Color BodyStartColor = new Color(0.66f, 0.09f, 0.05f, 1f);
        private static readonly Color BodyEndColor = new Color(0.886f, 0.192f, 0.102f, 1f);
        private static readonly Color CoreColor = new Color(1f, 0.56f, 0.24f, 0.92f);
        private static readonly Color ArrowHeadColor = new Color(0.89f, 0.17f, 0.10f, 1f);
        private static readonly Color HeadHighlightColor = new Color(1f, 0.70f, 0.48f, 0.95f);
        private static readonly Color OriginRingColor = new Color(1f, 0.48f, 0.18f, 0.9f);
        private static readonly Color ReticleColor = new Color(1f, 0.29f, 0.16f, 0.95f);
        // Off a legal target the arrow is a little darker (still opaque, so overlapping layers never show through),
        // so locking on reads clearly.
        private const float SearchingBrightness = 0.8f;

        private static Sprite s_arrowHeadSprite;
        private static Sprite s_headHighlightSprite;
        private static Sprite s_originRingSprite;
        private static Sprite s_reticleSprite;
        private static Texture2D s_coreTexture;

        private GameObject _overlayObject;
        private RectTransform _canvasRect;
        private Canvas _overlayCanvas;
        private CanvasGroup _canvasGroup;
        private ArrowRibbonGraphic _shadowRibbon;
        private ArrowRibbonGraphic _outlineRibbon;
        private ArrowRibbonGraphic _bodyRibbon;
        private ArrowRibbonGraphic _coreRibbon;
        private Image _headShadowImage;
        private Image _originRingImage;
        private Image _reticleImage;
        private Image _arrowHeadImage;
        private Image _headHighlightImage;

        private bool _isVisible;
        private TileView _sourceTile;
        private Vector2 _targetScreenPosition;
        private bool _isOverLegalTarget;
        private float _animationPhase;
        private float _revealStartedAt;
        private Vector2 _startLocalPoint;
        private Vector2 _controlLocalPoint;
        private Vector2 _endLocalPoint;
        private Vector2 _apexLocalPoint;
        private float _headLocalRotationDegrees;

        // CC-20261219-08: an arrow that starts from a screen point (the opponent's lifted card back).
        private bool _hasSourceScreenPosition;
        private Vector2 _sourceScreenPosition;

        public bool IsVisible => _isVisible && _overlayObject != null && _overlayObject.activeSelf;
        public Vector2 StartLocalPoint => _startLocalPoint;
        public Vector2 EndLocalPoint => _endLocalPoint;
        public Vector2 ApexLocalPoint => _apexLocalPoint;
        public float HeadLocalRotationDegrees => _headLocalRotationDegrees;
        public float AnimationPhase => _animationPhase;
        // The band is sampled this many times along the curve.
        public int SegmentPoolCount => ArrowRibbonGraphic.SampleCount;
        public Color CurrentArrowHeadColor => _arrowHeadImage != null ? _arrowHeadImage.color : Color.clear;
        public bool IsReticleVisible => _reticleImage != null && _reticleImage.gameObject.activeSelf;

        public void ShowOrUpdateFromScreen(Vector2 sourceScreenPosition, Vector2 targetScreenPosition, bool isOverLegalTarget)
        {
            BeginShowing();
            _sourceTile = null;
            _hasSourceScreenPosition = true;
            _sourceScreenPosition = sourceScreenPosition;
            _targetScreenPosition = targetScreenPosition;
            _isOverLegalTarget = isOverLegalTarget;
            UpdateVisuals(Time.unscaledTime);
        }

        public static Vector2 TileCenterScreenPosition(TileView tileView) => ResolveTileCenterScreenPosition(tileView);

        public void ShowOrUpdate(TileView sourceTile, Vector2 targetScreenPosition, bool isOverLegalTarget)
        {
            if (sourceTile == null)
            {
                Hide();
                return;
            }

            BeginShowing();
            _hasSourceScreenPosition = false;
            _sourceTile = sourceTile;
            _targetScreenPosition = targetScreenPosition;
            _isOverLegalTarget = isOverLegalTarget;
            UpdateVisuals(Time.unscaledTime);
        }

        public void Hide()
        {
            _isVisible = false;
            _sourceTile = null;
            _hasSourceScreenPosition = false;
            _isOverLegalTarget = false;
            if (_overlayObject != null && _overlayObject.activeSelf)
            {
                _overlayObject.SetActive(false);
            }
        }

        public void RefreshAnimation(float? explicitUnscaledTime = null)
        {
            if (!_isVisible || (_sourceTile == null && !_hasSourceScreenPosition))
            {
                return;
            }

            UpdateVisuals(explicitUnscaledTime ?? Time.unscaledTime);
        }

        private void BeginShowing()
        {
            EnsureOverlay();
            if (!_isVisible) _revealStartedAt = Time.unscaledTime; // Grows out of its origin when it first appears.
            _isVisible = true;
            if (_overlayObject != null && !_overlayObject.activeSelf)
            {
                _overlayObject.SetActive(true);
            }
        }

        private void Update()
        {
            if (_isVisible)
            {
                RefreshAnimation();
            }
        }

        private void OnDisable()
        {
            Hide();
        }

        private void OnDestroy()
        {
            if (_overlayObject != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(_overlayObject);
                }
                else
                {
                    DestroyImmediate(_overlayObject);
                }

                _overlayObject = null;
            }
        }

        private void EnsureOverlay()
        {
            if (_overlayObject != null)
            {
                return;
            }

            _overlayObject = new GameObject(
                "DragAttackArrowOverlayCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(CanvasGroup));
            _overlayObject.transform.SetParent(transform, false);

            _canvasRect = _overlayObject.GetComponent<RectTransform>();
            _canvasRect.anchorMin = Vector2.zero;
            _canvasRect.anchorMax = Vector2.one;
            _canvasRect.offsetMin = Vector2.zero;
            _canvasRect.offsetMax = Vector2.zero;

            _overlayCanvas = _overlayObject.GetComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.overrideSorting = true;
            _overlayCanvas.sortingOrder = OverlaySortingOrder;

            var scaler = _overlayObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _canvasGroup = _overlayObject.GetComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            // Back to front: shadows, outline, body, flowing core, origin ring, reticle, head, head highlight.
            _shadowRibbon = CreateRibbon("ShadowBand", null);
            _headShadowImage = CreateOverlayImage("ArrowHeadShadow", GetArrowHeadSprite(), BaseArrowHeadSize);
            _outlineRibbon = CreateRibbon("OutlineBand", null);
            _bodyRibbon = CreateRibbon("BodyBand", null);
            _coreRibbon = CreateRibbon("FlowingCore", GetCoreTexture());
            _originRingImage = CreateOverlayImage("OriginRing", GetOriginRingSprite(), BaseOriginRingSize);
            _reticleImage = CreateOverlayImage("TargetReticle", GetReticleSprite(), BaseReticleSize);
            _arrowHeadImage = CreateOverlayImage("ArrowHead", GetArrowHeadSprite(), BaseArrowHeadSize);
            _headHighlightImage = CreateOverlayImage("ArrowHeadHighlight", GetHeadHighlightSprite(), BaseArrowHeadSize);

            Canvas.ForceUpdateCanvases();
            _overlayObject.SetActive(false);
        }

        private ArrowRibbonGraphic CreateRibbon(string objectName, Texture texture)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(ArrowRibbonGraphic));
            go.transform.SetParent(_canvasRect, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            var ribbon = go.GetComponent<ArrowRibbonGraphic>();
            ribbon.raycastTarget = false;
            ribbon.SetTexture(texture);
            return ribbon;
        }

        private Image CreateOverlayImage(string objectName, Sprite sprite, float baseSize)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(_canvasRect, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(baseSize, baseSize);

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        private void UpdateVisuals(float unscaledTime)
        {
            if (_canvasRect == null || (_sourceTile == null && !_hasSourceScreenPosition))
            {
                return;
            }

            if (!TryResolveCanvasPoints(out _startLocalPoint, out _endLocalPoint))
            {
                return;
            }

            var delta = _endLocalPoint - _startLocalPoint;
            var distance = delta.magnitude;

            // Control lift is doubled because a symmetric quadratic Bezier peaks at 0.5 * lift at t = 0.5.
            var peakLift = distance < 80f
                ? distance * 0.35f
                : Mathf.Clamp(distance * 0.24f, 28f, 175f);
            _controlLocalPoint = (_startLocalPoint + _endLocalPoint) * 0.5f + new Vector2(0f, peakLift * 2f);
            _apexLocalPoint = EvaluateQuadraticBezier(_startLocalPoint, _controlLocalPoint, _endLocalPoint, 0.5f);

            _animationPhase = Mathf.Repeat(unscaledTime * FlowCyclesPerSecond, 1f);
            var reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((unscaledTime - _revealStartedAt) / RevealSeconds));
            var brightness = _isOverLegalTarget ? 1f : SearchingBrightness;

            var headSize = BaseArrowHeadSize * (_isOverLegalTarget ? 1.15f : 1f) * Mathf.Lerp(0.6f, 1f, reveal);
            var (fromT, toT) = ResolveBandRange(distance, headSize);
            toT = Mathf.Lerp(fromT, toT, reveal);

            UpdateBands(distance, fromT, toT, brightness);
            UpdateOriginRing(unscaledTime, brightness, distance);
            UpdateArrowHead(unscaledTime, brightness, distance, headSize, reveal);
            UpdateReticle(unscaledTime, reveal);
        }

        // The band starts just inside the origin ring and stops under the arrowhead's base.
        private (float fromT, float toT) ResolveBandRange(float distance, float headSize)
        {
            if (distance < 1f) return (0f, 0f);
            const int samples = 48;
            var lengths = new float[samples + 1];
            var previous = _startLocalPoint;
            for (var i = 1; i <= samples; i++)
            {
                var point = EvaluateQuadraticBezier(_startLocalPoint, _controlLocalPoint, _endLocalPoint, i / (float)samples);
                lengths[i] = lengths[i - 1] + Vector2.Distance(previous, point);
                previous = point;
            }

            var total = lengths[samples];
            var startLength = Mathf.Min(BaseOriginRingSize * 0.18f, total * 0.2f);
            var endLength = Mathf.Max(startLength, total - headSize * 0.42f);
            return (LengthToT(lengths, startLength), LengthToT(lengths, endLength));
        }

        private static float LengthToT(float[] lengths, float target)
        {
            var samples = lengths.Length - 1;
            for (var i = 1; i <= samples; i++)
            {
                if (lengths[i] < target) continue;
                var segment = Mathf.Max(0.0001f, lengths[i] - lengths[i - 1]);
                return (i - 1 + (target - lengths[i - 1]) / segment) / samples;
            }

            return 1f;
        }

        private void UpdateBands(float distance, float fromT, float toT, float brightness)
        {
            var visible = distance >= 18f && toT > fromT;
            foreach (var ribbon in new[] { _shadowRibbon, _outlineRibbon, _bodyRibbon, _coreRibbon })
                if (ribbon != null) ribbon.enabled = visible;
            if (!visible) return;

            var shadowStart = _startLocalPoint + ShadowOffset;
            var shadowControl = _controlLocalPoint + ShadowOffset;
            var shadowEnd = _endLocalPoint + ShadowOffset;
            var outlineStart = BodyStartWidth + OutlineExtraWidth;
            var outlineEnd = BodyEndWidth + OutlineExtraWidth;

            _shadowRibbon.SetCurve(shadowStart, shadowControl, shadowEnd, fromT, toT);
            _shadowRibbon.SetStyle(outlineStart, outlineEnd, ShadowColor, ShadowColor);
            _outlineRibbon.SetCurve(_startLocalPoint, _controlLocalPoint, _endLocalPoint, fromT, toT);
            _outlineRibbon.SetStyle(outlineStart, outlineEnd, OutlineColor, OutlineColor);
            _bodyRibbon.SetCurve(_startLocalPoint, _controlLocalPoint, _endLocalPoint, fromT, toT);
            _bodyRibbon.SetStyle(BodyStartWidth, BodyEndWidth, Shade(BodyStartColor, brightness), Shade(BodyEndColor, brightness));
            _coreRibbon.SetCurve(_startLocalPoint, _controlLocalPoint, _endLocalPoint, fromT, toT);
            _coreRibbon.SetStyle(BodyStartWidth * CoreWidthFactor, BodyEndWidth * CoreWidthFactor,
                WithAlpha(Shade(CoreColor, brightness), 0.55f), Shade(CoreColor, brightness), CoreTileLength, _animationPhase);
        }

        private bool TryResolveCanvasPoints(out Vector2 startLocal, out Vector2 endLocal)
        {
            var startScreenPosition = _hasSourceScreenPosition ? _sourceScreenPosition : ResolveTileCenterScreenPosition(_sourceTile);
            var startOk = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRect,
                startScreenPosition,
                null,
                out startLocal);
            var endOk = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRect,
                _targetScreenPosition,
                null,
                out endLocal);
            return startOk && endOk;
        }

        private static Vector2 ResolveTileCenterScreenPosition(TileView tileView)
        {
            var tileTextView = tileView.GetComponent<TileTextView>();
            var worldPos = tileTextView != null
                ? tileTextView.GetTileAnchorWorldPosition()
                : tileView.transform.position;
            var sourceCanvas = tileView.GetComponentInParent<Canvas>();
            Camera sourceCamera = null;
            if (sourceCanvas != null && sourceCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                sourceCamera = sourceCanvas.worldCamera != null ? sourceCanvas.worldCamera : Camera.main;
            }

            return RectTransformUtility.WorldToScreenPoint(sourceCamera, worldPos);
        }

        private void UpdateOriginRing(float unscaledTime, float brightness, float distance)
        {
            if (_originRingImage == null)
            {
                return;
            }

            var pulse = 1f + 0.08f * Mathf.Cos(unscaledTime * 5f);
            var rect = _originRingImage.rectTransform;
            rect.anchoredPosition = _startLocalPoint;
            rect.localScale = Vector3.one * pulse;
            _originRingImage.color = WithAlpha(Shade(OriginRingColor, brightness), distance < 4f ? 0.55f : 1f);
        }

        private void UpdateArrowHead(float unscaledTime, float brightness, float distance, float headSize, float reveal)
        {
            if (_arrowHeadImage == null)
            {
                return;
            }

            var tangent = distance >= 2f
                ? EvaluateQuadraticBezierTangent(_startLocalPoint, _controlLocalPoint, _endLocalPoint, 0.98f)
                : Vector2.right;
            _headLocalRotationDegrees = ResolveAngleDegrees(tangent);
            var pulse = 1f + (_isOverLegalTarget ? 0.07f : 0.04f) * Mathf.Sin(unscaledTime * (_isOverLegalTarget ? 9f : 6f));
            var size = Vector2.one * headSize * pulse;
            // The sprite's tip sits near its right edge; place it so the tip lands on the end point.
            var tipShift = (Vector2)(Quaternion.Euler(0f, 0f, _headLocalRotationDegrees) * Vector3.right) * (headSize * 0.42f);

            foreach (var (image, offset) in new[]
                     {
                         (_headShadowImage, ShadowOffset), (_arrowHeadImage, Vector2.zero), (_headHighlightImage, Vector2.zero)
                     })
            {
                if (image == null) continue;
                var rect = image.rectTransform;
                rect.anchoredPosition = _endLocalPoint - tipShift + offset;
                rect.localRotation = Quaternion.Euler(0f, 0f, _headLocalRotationDegrees);
                rect.sizeDelta = size;
                rect.localScale = Vector3.one;
            }

            _headShadowImage.color = WithAlpha(ShadowColor, reveal);
            _arrowHeadImage.color = Shade(ArrowHeadColor, brightness);
            _headHighlightImage.color = Shade(HeadHighlightColor, brightness);
        }

        private void UpdateReticle(float unscaledTime, float reveal)
        {
            if (_reticleImage == null) return;
            var show = _isOverLegalTarget;
            if (_reticleImage.gameObject.activeSelf != show) _reticleImage.gameObject.SetActive(show);
            if (!show) return;
            var rect = _reticleImage.rectTransform;
            rect.anchoredPosition = _endLocalPoint;
            rect.localRotation = Quaternion.Euler(0f, 0f, -unscaledTime * 40f);
            rect.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, reveal) * (1f + 0.05f * Mathf.Sin(unscaledTime * 6f));
            _reticleImage.color = WithAlpha(ReticleColor, ReticleColor.a * reveal);
        }

        private static Color Shade(Color color, float brightness) =>
            new Color(color.r * brightness, color.g * brightness, color.b * brightness, color.a);

        private static Color WithAlpha(Color color, float alphaMultiplier) =>
            new Color(color.r, color.g, color.b, color.a * alphaMultiplier);

        private static Vector2 EvaluateQuadraticBezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
        {
            var omt = 1f - t;
            return (omt * omt * p0) + (2f * omt * t * p1) + (t * t * p2);
        }

        private static Vector2 EvaluateQuadraticBezierTangent(Vector2 p0, Vector2 p1, Vector2 p2, float t)
        {
            var omt = 1f - t;
            return (2f * omt * (p1 - p0)) + (2f * t * (p2 - p1));
        }

        private static float ResolveAngleDegrees(Vector2 tangent)
        {
            if (tangent.sqrMagnitude <= 0.0001f)
            {
                return 0f;
            }

            return Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
        }

        // Grayscale sprites are tinted at runtime; the outline band keeps a dark shade so the tint stays dark there.
        // Arrowhead pointing +x: tip at x = +0.92, barbed wings back to x = -0.58, inner notch at x = -0.26.
        private static Sprite GetArrowHeadSprite()
        {
            if (s_arrowHeadSprite != null) return s_arrowHeadSprite;
            const int size = 128;
            var texture = CreateProceduralTexture("ArrowHeadTex", size, size);
            for (var y = 0; y < size; y++)
            {
                var ny = ((y + 0.5f) / size) * 2f - 1f;
                var absY = Mathf.Abs(ny);
                for (var x = 0; x < size; x++)
                {
                    var nx = ((x + 0.5f) / size) * 2f - 1f;
                    var margin = HeadMargin(nx, absY);
                    if (margin <= 0f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    var alpha = Mathf.Clamp01(margin / 0.035f);
                    // Dark outline about 7% of the head wide, then the body with a slight light-to-dark falloff.
                    var outline = margin < 0.075f;
                    var shade = outline ? 0.19f : Mathf.Lerp(0.78f, 1f, Mathf.Clamp01((ny + 0.6f) / 1.4f));
                    texture.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                }
            }

            texture.Apply(false, true);
            s_arrowHeadSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            return s_arrowHeadSprite;
        }

        private static float HeadMargin(float nx, float absY)
        {
            var front = 0.92f - absY * 1.70f;
            var back = -0.26f - absY * 0.38f;
            var margin = Mathf.Min(front - nx, nx - back);
            return absY <= 0.86f ? Mathf.Min(margin, 0.86f - absY) : -1f;
        }

        // A glossy streak along the head's upper face.
        private static Sprite GetHeadHighlightSprite()
        {
            if (s_headHighlightSprite != null) return s_headHighlightSprite;
            const int size = 128;
            var texture = CreateProceduralTexture("ArrowHeadHighlightTex", size, size);
            for (var y = 0; y < size; y++)
            {
                var ny = ((y + 0.5f) / size) * 2f - 1f;
                for (var x = 0; x < size; x++)
                {
                    var nx = ((x + 0.5f) / size) * 2f - 1f;
                    var inside = HeadMargin(nx, Mathf.Abs(ny)) > 0.14f && ny > 0.04f && ny < 0.42f && nx > -0.1f && nx < 0.62f;
                    var alpha = inside ? Mathf.Clamp01((0.42f - ny) / 0.2f) * Mathf.Clamp01((ny - 0.04f) / 0.08f) * 0.85f : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply(false, true);
            s_headHighlightSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            return s_headHighlightSprite;
        }

        private static Sprite GetOriginRingSprite()
        {
            if (s_originRingSprite != null) return s_originRingSprite;
            const int size = 96;
            var texture = CreateProceduralTexture("ArrowOriginRingTex", size, size);
            for (var y = 0; y < size; y++)
            {
                var ny = ((y + 0.5f) / size) * 2f - 1f;
                for (var x = 0; x < size; x++)
                {
                    var nx = ((x + 0.5f) / size) * 2f - 1f;
                    var radius = Mathf.Sqrt(nx * nx + ny * ny);
                    var ring = Mathf.Clamp01((0.13f - Mathf.Abs(radius - 0.70f)) / 0.05f);
                    var glow = Mathf.Clamp01(1f - radius / 0.45f) * 0.55f;
                    var alpha = Mathf.Max(ring, glow);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply(false, true);
            s_originRingSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            return s_originRingSprite;
        }

        // Target reticle: a ring broken into four arcs with inward ticks, plus a small centre dot.
        private static Sprite GetReticleSprite()
        {
            if (s_reticleSprite != null) return s_reticleSprite;
            const int size = 128;
            var texture = CreateProceduralTexture("ArrowReticleTex", size, size);
            for (var y = 0; y < size; y++)
            {
                var ny = ((y + 0.5f) / size) * 2f - 1f;
                for (var x = 0; x < size; x++)
                {
                    var nx = ((x + 0.5f) / size) * 2f - 1f;
                    var radius = Mathf.Sqrt(nx * nx + ny * ny);
                    var angle = Mathf.Atan2(ny, nx) * Mathf.Rad2Deg;
                    var fromAxis = Mathf.Abs(Mathf.DeltaAngle(angle, Mathf.Round(angle / 90f) * 90f));
                    var arc = fromAxis > 14f ? Mathf.Clamp01((0.075f - Mathf.Abs(radius - 0.78f)) / 0.03f) : 0f;
                    var tick = fromAxis < 4.5f && radius > 0.50f && radius < 0.92f ? 1f : 0f;
                    var dot = Mathf.Clamp01((0.10f - radius) / 0.03f);
                    var alpha = Mathf.Max(arc, Mathf.Max(tick, dot));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply(false, true);
            s_reticleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            return s_reticleSprite;
        }

        // Repeating chevrons for the flowing core: each tile holds one ">" pointing along +U (toward the target).
        private static Texture2D GetCoreTexture()
        {
            if (s_coreTexture != null) return s_coreTexture;
            const int width = 64;
            const int height = 32;
            var texture = CreateProceduralTexture("ArrowCoreChevronTex", width, height);
            texture.wrapModeU = TextureWrapMode.Repeat;
            texture.wrapModeV = TextureWrapMode.Clamp;
            for (var y = 0; y < height; y++)
            {
                var ny = Mathf.Abs(((y + 0.5f) / height) * 2f - 1f);
                for (var x = 0; x < width; x++)
                {
                    var nx = (x + 0.5f) / width;
                    var center = 0.62f - ny * 0.36f;
                    var band = Mathf.Clamp01((0.15f - Mathf.Abs(nx - center)) / 0.06f);
                    var alpha = band * Mathf.Clamp01((1f - ny) / 0.2f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(alpha, 0.18f * Mathf.Clamp01((1f - ny) / 0.4f))));
                }
            }

            texture.Apply(false, true);
            s_coreTexture = texture;
            return s_coreTexture;
        }

        private static Texture2D CreateProceduralTexture(string name, int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
        }
    }
}
