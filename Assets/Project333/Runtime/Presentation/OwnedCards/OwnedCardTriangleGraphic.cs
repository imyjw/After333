using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>Flat upward triangle filling its RectTransform (owned-card detail tiers and the Level Up arrow).</summary>
    // uGUI no longer adds a CanvasRenderer for Graphic subclasses; without one nothing is drawn.
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class OwnedCardTriangleGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            var vertex = UIVertex.simpleVert;
            vertex.color = color;

            vertex.position = new Vector3(rect.xMin, rect.yMin);
            vh.AddVert(vertex);
            vertex.position = new Vector3(rect.center.x, rect.yMax);
            vh.AddVert(vertex);
            vertex.position = new Vector3(rect.xMax, rect.yMin);
            vh.AddVert(vertex);
            vh.AddTriangle(0, 1, 2);
        }
    }
}
