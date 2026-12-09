using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation
{
    // Draws a Simple Image like CSS "background-size: cover": the sprite keeps its
    // aspect ratio and fills the whole rect. On screens wider than the art only the
    // bottom is cropped (the top with the logo/castles is never cut, user decision
    // 2026-12-08); on narrower screens the sides are cropped evenly. The RectTransform
    // is untouched, so full-bleed/safe-area anchors still apply.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class CoverImageMeshEffect : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh == null || vh.currentVertCount == 0) return;
            var image = graphic as Image;
            if (image == null || image.type != Image.Type.Simple || image.preserveAspect) return;
            var sprite = image.overrideSprite;
            if (sprite == null) return;

            var rect = graphic.rectTransform.rect;
            var crop = CalculateCoverCrop(rect.size, sprite.rect.size);
            var outer = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            var vertex = new UIVertex();
            for (var i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                var u = crop.xMin + Mathf.InverseLerp(rect.xMin, rect.xMax, vertex.position.x) * crop.width;
                var v = crop.yMin + Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y) * crop.height;
                vertex.uv0 = new Vector4(Mathf.Lerp(outer.x, outer.z, u), Mathf.Lerp(outer.y, outer.w, v), 0f, 0f);
                vh.SetUIVertex(vertex, i);
            }
        }

        // Normalized source region (0..1, y up) that covers targetSize without distortion.
        public static Rect CalculateCoverCrop(Vector2 targetSize, Vector2 sourceSize)
        {
            if (targetSize.x <= 0f || targetSize.y <= 0f || sourceSize.x <= 0f || sourceSize.y <= 0f)
            {
                return new Rect(0f, 0f, 1f, 1f);
            }

            var targetAspect = targetSize.x / targetSize.y;
            var sourceAspect = sourceSize.x / sourceSize.y;
            if (targetAspect > sourceAspect)
            {
                // Keep the top edge (yMax = 1): only the bottom of the art is cut.
                var height = sourceAspect / targetAspect;
                return new Rect(0f, 1f - height, 1f, height);
            }

            var width = targetAspect / sourceAspect;
            return new Rect((1f - width) * 0.5f, 0f, width, 1f);
        }
    }
}
