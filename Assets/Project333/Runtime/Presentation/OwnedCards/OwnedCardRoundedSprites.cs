using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>
    /// White, anti-aliased rounded shapes for 9-sliced uGUI Images (owned-card window, user 2026-12-02).
    /// Generated in memory (never saved), so a radius change needs no new art asset. Tint with Image.color.
    /// </summary>
    public static class OwnedCardRoundedSprites
    {
        private const float PixelsPerUnit = 100f;
        private static readonly Dictionary<string, Sprite> s_cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);

        /// <summary>Filled rounded rectangle; slice borders equal the radius.</summary>
        public static Sprite Filled(int radius)
        {
            radius = Mathf.Max(2, radius);
            return Get("filled_" + radius, radius, (point, half) => Coverage(point, half, radius));
        }

        /// <summary>Rounded ring of <paramref name="thickness"/> px whose outer edge has <paramref name="radius"/>.</summary>
        public static Sprite Ring(int radius, int thickness)
        {
            radius = Mathf.Max(2, radius);
            thickness = Mathf.Clamp(thickness, 1, radius);
            return Get("ring_" + radius + "_" + thickness, radius, (point, half) =>
                Coverage(point, half, radius) - Coverage(point, half - thickness, Mathf.Max(0f, radius - thickness)));
        }

        /// <summary>Soft glow outside a rounded rectangle (transparent inside); stretch it <paramref name="glow"/> px past the target.</summary>
        public static Sprite OuterGlow(int radius, int glow)
        {
            radius = Mathf.Max(2, radius);
            glow = Mathf.Max(2, glow);
            var border = radius + glow;
            return Get("glow_" + radius + "_" + glow, border, (point, half) =>
            {
                var distance = SignedDistance(point, half - glow, radius);
                if (distance <= 0f) return 0f;
                var falloff = 1f - Mathf.Clamp01(distance / glow);
                return falloff * falloff;
            });
        }

        /// <summary>Darkening that fades inward from a rounded edge over <paramref name="band"/> px (center transparent).</summary>
        public static Sprite InnerShadow(int radius, int band)
        {
            radius = Mathf.Max(2, radius);
            band = Mathf.Max(2, band);
            var border = Mathf.Max(radius, band);
            return Get("inner_" + radius + "_" + band, border, (point, half) =>
            {
                var inside = Coverage(point, half, radius);
                var depth = -SignedDistance(point, half, radius);
                var falloff = 1f - Mathf.Clamp01(depth / band);
                return inside * falloff * falloff;
            });
        }

        /// <summary>Soft horizontal ellipse used as a ground shadow (simple, not sliced).</summary>
        public static Sprite SoftEllipse()
        {
            const string key = "ellipse";
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int width = 64, height = 24;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var nx = (x + .5f - width * .5f) / (width * .5f);
                    var ny = (y + .5f - height * .5f) / (height * .5f);
                    var falloff = 1f - Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny));
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Pow(falloff, .8f) * 255f));
                }
            }

            return Store(key, width, height, pixels, Vector4.zero);
        }

        /// <summary>Vertical bottom-to-top alpha gradient (opaque at bottom, transparent at top) for scroll hints.</summary>
        public static Sprite BottomFadeGradient()
        {
            const string key = "bottom_fade";
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int width = 2, height = 32;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                var t = 1f - y / (float)(height - 1); // y=0 is bottom in Unity textures
                var alpha = (byte)Mathf.RoundToInt(t * t * 255f);
                for (var x = 0; x < width; x++)
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
            }

            return Store(key, width, height, pixels, Vector4.zero);
        }

        /// <summary>Soft horizontal bell-curve highlight band for progress-bar shimmer.</summary>
        public static Sprite HorizontalShimmerBand()
        {
            const string key = "shimmer_band";
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int width = 32, height = 2;
            var pixels = new Color32[width * height];
            for (var x = 0; x < width; x++)
            {
                var nx = (x + .5f) / width * 2f - 1f;
                var a = Mathf.Clamp01(1f - nx * nx);
                var alpha = (byte)Mathf.RoundToInt(a * a * 255f);
                for (var y = 0; y < height; y++)
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
            }

            return Store(key, width, height, pixels, Vector4.zero);
        }

        /// <summary>Soft circular ring used for the upgrade-success rising wave around the left unit.</summary>
        public static Sprite SoftCircleRing()
        {
            const string key = "circle_ring";
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int size = 128;
            var pixels = new Color32[size * size];
            var half = size * .5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var nx = (x + .5f - half) / half;
                    var ny = (y + .5f - half) / half;
                    var r = Mathf.Sqrt(nx * nx + ny * ny);
                    var dist = Mathf.Abs(r - .78f);
                    var a = Mathf.Clamp01(1f - dist / .16f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * a * 255f));
                }
            }

            return Store(key, size, size, pixels, Vector4.zero);
        }

        /// <summary>Anti-aliased downward chevron (rotated '>' pointing down) for scroll-to-latest buttons.</summary>
        public static Sprite DownChevron()
        {
            const string key = "down_chevron";
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int width = 40, height = 22;
            var pixels = new Color32[width * height];
            var leftTop = new Vector2(7f, 16.5f);
            var apex = new Vector2(20f, 5.5f);
            var rightTop = new Vector2(33f, 16.5f);
            const float halfStroke = 2.6f;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var p = new Vector2(x + .5f, y + .5f);
                    var dist = Mathf.Min(DistanceToSegment(p, leftTop, apex), DistanceToSegment(p, apex, rightTop));
                    var alpha = Mathf.Clamp01(.5f - (dist - halfStroke) / 1.15f);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            return Store(key, width, height, pixels, Vector4.zero);
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var lenSq = ab.sqrMagnitude;
            if (lenSq <= 0.0001f) return Vector2.Distance(p, a);
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        public static void ApplySliced(UnityEngine.UI.Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = 1f;
        }

        private static Sprite Get(string key, int border, Func<Vector2, float, float> alphaAt)
        {
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            // 2 px of flat center between the four corners keeps every slice exact.
            var size = border * 2 + 2;
            var pixels = new Color32[size * size];
            var half = size * .5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var alpha = Mathf.Clamp01(alphaAt(new Vector2(x + .5f - half, y + .5f - half), half));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            return Store(key, size, size, pixels, new Vector4(border, border, border, border));
        }

        private static Sprite Store(string key, int width, int height, Color32[] pixels, Vector4 border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "OwnedCardRounded_" + key,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(.5f, .5f), PixelsPerUnit, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            s_cache[key] = sprite;
            return sprite;
        }

        // Signed distance to a centered rounded square with half-extent `half` and corner `radius` (negative inside).
        private static float SignedDistance(Vector2 point, float half, float radius)
        {
            if (half <= 0f) return float.MaxValue;
            var corner = Mathf.Min(radius, half);
            var q = new Vector2(Mathf.Abs(point.x) - (half - corner), Mathf.Abs(point.y) - (half - corner));
            var outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - corner;
        }

        // Anti-aliased coverage of the same rounded square.
        private static float Coverage(Vector2 point, float half, float radius)
        {
            return half <= 0f ? 0f : Mathf.Clamp01(.5f - SignedDistance(point, half, radius));
        }
    }
}
