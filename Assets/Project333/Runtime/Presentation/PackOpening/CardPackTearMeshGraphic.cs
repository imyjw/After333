using System;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.PackOpening
{
    public enum CardPackTearPart
    {
        LowerBody,
        UpperTearStrip,
        InteriorMouth
    }

    /// <summary>
    /// Custom uGUI mesh graphic that splits a single CardPackClosed sprite along an organic jagged
    /// foil tear seam so the lower body stays 100% stationary while only the upper crimp strip
    /// peels and curls upward in real time following drag progress (AG-20261214-01).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardPackTearMeshGraphic : MaskableGraphic
    {
        // Tight opaque pixel bounds of CardPackClosed inside the 724x724 atlas cell (measured on CardPackStates.png):
        // horizontal [232..598] padded to [230..600] (w=370, cx=415), vertical from bottom [64..678] padded to [62..680] (h=618).
        public const float AtlasCellSize = 724f;
        public const float ClosedCropXMinPx = 230f;
        public const float ClosedCropWidthPx = 370f;
        public const float ClosedCropYMinPx = 62f;
        public const float ClosedCropHeightPx = 618f;
        public const float ClosedPackAspectRatio = ClosedCropWidthPx / ClosedCropHeightPx;

        // Smooth foil neck sits cleanly between top crimp (v~0.912) and gold ornate frame (v~0.841).
        public const float TearSeamBaseV = 0.876f;

        private const int GridColumns = 36;
        private const int MaxColumns = GridColumns + 2;
        private const int UpperStripRows = 4;

        private Sprite _sprite;
        private CardPackTearPart _part = CardPackTearPart.LowerBody;
        private float _tearProgress;
        private float _flutterTime;
        private bool _detachedMode;
        private Color _lightLeakColor = new Color(0.86f, 0.94f, 1f, 1f);

        // Pre-allocated scratch buffers so real-time dragging allocates zero garbage per frame.
        private readonly float[] _uCols = new float[MaxColumns];
        private readonly float[] _fixedSeamY = new float[MaxColumns];
        private readonly float[] _liftedSeamX = new float[MaxColumns];
        private readonly float[] _liftedSeamY = new float[MaxColumns];
        private readonly float[] _upDirX = new float[MaxColumns];
        private readonly float[] _upDirY = new float[MaxColumns];
        private readonly float[] _stripHeightScale = new float[MaxColumns];
        private readonly float[] _foldSheen = new float[MaxColumns];

        public CardPackTearPart Part
        {
            get => _part;
            set
            {
                if (_part == value) return;
                _part = value;
                SetVerticesDirty();
                SetMaterialDirty();
            }
        }

        public Sprite PackSprite
        {
            get => _sprite;
            set
            {
                if (_sprite == value) return;
                _sprite = value;
                SetVerticesDirty();
                SetMaterialDirty();
            }
        }

        public float TearProgress
        {
            get => _tearProgress;
            set
            {
                var clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(_tearProgress, clamped)) return;
                _tearProgress = clamped;
                SetVerticesDirty();
            }
        }

        public Color LightLeakColor
        {
            get => _lightLeakColor;
            set
            {
                if (_lightLeakColor == value) return;
                _lightLeakColor = value;
                SetVerticesDirty();
            }
        }

        public bool DetachedMode
        {
            get => _detachedMode;
            set
            {
                if (_detachedMode == value) return;
                _detachedMode = value;
                SetVerticesDirty();
            }
        }

        public void SetFlutterTime(float time)
        {
            _flutterTime = time;
            if (_tearProgress > 0.005f || _detachedMode)
                SetVerticesDirty();
        }

        public override Texture mainTexture
        {
            get
            {
                if (_part == CardPackTearPart.InteriorMouth)
                    return s_WhiteTexture;
                return _sprite != null && _sprite.texture != null ? _sprite.texture : s_WhiteTexture;
            }
        }

        /// <summary>
        /// Deterministic organic jagged tear seam height v in [0..1] across pack width u in [0..1].
        /// Shared identically by LowerBody, UpperTearStrip, and InteriorMouth so seams interlock with 0px gap.
        /// </summary>
        public static float EvaluateTearV(float u)
        {
            u = Mathf.Clamp01(u);
            var edgeFade = Mathf.Clamp01(Mathf.Min(u, 1f - u) / 0.055f);
            var jag =
                Mathf.Sin(u * 41.3f + 0.4f) * 0.0046f +
                Mathf.Sin(u * 93.7f + 1.9f) * 0.0029f +
                Mathf.Cos(u * 157.1f + 0.8f) * 0.0018f;
            return TearSeamBaseV + jag * edgeFade;
        }

        /// <summary>
        /// Computes the exact pixel-space tight crop rect inside a 724x724 CardPackClosed sprite cell.
        /// </summary>
        public static Rect ResolveTightClosedRect(Sprite closedSprite)
        {
            if (closedSprite == null)
                return new Rect(0f, 0f, 1f, 1f);
            var r = closedSprite.rect;
            if (r.width >= 600f && r.height >= 600f)
            {
                var scaleX = r.width / AtlasCellSize;
                var scaleY = r.height / AtlasCellSize;
                return new Rect(
                    r.x + ClosedCropXMinPx * scaleX,
                    r.y + ClosedCropYMinPx * scaleY,
                    ClosedCropWidthPx * scaleX,
                    ClosedCropHeightPx * scaleY);
            }
            return r;
        }

        /// <summary>
        /// Evaluates the local position on the lifted upper strip seam for a given u in [0..1].
        /// Useful for attaching tear-tip sparks and deterministic EditMode geometry tests.
        /// </summary>
        public Vector2 EvaluateUpperSeamLocalPosition(float u)
        {
            var rect = GetPixelAdjustedRect();
            if (rect.width <= 0.01f || rect.height <= 0.01f)
                return Vector2.zero;
            u = Mathf.Clamp01(u);
            var colCount = BuildColumnLayout(rect, _tearProgress, out _);
            for (var i = 0; i < colCount - 1; i++)
            {
                if (u <= _uCols[i + 1] + 1e-5f)
                {
                    var span = Mathf.Max(1e-5f, _uCols[i + 1] - _uCols[i]);
                    var t = Mathf.Clamp01((u - _uCols[i]) / span);
                    return new Vector2(
                        Mathf.Lerp(_liftedSeamX[i], _liftedSeamX[i + 1], t),
                        Mathf.Lerp(_liftedSeamY[i], _liftedSeamY[i + 1], t));
                }
            }
            return new Vector2(_liftedSeamX[colCount - 1], _liftedSeamY[colCount - 1]);
        }

        /// <summary>
        /// Evaluates the stationary lower body seam local position for a given u in [0..1].
        /// </summary>
        public Vector2 EvaluateLowerSeamLocalPosition(float u)
        {
            var rect = GetPixelAdjustedRect();
            u = Mathf.Clamp01(u);
            return new Vector2(
                rect.xMin + u * rect.width,
                rect.yMin + EvaluateTearV(u) * rect.height);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            if (rect.width <= 0.01f || rect.height <= 0.01f)
                return;

            var colCount = BuildColumnLayout(rect, _tearProgress, out var hingeIdx);
            if (colCount < 2)
                return;

            ResolveUvBounds(out var u0, out var u1, out var v0, out var v1);
            var tint = color;

            if (_part == CardPackTearPart.LowerBody)
                PopulateLowerBody(vh, rect, colCount, hingeIdx, u0, u1, v0, v1, tint);
            else if (_part == CardPackTearPart.UpperTearStrip)
                PopulateUpperTearStrip(vh, rect, colCount, hingeIdx, u0, u1, v0, v1, tint);
            else
                PopulateInteriorMouth(vh, rect, colCount, hingeIdx, tint);
        }

        private int BuildColumnLayout(Rect rect, float progress, out int hingeIdx)
        {
            progress = Mathf.Clamp01(progress);
            var count = 0;
            var insertedHinge = false;
            hingeIdx = 0;

            for (var i = 0; i <= GridColumns; i++)
            {
                var u = i / (float)GridColumns;
                if (!insertedHinge && progress > 1e-4f && progress < 1f - 1e-4f && progress < u - 1e-4f)
                {
                    hingeIdx = count;
                    _uCols[count++] = progress;
                    insertedHinge = true;
                }
                if (!insertedHinge && Mathf.Abs(u - progress) <= 1e-4f)
                {
                    hingeIdx = count;
                    insertedHinge = true;
                }
                _uCols[count++] = u;
            }
            if (!insertedHinge)
                hingeIdx = progress >= 0.5f ? count - 1 : 0;

            var w = rect.width;
            var h = rect.height;

            // Fixed lower seam and intact right section (u >= progress): 0px deviation from CardPackClosed.
            for (var i = 0; i < count; i++)
            {
                var u = _uCols[i];
                var tearV = EvaluateTearV(u);
                _fixedSeamY[i] = rect.yMin + tearV * h;
                _liftedSeamX[i] = rect.xMin + u * w;
                _liftedSeamY[i] = _fixedSeamY[i];
                _upDirX[i] = 0f;
                _upDirY[i] = 1f;
                _stripHeightScale[i] = 1f;
                _foldSheen[i] = 0f;
            }

            if (hingeIdx <= 0)
                return count;

            // Arc-length-preserving peel curve marching leftward from active tear hinge (u = progress) to u = 0.
            for (var i = hingeIdx - 1; i >= 0; i--)
            {
                var segLen = (_uCols[i + 1] - _uCols[i]) * w;
                var dMid = Mathf.Max(0f, progress - 0.5f * (_uCols[i] + _uCols[i + 1]));
                var dNode = Mathf.Max(0f, progress - _uCols[i]);

                // Clockwise tilt lifts the torn left segment cleanly upward while staying tangent at the hinge.
                var flutterDeg = Mathf.Sin(_flutterTime * 7.5f + dNode * 5.2f) * 1.15f * dNode * progress;
                var bendDeg = 25f * (1f - Mathf.Exp(-dMid * 4.2f)) + 6.5f * dMid + flutterDeg;
                var bendRad = bendDeg * Mathf.Deg2Rad;
                var cos = Mathf.Cos(bendRad);
                var sin = Mathf.Sin(bendRad);

                _liftedSeamX[i] = _liftedSeamX[i + 1] - cos * segLen;
                _liftedSeamY[i] = _liftedSeamY[i + 1] + sin * segLen;

                var nodeBendDeg = 25f * (1f - Mathf.Exp(-dNode * 4.2f)) + 6.5f * dNode + flutterDeg;
                var nodeRad = nodeBendDeg * Mathf.Deg2Rad;
                _upDirX[i] = Mathf.Sin(nodeRad);
                _upDirY[i] = Mathf.Cos(nodeRad);

                // Subtle foil foreshortening as the torn strip curls slightly back out of plane.
                _stripHeightScale[i] = 1f - 0.14f * Mathf.Sin(Mathf.Clamp01(dNode) * Mathf.PI * 0.5f);

                // Specular foil bend highlight concentrated right behind the tear crease.
                var creasePeak = Mathf.Exp(-Mathf.Pow((dNode - 0.065f) / 0.06f, 2f));
                _foldSheen[i] = creasePeak * Mathf.Clamp01(progress * 4f);
            }

            return count;
        }

        private void PopulateLowerBody(
            VertexHelper vh, Rect rect, int colCount, int hingeIdx,
            float u0, float u1, float v0, float v1, Color tint)
        {
            var baseVert = vh.currentVertCount;
            var w = rect.width;
            var c32 = (Color32)tint;

            for (var i = 0; i < colCount; i++)
            {
                var u = _uCols[i];
                var tearV = EvaluateTearV(u);
                var x = rect.xMin + u * w;
                var uvX = Mathf.Lerp(u0, u1, u);
                var uvTop = Mathf.Lerp(v0, v1, tearV);

                // Subtle warm rim brightening along the freshly exposed jagged foil edge.
                var exposedEdge = _detachedMode || (i <= hingeIdx && _tearProgress > 0.01f);
                var topColor = exposedEdge
                    ? (Color32)Color.Lerp(tint, Color.Lerp(Color.white, _lightLeakColor, 0.55f), 0.24f * tint.a)
                    : c32;

                vh.AddVert(new Vector3(x, rect.yMin, 0f), c32, new Vector2(uvX, v0));
                vh.AddVert(new Vector3(x, _fixedSeamY[i], 0f), topColor, new Vector2(uvX, uvTop));
            }

            for (var i = 0; i < colCount - 1; i++)
            {
                var bl = baseVert + i * 2;
                var tl = bl + 1;
                var br = bl + 2;
                var tr = bl + 3;
                vh.AddTriangle(bl, tl, tr);
                vh.AddTriangle(bl, tr, br);
            }
        }

        private void PopulateUpperTearStrip(
            VertexHelper vh, Rect rect, int colCount, int hingeIdx,
            float u0, float u1, float v0, float v1, Color tint)
        {
            var baseVert = vh.currentVertCount;
            var h = rect.height;
            var vertsPerCol = UpperStripRows + 1;
            var sheenTint = Color.Lerp(Color.white, _lightLeakColor, 0.45f);

            for (var i = 0; i < colCount; i++)
            {
                var u = _uCols[i];
                var tearV = EvaluateTearV(u);
                var uvX = Mathf.Lerp(u0, u1, u);
                var stripH = (1f - tearV) * h * _stripHeightScale[i];
                var baseX = _liftedSeamX[i];
                var baseY = _liftedSeamY[i];
                var upX = _upDirX[i];
                var upY = _upDirY[i];
                var isTorn = i < hingeIdx && _tearProgress > 0.005f;
                var dNode = isTorn ? Mathf.Max(0f, _tearProgress - u) : 0f;

                for (var r = 0; r <= UpperStripRows; r++)
                {
                    var frac = r / (float)UpperStripRows;
                    var vLocal = Mathf.Lerp(tearV, 1f, frac);
                    var uvY = Mathf.Lerp(v0, v1, vLocal);

                    // Progressive subtle curl across the vertical thickness of the peeled strip.
                    var curlExtra = isTorn ? frac * frac * 0.16f * Mathf.Clamp01(dNode * 2.2f) : 0f;
                    var cCos = Mathf.Cos(curlExtra);
                    var cSin = Mathf.Sin(curlExtra);
                    var rUpX = upX * cCos + upY * cSin;
                    var rUpY = -upX * cSin + upY * cCos;

                    var dist = frac * stripH;
                    var vx = baseX + rUpX * dist;
                    var vy = baseY + rUpY * dist;

                    var vertColor = tint;
                    if (isTorn)
                    {
                        // Light-kissed torn lower rim + foil specular crease gleam, slight underside depth near far top.
                        var rimBoost = (1f - frac) * (1f - frac) * 0.28f;
                        var highlight = Mathf.Clamp01(_foldSheen[i] * 0.35f + rimBoost);
                        vertColor = Color.Lerp(tint, WithAlpha(sheenTint, tint.a), highlight);
                        if (frac > 0.65f && dNode > 0.25f)
                        {
                            var shade = (frac - 0.65f) / 0.35f * Mathf.Clamp01((dNode - 0.25f) * 1.4f) * 0.14f;
                            vertColor = Color.Lerp(vertColor, new Color(0.10f, 0.12f, 0.20f, tint.a), shade);
                        }
                    }

                    vh.AddVert(new Vector3(vx, vy, 0f), (Color32)vertColor, new Vector2(uvX, uvY));
                }
            }

            for (var i = 0; i < colCount - 1; i++)
            {
                for (var r = 0; r < UpperStripRows; r++)
                {
                    var bl = baseVert + i * vertsPerCol + r;
                    var tl = bl + 1;
                    var br = baseVert + (i + 1) * vertsPerCol + r;
                    var tr = br + 1;
                    vh.AddTriangle(bl, tl, tr);
                    vh.AddTriangle(bl, tr, br);
                }
            }
        }

        private void PopulateInteriorMouth(VertexHelper vh, Rect rect, int colCount, int hingeIdx, Color tint)
        {
            if (!_detachedMode && (_tearProgress <= 0.008f || hingeIdx <= 0))
                return;

            var maxCol = _detachedMode ? colCount - 1 : hingeIdx;
            if (maxCol < 1)
                return;

            var baseVert = vh.currentVertCount;
            var w = rect.width;
            var intensity = _detachedMode ? 1f : Mathf.Pow(Mathf.Clamp01(_tearProgress), 0.75f);
            var coreWhite = Color.Lerp(_lightLeakColor, Color.white, 0.72f);
            var outerGlow = _lightLeakColor;
            var pulse = _detachedMode ? (0.85f + 0.15f * Mathf.Sin(_flutterTime * 14f)) : 1f;

            // 3 vertical rows tracing the exact wedge between stationary lower lip and lifted upper strip:
            // row 0: tucked slightly behind lower lip (deep bright core)
            // row 1: radiant inner slit heart
            // row 2: soft luminous glow kissing the lifted upper strip (or cresting above mouth when detached)
            for (var i = 0; i <= maxCol; i++)
            {
                var u = _uCols[i];
                var baseX = rect.xMin + u * w;
                var fixedY = _fixedSeamY[i];

                // Softly taper outer left/right corners so light never bleeds past the foil side edges.
                var sideMask = Mathf.Clamp01(Mathf.Min(u / 0.04f, (1f - u) / 0.04f));
                var tipFade = _detachedMode ? 1f : Mathf.Clamp01((_tearProgress - u) / 0.04f + 0.25f);
                var alpha = intensity * pulse * sideMask * tipFade * tint.a;

                float topX;
                float topY;
                if (_detachedMode)
                {
                    topX = baseX;
                    topY = fixedY + Mathf.Lerp(18f, 34f, sideMask) * pulse;
                }
                else
                {
                    topX = _liftedSeamX[i];
                    topY = Mathf.Max(fixedY + 4f, _liftedSeamY[i] + 2f);
                }

                var midX = Mathf.Lerp(baseX, topX, 0.36f);
                var midY = Mathf.Lerp(fixedY, topY, 0.36f);

                var cBottom = (Color32)WithAlpha(coreWhite, alpha * 0.96f);
                var cMid = (Color32)WithAlpha(Color.Lerp(outerGlow, Color.white, 0.40f), alpha * 0.84f);
                var cTop = (Color32)WithAlpha(outerGlow, _detachedMode ? 0f : alpha * 0.22f);

                vh.AddVert(new Vector3(baseX, fixedY - 5f, 0f), cBottom, new Vector2(u, 0f));
                vh.AddVert(new Vector3(midX, midY, 0f), cMid, new Vector2(u, 0.5f));
                vh.AddVert(new Vector3(topX, topY, 0f), cTop, new Vector2(u, 1f));
            }

            for (var i = 0; i < maxCol; i++)
            {
                var c0 = baseVert + i * 3;
                var c1 = baseVert + (i + 1) * 3;
                vh.AddTriangle(c0, c0 + 1, c1 + 1);
                vh.AddTriangle(c0, c1 + 1, c1);
                vh.AddTriangle(c0 + 1, c0 + 2, c1 + 2);
                vh.AddTriangle(c0 + 1, c1 + 2, c1 + 1);
            }
        }

        private void ResolveUvBounds(out float u0, out float u1, out float v0, out float v1)
        {
            if (_sprite == null || _sprite.texture == null)
            {
                u0 = 0f;
                u1 = 1f;
                v0 = 0f;
                v1 = 1f;
                return;
            }
            var tex = _sprite.texture;
            var texW = Mathf.Max(1f, tex.width);
            var texH = Mathf.Max(1f, tex.height);
            var tight = ResolveTightClosedRect(_sprite);
            u0 = tight.xMin / texW;
            u1 = tight.xMax / texW;
            v0 = tight.yMin / texH;
            v1 = tight.yMax / texH;
        }

        private static Color WithAlpha(Color color, float alpha) =>
            new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
    }
}
