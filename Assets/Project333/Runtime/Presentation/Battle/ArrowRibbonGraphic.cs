using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // CC-20261219-09: one smooth band of the targeting arrow (shadow, outline, body or flowing core). A quadratic
    // curve is sampled into a tapered quad strip; U runs along the curve in canvas units so a repeating texture
    // (the core's chevrons) keeps its size on short and long arrows and can scroll toward the target.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArrowRibbonGraphic : MaskableGraphic
    {
        public const int SampleCount = 32;

        private Vector2 _start;
        private Vector2 _control;
        private Vector2 _end;
        private float _fromT;
        private float _toT = 1f;
        private float _startWidth = 10f;
        private float _endWidth = 20f;
        private Color _startColor = Color.white;
        private Color _endColor = Color.white;
        private float _uvTileLength = 64f;
        private float _uvOffset;
        private Texture _texture;
        private bool _hasCurve;
        private bool _hasStyle;
        private readonly Vector2[] _points = new Vector2[SampleCount];
        private readonly float[] _lengths = new float[SampleCount];

        internal int VerticesDirtyCount { get; private set; }

        public override Texture mainTexture => _texture != null ? _texture : s_WhiteTexture;

        public void SetTexture(Texture texture)
        {
            if (_texture == texture) return;
            _texture = texture;
            SetMaterialDirty();
        }

        public void SetCurve(Vector2 start, Vector2 control, Vector2 end, float fromT, float toT)
        {
            var clampedFromT = Mathf.Clamp01(fromT);
            var clampedToT = Mathf.Clamp(toT, clampedFromT, 1f);
            if (_hasCurve &&
                _start == start &&
                _control == control &&
                _end == end &&
                Mathf.Approximately(_fromT, clampedFromT) &&
                Mathf.Approximately(_toT, clampedToT))
            {
                return;
            }

            _hasCurve = true;
            _start = start;
            _control = control;
            _end = end;
            _fromT = clampedFromT;
            _toT = clampedToT;
            VerticesDirtyCount++;
            SetVerticesDirty();
        }

        public void SetStyle(float startWidth, float endWidth, Color startColor, Color endColor, float uvTileLength = 64f, float uvOffset = 0f)
        {
            var clampedStartWidth = Mathf.Max(0f, startWidth);
            var clampedEndWidth = Mathf.Max(0f, endWidth);
            var clampedUvTileLength = Mathf.Max(1f, uvTileLength);
            if (_hasStyle &&
                Mathf.Approximately(_startWidth, clampedStartWidth) &&
                Mathf.Approximately(_endWidth, clampedEndWidth) &&
                _startColor == startColor &&
                _endColor == endColor &&
                Mathf.Approximately(_uvTileLength, clampedUvTileLength) &&
                Mathf.Approximately(_uvOffset, uvOffset))
            {
                return;
            }

            _hasStyle = true;
            _startWidth = clampedStartWidth;
            _endWidth = clampedEndWidth;
            _startColor = startColor;
            _endColor = endColor;
            _uvTileLength = clampedUvTileLength;
            _uvOffset = uvOffset;
            VerticesDirtyCount++;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_toT - _fromT <= 0.0001f) return;

            for (var i = 0; i < SampleCount; i++)
            {
                var t = Mathf.Lerp(_fromT, _toT, i / (float)(SampleCount - 1));
                _points[i] = Evaluate(t);
                _lengths[i] = i == 0 ? 0f : _lengths[i - 1] + Vector2.Distance(_points[i - 1], _points[i]);
            }

            var total = Mathf.Max(0.0001f, _lengths[SampleCount - 1]);
            for (var i = 0; i < SampleCount; i++)
            {
                var previous = _points[Mathf.Max(0, i - 1)];
                var next = _points[Mathf.Min(SampleCount - 1, i + 1)];
                var direction = next - previous;
                if (direction.sqrMagnitude < 0.0001f) direction = Vector2.right;
                direction.Normalize();
                var normal = new Vector2(-direction.y, direction.x);
                var progress = _lengths[i] / total;
                var halfWidth = Mathf.Lerp(_startWidth, _endWidth, progress) * 0.5f;
                var color = Color.Lerp(_startColor, _endColor, progress) * this.color;
                var u = _lengths[i] / _uvTileLength - _uvOffset;
                vh.AddVert(_points[i] + normal * halfWidth, color, new Vector2(u, 1f));
                vh.AddVert(_points[i] - normal * halfWidth, color, new Vector2(u, 0f));
                if (i == 0) continue;
                var index = i * 2;
                vh.AddTriangle(index - 2, index - 1, index);
                vh.AddTriangle(index - 1, index + 1, index);
            }
        }

        private Vector2 Evaluate(float t)
        {
            var omt = 1f - t;
            return omt * omt * _start + 2f * omt * t * _control + t * t * _end;
        }
    }
}
