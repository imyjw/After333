using System;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Renders an animated red parabolic targeting arrow from the attacking ally tile
    /// to the player's active drag/touch screen position during drag-to-attack.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DragAttackArrowView : MonoBehaviour
    {
        private const int OverlaySortingOrder = 4960;
        private const int SegmentCount = 25;
        private const float FlowCyclesPerSecond = 0.03f;
        private const float BaseSegmentSize = 36f;
        private const float BaseArrowHeadSize = 66f;
        private const float BaseOriginRingSize = 54f;

        private static readonly Color NormalArrowColor = new Color(1f, 0.01f, 0.01f, 0.96f);
        private static readonly Color LockedTargetArrowColor = new Color(1f, 0.01f, 0.01f, 1f);

        private static Sprite s_chevronSprite;
        private static Sprite s_arrowHeadSprite;
        private static Sprite s_originRingSprite;

        private GameObject _overlayObject;
        private RectTransform _canvasRect;
        private Canvas _overlayCanvas;
        private CanvasGroup _canvasGroup;
        private Image _originRingImage;
        private Image _arrowHeadImage;
        private Image[] _segmentImages;

        private bool _isVisible;
        private TileView _sourceTile;
        private Vector2 _targetScreenPosition;
        private bool _isOverLegalTarget;
        private float _animationPhase;
        private Vector2 _startLocalPoint;
        private Vector2 _controlLocalPoint;
        private Vector2 _endLocalPoint;
        private Vector2 _apexLocalPoint;
        private float _headLocalRotationDegrees;

        public bool IsVisible => _isVisible && _overlayObject != null && _overlayObject.activeSelf;

        public Vector2 StartLocalPoint => _startLocalPoint;

        public Vector2 EndLocalPoint => _endLocalPoint;

        public Vector2 ApexLocalPoint => _apexLocalPoint;

        public float HeadLocalRotationDegrees => _headLocalRotationDegrees;

        public float AnimationPhase => _animationPhase;

        public int SegmentPoolCount => _segmentImages?.Length ?? 0;

        public Color CurrentArrowHeadColor => _arrowHeadImage != null ? _arrowHeadImage.color : Color.clear;

        public void ShowOrUpdate(TileView sourceTile, Vector2 targetScreenPosition, bool isOverLegalTarget)
        {
            if (sourceTile == null)
            {
                Hide();
                return;
            }

            EnsureOverlay();
            _sourceTile = sourceTile;
            _targetScreenPosition = targetScreenPosition;
            _isOverLegalTarget = isOverLegalTarget;
            _isVisible = true;
            if (_overlayObject != null && !_overlayObject.activeSelf)
            {
                _overlayObject.SetActive(true);
            }

            UpdateVisuals(Time.unscaledTime);
        }

        public void Hide()
        {
            _isVisible = false;
            _sourceTile = null;
            _isOverLegalTarget = false;
            if (_overlayObject != null && _overlayObject.activeSelf)
            {
                _overlayObject.SetActive(false);
            }
        }

        public void RefreshAnimation(float? explicitUnscaledTime = null)
        {
            if (!_isVisible || _sourceTile == null)
            {
                return;
            }

            UpdateVisuals(explicitUnscaledTime ?? Time.unscaledTime);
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

            _originRingImage = CreateOverlayImage("OriginRing", GetOriginRingSprite(), BaseOriginRingSize);

            _segmentImages = new Image[SegmentCount];
            var chevronSprite = GetChevronSprite();
            for (var i = 0; i < SegmentCount; i++)
            {
                _segmentImages[i] = CreateOverlayImage($"Segment_{i:00}", chevronSprite, BaseSegmentSize);
            }

            _arrowHeadImage = CreateOverlayImage("ArrowHead", GetArrowHeadSprite(), BaseArrowHeadSize);

            Canvas.ForceUpdateCanvases();
            _overlayObject.SetActive(false);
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
            if (_canvasRect == null || _sourceTile == null)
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
            var baseColor = _isOverLegalTarget ? LockedTargetArrowColor : NormalArrowColor;

            UpdateOriginRing(unscaledTime, baseColor, distance);
            UpdateSegments(unscaledTime, baseColor, distance);
            UpdateArrowHead(unscaledTime, baseColor, distance);
        }

        private bool TryResolveCanvasPoints(out Vector2 startLocal, out Vector2 endLocal)
        {
            var startScreenPosition = ResolveTileCenterScreenPosition(_sourceTile);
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

        private void UpdateOriginRing(float unscaledTime, Color baseColor, float distance)
        {
            if (_originRingImage == null)
            {
                return;
            }

            var pulse = 1f + 0.1f * Mathf.Cos(unscaledTime * 6f);
            var rect = _originRingImage.rectTransform;
            rect.anchoredPosition = _startLocalPoint;
            rect.localScale = Vector3.one * pulse;

            var color = baseColor;
            color.a = distance < 4f ? 0.5f : 0.85f;
            _originRingImage.color = color;
        }

        private void UpdateSegments(float unscaledTime, Color baseColor, float distance)
        {
            if (_segmentImages == null)
            {
                return;
            }

            var distanceFactor = Mathf.Clamp01((distance - 18f) / 72f);
            for (var i = 0; i < _segmentImages.Length; i++)
            {
                var segmentImage = _segmentImages[i];
                if (segmentImage == null)
                {
                    continue;
                }

                if (distanceFactor <= 0.01f)
                {
                    segmentImage.enabled = false;
                    continue;
                }

                segmentImage.enabled = true;
                var streamProgress = Mathf.Repeat((float)i / _segmentImages.Length + _animationPhase, 1f);
                var curveT = Mathf.Lerp(0.05f, 0.92f, streamProgress);

                var point = EvaluateQuadraticBezier(_startLocalPoint, _controlLocalPoint, _endLocalPoint, curveT);
                var tangent = EvaluateQuadraticBezierTangent(_startLocalPoint, _controlLocalPoint, _endLocalPoint, curveT);
                var angle = ResolveAngleDegrees(tangent);

                var fadeIn = Mathf.SmoothStep(0f, 1f, streamProgress / 0.14f);
                var fadeOut = Mathf.SmoothStep(0f, 1f, (1f - streamProgress) / 0.14f);
                var edgeEnvelope = fadeIn * fadeOut;
                var energyWave = 0.78f + 0.22f * Mathf.Sin(streamProgress * Mathf.PI * 2f - unscaledTime * 5f);

                var rect = segmentImage.rectTransform;
                rect.anchoredPosition = point;
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                var scaleMultiplier = (0.75f + 0.35f * edgeEnvelope) * (_isOverLegalTarget ? 1.08f : 1f);
                rect.localScale = Vector3.one * scaleMultiplier;

                var color = baseColor;
                color.a = baseColor.a * distanceFactor * edgeEnvelope * energyWave;
                segmentImage.color = color;
            }
        }

        private void UpdateArrowHead(float unscaledTime, Color baseColor, float distance)
        {
            if (_arrowHeadImage == null)
            {
                return;
            }

            var tangent = distance >= 2f
                ? EvaluateQuadraticBezierTangent(_startLocalPoint, _controlLocalPoint, _endLocalPoint, 0.98f)
                : Vector2.right;
            _headLocalRotationDegrees = ResolveAngleDegrees(tangent);

            var rect = _arrowHeadImage.rectTransform;
            rect.anchoredPosition = _endLocalPoint;
            rect.localRotation = Quaternion.Euler(0f, 0f, _headLocalRotationDegrees);

            var pulseSpeed = _isOverLegalTarget ? 10f : 6.5f;
            var targetScale = (_isOverLegalTarget ? 1.18f : 1f) + 0.08f * Mathf.Sin(unscaledTime * pulseSpeed);
            rect.localScale = Vector3.one * targetScale;
            _arrowHeadImage.color = baseColor;
        }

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

        private static Sprite GetChevronSprite()
        {
            if (s_chevronSprite != null)
            {
                return s_chevronSprite;
            }

            const int width = 48;
            const int height = 48;
            var texture = CreateProceduralTexture("DragArrowChevronTex", width, height);
            for (var y = 0; y < height; y++)
            {
                var ny = ((y + 0.5f) / height) * 2f - 1f;
                for (var x = 0; x < width; x++)
                {
                    var nx = ((x + 0.5f) / width) * 2f - 1f;
                    var absY = Mathf.Abs(ny);
                    var centerX = 0.38f - absY * 0.72f;
                    var dx = Mathf.Abs(nx - centerX);

                    if (absY <= 0.78f && dx <= 0.34f)
                    {
                        var yEdge = Mathf.Clamp01((0.78f - absY) / 0.14f);
                        var xEdge = Mathf.Clamp01((0.34f - dx) / 0.10f);
                        var alpha = Mathf.Min(yEdge, xEdge);
                        var coreBoost = Mathf.Clamp01((0.20f - dx) / 0.20f);
                        var shade = Mathf.Lerp(0.45f, 1f, coreBoost);
                        texture.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                    }
                    else
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                }
            }

            texture.Apply(false, true);
            s_chevronSprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f));
            return s_chevronSprite;
        }

        private static Sprite GetArrowHeadSprite()
        {
            if (s_arrowHeadSprite != null)
            {
                return s_arrowHeadSprite;
            }

            const int size = 96;
            var texture = CreateProceduralTexture("DragArrowHeadTex", size, size);
            for (var y = 0; y < size; y++)
            {
                var ny = ((y + 0.5f) / size) * 2f - 1f;
                var absY = Mathf.Abs(ny);
                for (var x = 0; x < size; x++)
                {
                    var nx = ((x + 0.5f) / size) * 2f - 1f;

                    // Tip at nx = +0.86, barbed wings back to nx = -0.68, inner notch at nx = -0.32.
                    var frontBoundary = 0.86f - absY * 1.80f;
                    var backBoundary = -0.32f - absY * 0.42f;
                    var margin = Mathf.Min(frontBoundary - nx, nx - backBoundary);
                    if (margin > 0f && absY <= 0.88f)
                    {
                        var yEdge = Mathf.Clamp01((0.88f - absY) / 0.08f);
                        var edgeAlpha = Mathf.Clamp01(margin / 0.10f) * yEdge;
                        var borderShade = Mathf.Lerp(0.38f, 1f, Mathf.Clamp01(margin / 0.20f));
                        texture.SetPixel(x, y, new Color(borderShade, borderShade, borderShade, edgeAlpha));
                    }
                    else
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                }
            }

            texture.Apply(false, true);
            s_arrowHeadSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            return s_arrowHeadSprite;
        }

        private static Sprite GetOriginRingSprite()
        {
            if (s_originRingSprite != null)
            {
                return s_originRingSprite;
            }

            const int size = 64;
            var texture = CreateProceduralTexture("DragArrowOriginRingTex", size, size);
            for (var y = 0; y < size; y++)
            {
                var ny = ((y + 0.5f) / size) * 2f - 1f;
                for (var x = 0; x < size; x++)
                {
                    var nx = ((x + 0.5f) / size) * 2f - 1f;
                    var radius = Mathf.Sqrt(nx * nx + ny * ny);
                    var ringDist = Mathf.Abs(radius - 0.66f);
                    var centerGlow = Mathf.Clamp01(1f - radius / 0.34f);

                    var ringAlpha = Mathf.Clamp01((0.18f - ringDist) / 0.08f);
                    var alpha = Mathf.Max(ringAlpha, centerGlow * 0.65f);
                    if (alpha > 0.001f)
                    {
                        var shade = Mathf.Lerp(0.55f, 1f, Mathf.Max(centerGlow, Mathf.Clamp01((0.10f - ringDist) / 0.10f)));
                        texture.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                    }
                    else
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                }
            }

            texture.Apply(false, true);
            s_originRingSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            return s_originRingSprite;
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
