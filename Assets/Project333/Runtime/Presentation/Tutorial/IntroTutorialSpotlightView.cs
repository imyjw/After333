using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Tutorial
{
    /// <summary>
    /// Exact 2D multi-rectangle cutout graphic for partial spotlight dimming (~46% dark outside
    /// highlighted targets while preserving 100% brightness inside arbitrary target rectangles).
    /// Zero shader/stencil dependencies, zero per-frame allocations, and never intercepts raycasts.
    /// </summary>
    internal sealed class IntroSpotlightCutoutGraphic : MaskableGraphic
    {
        private readonly List<Rect> _cutouts = new List<Rect>(8);
        private readonly List<Rect> _workA = new List<Rect>(24);
        private readonly List<Rect> _workB = new List<Rect>(24);

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void SetCutouts(IReadOnlyList<Rect> localCutoutRects)
        {
            var changed = localCutoutRects == null
                ? _cutouts.Count != 0
                : _cutouts.Count != localCutoutRects.Count;

            if (!changed && localCutoutRects != null)
            {
                for (var i = 0; i < localCutoutRects.Count; i++)
                {
                    var a = _cutouts[i];
                    var b = localCutoutRects[i];
                    if (Mathf.Abs(a.xMin - b.xMin) > 0.5f ||
                        Mathf.Abs(a.yMin - b.yMin) > 0.5f ||
                        Mathf.Abs(a.xMax - b.xMax) > 0.5f ||
                        Mathf.Abs(a.yMax - b.yMax) > 0.5f)
                    {
                        changed = true;
                        break;
                    }
                }
            }

            if (!changed) return;

            _cutouts.Clear();
            if (localCutoutRects != null)
            {
                for (var i = 0; i < localCutoutRects.Count; i++)
                {
                    if (localCutoutRects[i].width > 1f && localCutoutRects[i].height > 1f)
                    {
                        _cutouts.Add(localCutoutRects[i]);
                    }
                }
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var full = GetPixelAdjustedRect();
            if (full.width <= 0.5f || full.height <= 0.5f || color.a <= 0.001f) return;

            _workA.Clear();
            _workA.Add(full);

            for (var c = 0; c < _cutouts.Count; c++)
            {
                var hole = _cutouts[c];
                _workB.Clear();

                for (var r = 0; r < _workA.Count; r++)
                {
                    var piece = _workA[r];
                    if (!piece.Overlaps(hole))
                    {
                        _workB.Add(piece);
                        continue;
                    }

                    var ix0 = Mathf.Max(piece.xMin, hole.xMin);
                    var ix1 = Mathf.Min(piece.xMax, hole.xMax);
                    var iy0 = Mathf.Max(piece.yMin, hole.yMin);
                    var iy1 = Mathf.Min(piece.yMax, hole.yMax);

                    if (piece.yMax - iy1 > 0.5f)
                        _workB.Add(Rect.MinMaxRect(piece.xMin, iy1, piece.xMax, piece.yMax));
                    if (iy0 - piece.yMin > 0.5f)
                        _workB.Add(Rect.MinMaxRect(piece.xMin, piece.yMin, piece.xMax, iy0));
                    if (ix0 - piece.xMin > 0.5f)
                        _workB.Add(Rect.MinMaxRect(piece.xMin, iy0, ix0, iy1));
                    if (piece.xMax - ix1 > 0.5f)
                        _workB.Add(Rect.MinMaxRect(ix1, iy0, piece.xMax, iy1));
                }

                _workA.Clear();
                for (var i = 0; i < _workB.Count; i++) _workA.Add(_workB[i]);
                if (_workA.Count == 0) break;
            }

            var color32 = (Color32)color;
            var v = UIVertex.simpleVert;
            v.color = color32;

            for (var i = 0; i < _workA.Count; i++)
            {
                var q = _workA[i];
                var baseIndex = vh.currentVertCount;

                v.position = new Vector3(q.xMin, q.yMin, 0f);
                vh.AddVert(v);
                v.position = new Vector3(q.xMin, q.yMax, 0f);
                vh.AddVert(v);
                v.position = new Vector3(q.xMax, q.yMax, 0f);
                vh.AddVert(v);
                v.position = new Vector3(q.xMax, q.yMin, 0f);
                vh.AddVert(v);

                vh.AddTriangle(baseIndex, baseIndex + 1, baseIndex + 2);
                vh.AddTriangle(baseIndex, baseIndex + 2, baseIndex + 3);
            }
        }
    }

    public readonly struct IntroSpotlightTargetSpec
    {
        public readonly RectTransform Target;
        public readonly Image Artwork;
        public readonly float Padding;
        public readonly bool UseCustomLocalRect;
        public readonly Rect CustomLocalRect;

        public IntroSpotlightTargetSpec(RectTransform target, Image artwork = null, float padding = 8f)
        {
            Target = target;
            Artwork = artwork;
            Padding = padding;
            UseCustomLocalRect = false;
            CustomLocalRect = default;
        }

        public IntroSpotlightTargetSpec(Rect customLocalRect, float padding = 8f)
        {
            Target = null;
            Artwork = null;
            Padding = padding;
            UseCustomLocalRect = true;
            CustomLocalRect = customLocalRect;
        }
    }

    /// <summary>
    /// Renders partial dimming (~46%) outside active targets plus crisp pixel-art green highlight
    /// frames around 1..N simultaneous targets. Never blocks raycasts or hides previews/VFX.
    /// </summary>
    public sealed class IntroTutorialSpotlightView : MonoBehaviour
    {
        public const float DefaultDimAlpha = 0.46f;
        private static readonly Color DimBaseColor = new Color(0.02f, 0.03f, 0.07f, DefaultDimAlpha);
        private static readonly Color BorderInnerColor = new Color(0.42f, 1f, 0.30f, 0.98f);
        private static readonly Color BorderOuterColor = new Color(0.14f, 0.95f, 0.22f, 0.34f);

        private Canvas _canvas;
        private RectTransform _rootRect;
        private IntroSpotlightCutoutGraphic _dimGraphic;
        private Texture2D _frameTexture;
        private Sprite _frameSprite;

        private readonly List<IntroSpotlightTargetSpec> _specs = new List<IntroSpotlightTargetSpec>(6);
        private readonly List<Rect> _resolvedCutouts = new List<Rect>(6);
        private readonly List<HighlightFrame> _frames = new List<HighlightFrame>(6);
        private bool _dimEnabled;
        private bool _visible;

        private sealed class HighlightFrame
        {
            public RectTransform Root;
            public CanvasGroup Group;
        }

        public IReadOnlyList<Rect> ResolvedTargetRects => _resolvedCutouts;
        public bool IsDimActive => _visible && _dimEnabled && _dimGraphic != null && _dimGraphic.gameObject.activeSelf && _dimGraphic.color.a > 0.01f;
        public int ActiveHighlightCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _frames.Count; i++)
                    if (_frames[i].Root != null && _frames[i].Root.gameObject.activeSelf) count++;
                return count;
            }
        }
        public int SortingOrder => _canvas != null ? _canvas.sortingOrder : 0;

        public void Initialize(Transform parent, int initialSortingOrder)
        {
            if (_rootRect != null) return;
            transform.SetParent(parent, false);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = initialSortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _rootRect = (RectTransform)transform;
            _rootRect.anchorMin = Vector2.zero;
            _rootRect.anchorMax = Vector2.one;
            _rootRect.offsetMin = Vector2.zero;
            _rootRect.offsetMax = Vector2.zero;

            var dimGo = new GameObject("SpotlightDimMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(IntroSpotlightCutoutGraphic));
            var dimRect = (RectTransform)dimGo.transform;
            dimRect.SetParent(_rootRect, false);
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;
            _dimGraphic = dimGo.GetComponent<IntroSpotlightCutoutGraphic>();
            _dimGraphic.color = DimBaseColor;
            _dimGraphic.raycastTarget = false;
            _dimGraphic.gameObject.SetActive(false);

            BuildPixelFrameSprite();
        }

        public void SetSortingOrder(int order)
        {
            if (_canvas != null && _canvas.sortingOrder != order)
            {
                _canvas.sortingOrder = order;
            }
        }

        public void Clear()
        {
            _specs.Clear();
            _resolvedCutouts.Clear();
            _visible = false;
            _dimEnabled = false;
            if (_dimGraphic != null)
            {
                _dimGraphic.SetCutouts(_resolvedCutouts);
                _dimGraphic.gameObject.SetActive(false);
            }
            for (var i = 0; i < _frames.Count; i++)
            {
                if (_frames[i].Root != null) _frames[i].Root.gameObject.SetActive(false);
            }
        }

        public void SetTargets(IReadOnlyList<IntroSpotlightTargetSpec> specs, bool dimOutside)
        {
            _specs.Clear();
            if (specs != null)
            {
                for (var i = 0; i < specs.Count; i++) _specs.Add(specs[i]);
            }
            _dimEnabled = dimOutside;
            _visible = _specs.Count > 0 || dimOutside;
            RefreshLayout();
        }

        public void SetTemporarilyHidden(bool hidden)
        {
            if (_rootRect == null) return;
            var show = !hidden && _visible;
            if (_dimGraphic != null)
            {
                _dimGraphic.gameObject.SetActive(show && _dimEnabled);
            }
            for (var i = 0; i < _frames.Count; i++)
            {
                var frame = _frames[i];
                if (frame.Root != null)
                {
                    frame.Root.gameObject.SetActive(show && i < _resolvedCutouts.Count);
                }
            }
        }

        public void RefreshLayout(bool temporarilyHidden = false)
        {
            if (_rootRect == null) return;
            _resolvedCutouts.Clear();

            if (!_visible || temporarilyHidden)
            {
                if (_dimGraphic != null) _dimGraphic.gameObject.SetActive(false);
                for (var i = 0; i < _frames.Count; i++)
                    if (_frames[i].Root != null) _frames[i].Root.gameObject.SetActive(false);
                return;
            }

            var pulse = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 3.8f);
            var rootCamera = ResolveEventCamera(_rootRect);

            for (var i = 0; i < _specs.Count; i++)
            {
                var spec = _specs[i];
                if (!TryResolveLocalRect(spec, rootCamera, out var rect)) continue;

                var padded = Rect.MinMaxRect(
                    rect.xMin - spec.Padding,
                    rect.yMin - spec.Padding,
                    rect.xMax + spec.Padding,
                    rect.yMax + spec.Padding);

                var index = _resolvedCutouts.Count;
                _resolvedCutouts.Add(padded);

                var frame = EnsureFrame(index);
                frame.Root.gameObject.SetActive(true);
                frame.Root.anchorMin = frame.Root.anchorMax = _rootRect.pivot;
                frame.Root.anchoredPosition = padded.center;
                frame.Root.sizeDelta = padded.size;
                frame.Group.alpha = pulse;
            }

            for (var i = _resolvedCutouts.Count; i < _frames.Count; i++)
            {
                if (_frames[i].Root != null) _frames[i].Root.gameObject.SetActive(false);
            }

            if (_dimGraphic != null)
            {
                var showDim = _dimEnabled && (_resolvedCutouts.Count > 0 || _specs.Count == 0);
                _dimGraphic.gameObject.SetActive(showDim);
                if (showDim)
                {
                    _dimGraphic.color = DimBaseColor;
                    _dimGraphic.SetCutouts(_resolvedCutouts);
                }
            }
        }

        public bool ContainsScreenPoint(Vector2 screenPoint, float extraMargin = 10f)
        {
            if (_rootRect == null || _resolvedCutouts.Count == 0) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _rootRect, screenPoint, ResolveEventCamera(_rootRect), out var localPoint))
            {
                return false;
            }

            for (var i = 0; i < _resolvedCutouts.Count; i++)
            {
                var r = _resolvedCutouts[i];
                if (localPoint.x >= r.xMin - extraMargin &&
                    localPoint.x <= r.xMax + extraMargin &&
                    localPoint.y >= r.yMin - extraMargin &&
                    localPoint.y <= r.yMax + extraMargin)
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryGetTargetRectIn(RectTransform targetSpace, int index, out Rect result)
        {
            result = default;
            if (_rootRect == null || targetSpace == null || index < 0 || index >= _resolvedCutouts.Count)
                return false;
            result = ConvertRect(_rootRect, _resolvedCutouts[index], targetSpace);
            return result.width > 0.5f && result.height > 0.5f;
        }

        public bool TryGetLocalBoundsFor(RectTransform source, Image artwork, out Rect localRect)
        {
            localRect = default;
            if (_rootRect == null || source == null || !source.gameObject.activeInHierarchy) return false;
            return TryResolveLocalRect(new IntroSpotlightTargetSpec(source, artwork, 0f), ResolveEventCamera(_rootRect), out localRect);
        }

        private bool TryResolveLocalRect(IntroSpotlightTargetSpec spec, Camera rootCamera, out Rect result)
        {
            result = default;
            if (spec.UseCustomLocalRect)
            {
                result = spec.CustomLocalRect;
                return result.width > 1f && result.height > 1f;
            }

            if (spec.Target == null || !spec.Target.gameObject.activeInHierarchy) return false;
            var sourceRect = spec.Artwork != null
                ? Hand.HandCardStatOverlayLayout.CalculateRenderedSpriteRect(spec.Artwork)
                : spec.Target.rect;
            if (sourceRect.width <= 1f || sourceRect.height <= 1f) return false;

            var sourceCamera = ResolveEventCamera(spec.Target);
            var bl = ToRootLocal(spec.Target, sourceRect.min, sourceCamera, rootCamera);
            var br = ToRootLocal(spec.Target, new Vector2(sourceRect.xMax, sourceRect.yMin), sourceCamera, rootCamera);
            var tl = ToRootLocal(spec.Target, new Vector2(sourceRect.xMin, sourceRect.yMax), sourceCamera, rootCamera);
            var tr = ToRootLocal(spec.Target, sourceRect.max, sourceCamera, rootCamera);

            var min = Vector2.Min(Vector2.Min(bl, br), Vector2.Min(tl, tr));
            var max = Vector2.Max(Vector2.Max(bl, br), Vector2.Max(tl, tr));
            result = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return result.width > 1f && result.height > 1f;
        }

        private Vector2 ToRootLocal(RectTransform source, Vector2 localPoint, Camera sourceCamera, Camera rootCamera)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(sourceCamera, source.TransformPoint(localPoint));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rootRect, screen, rootCamera, out var point);
            return point;
        }

        private static Rect ConvertRect(RectTransform from, Rect fromLocal, RectTransform to)
        {
            var fromCam = ResolveEventCamera(from);
            var toCam = ResolveEventCamera(to);
            var bl = ConvertPoint(from, fromLocal.min, fromCam, to, toCam);
            var tr = ConvertPoint(from, fromLocal.max, fromCam, to, toCam);
            return Rect.MinMaxRect(Mathf.Min(bl.x, tr.x), Mathf.Min(bl.y, tr.y), Mathf.Max(bl.x, tr.x), Mathf.Max(bl.y, tr.y));
        }

        private static Vector2 ConvertPoint(RectTransform from, Vector2 pt, Camera fromCam, RectTransform to, Camera toCam)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(fromCam, from.TransformPoint(pt));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(to, screen, toCam, out var local);
            return local;
        }

        private static Camera ResolveEventCamera(RectTransform rect)
        {
            var canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        }

        private HighlightFrame EnsureFrame(int index)
        {
            while (_frames.Count <= index)
            {
                var go = new GameObject("IntroSpotlightFrame_" + _frames.Count, typeof(RectTransform), typeof(CanvasGroup));
                var rect = (RectTransform)go.transform;
                rect.SetParent(_rootRect, false);
                var group = go.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                CreateFrameLayer(rect, "OuterGlow", BorderOuterColor, 8f);
                CreateFrameLayer(rect, "MidGlow", new Color(0.24f, 0.98f, 0.25f, 0.56f), 4f);
                CreateFrameLayer(rect, "CrispPixelBorder", BorderInnerColor, 1f);

                go.SetActive(false);
                _frames.Add(new HighlightFrame { Root = rect, Group = group });
            }

            return _frames[index];
        }

        private void CreateFrameLayer(RectTransform parent, string name, Color color, float expand)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * -expand;
            rect.offsetMax = Vector2.one * expand;
            var img = go.GetComponent<Image>();
            img.sprite = _frameSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
        }

        private void BuildPixelFrameSprite()
        {
            if (_frameSprite != null) return;
            const int size = 16;
            _frameTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "IntroSpotlightPixelFrame",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var cornerCut =
                        (x == 0 && y == 0) ||
                        (x == size - 1 && y == 0) ||
                        (x == 0 && y == size - 1) ||
                        (x == size - 1 && y == size - 1);
                    var border = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                    pixels[y * size + x] = !cornerCut && border ? Color.white : Color.clear;
                }
            }

            _frameTexture.SetPixels(pixels);
            _frameTexture.Apply(false, true);
            _frameSprite = Sprite.Create(
                _frameTexture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4f, 4f, 4f, 4f));
        }

        private void OnDestroy()
        {
            if (_frameSprite != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_frameSprite);
                else DestroyImmediate(_frameSprite);
                _frameSprite = null;
            }
            if (_frameTexture != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_frameTexture);
                else DestroyImmediate(_frameTexture);
                _frameTexture = null;
            }
        }
    }
}
