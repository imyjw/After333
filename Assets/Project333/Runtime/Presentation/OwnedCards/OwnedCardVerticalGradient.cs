using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>Lightens the top and darkens the bottom of its Graphic's own mesh (owned-card window background).</summary>
    [DisallowMultipleComponent]
    public sealed class OwnedCardVerticalGradient : BaseMeshEffect
    {
        [SerializeField, Range(0f, 1f)] private float _topLighten = .12f;
        [SerializeField, Range(0f, 1f)] private float _bottomDarken = .2f;

        public void Configure(float topLighten, float bottomDarken)
        {
            _topLighten = Mathf.Clamp01(topLighten);
            _bottomDarken = Mathf.Clamp01(bottomDarken);
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var vertex = new UIVertex();
            var minY = float.MaxValue;
            var maxY = float.MinValue;
            for (var i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                minY = Mathf.Min(minY, vertex.position.y);
                maxY = Mathf.Max(maxY, vertex.position.y);
            }

            var height = Mathf.Max(.0001f, maxY - minY);
            for (var i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                var t = (vertex.position.y - minY) / height;
                Color color = vertex.color;
                var shaded = Color.Lerp(Color.Lerp(color, Color.black, _bottomDarken), Color.Lerp(color, Color.white, _topLighten), t);
                shaded.a = color.a;
                vertex.color = shaded;
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
