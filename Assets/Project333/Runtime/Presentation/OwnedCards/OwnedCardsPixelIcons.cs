using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>
    /// Cached, crisp FilterMode.Point procedural pixel-art sprites used exclusively by the OwnedCards scene
    /// (search icon, clear X, empty-deck illustration, mini card icon, no-effect flourish, cyan flame flicker).
    /// Generated in memory with HideFlags.HideAndDontSave; never mutates saved project assets.
    /// </summary>
    public static class OwnedCardsPixelIcons
    {
        private static readonly Dictionary<string, Sprite> s_cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => s_cache.Clear();

        public static Sprite MagnifyingGlass() => GetPattern("magnifier", new[]
        {
            "....XXXXXX......",
            "..XX......XX....",
            ".X..XX......X...",
            ".X.X.........X..",
            "X..X..........X.",
            "X.............X.",
            "X.............X.",
            "X.............X.",
            ".X...........X..",
            ".X..........XX..",
            "..XX......XXX...",
            "....XXXXXX..XX..",
            ".............XX.",
            "..............XX",
            "...............X",
            "................"
        }, FilterMode.Point);

        public static Sprite ClearCross() => GetPattern("clear_x", new[]
        {
            "XX........XX",
            "XXX......XXX",
            ".XXX....XXX.",
            "..XXX..XXX..",
            "...XXXXXX...",
            "....XXXX....",
            "....XXXX....",
            "...XXXXXX...",
            "..XXX..XXX..",
            ".XXX....XXX.",
            "XXX......XXX",
            "XX........XX"
        }, FilterMode.Point);

        public static Sprite UpArrow() => GetPattern("up_arrow", new[]
        {
            ".....XX.....",
            "....XXXX....",
            "...XXXXXX...",
            "..XXXXXXXX..",
            ".XXXXXXXXXX.",
            "XXXXXXXXXXXX",
            "....XXXX....",
            "....XXXX....",
            "....XXXX....",
            "....XXXX....",
            "....XXXX....",
            "....XXXX...."
        }, FilterMode.Point);

        public static Sprite MiniCard() => GetPattern("mini_card", new[]
        {
            ".XXXXXXXXXXXX.",
            "XX..........XX",
            "X..XXXXXXXX..X",
            "X..X......X..X",
            "X..X..XX..X..X",
            "X..X.XXXX.X..X",
            "X..X..XX..X..X",
            "X..X......X..X",
            "X..XXXXXXXX..X",
            "X............X",
            "X..XXXXXXXX..X",
            "X............X",
            "X..XXXXXX....X",
            "X............X",
            "XX..........XX",
            ".XXXXXXXXXXXX."
        }, FilterMode.Point);

        public static Sprite FreeZero() => GetPattern("free_zero", new[]
        {
            "....XXXXXX....",
            "..XX......XX..",
            ".X...XXXX...X.",
            ".X..XX..XX..X.",
            "X..XX....XX..X",
            "X..XX...XXX..X",
            "X..XX..XXXX..X",
            "X..XXXX..XX..X",
            "X..XXX...XX..X",
            "X..XX....XX..X",
            ".X..XX..XX..X.",
            ".X...XXXX...X.",
            "..XX......XX..",
            "....XXXXXX...."
        }, FilterMode.Point);

        public static Sprite DiamondOrnament() => GetPattern("diamond_ornament", new[]
        {
            ".....XX.....",
            "....XXXX....",
            "...XX..XX...",
            "..XX.XX.XX..",
            ".XX.XXXX.XX.",
            "XX..XXXX..XX",
            "XX..XXXX..XX",
            ".XX.XXXX.XX.",
            "..XX.XX.XX..",
            "...XX..XX...",
            "....XXXX....",
            ".....XX....."
        }, FilterMode.Point);

        public static Sprite MagicMote() => GetPattern("magic_mote", new[]
        {
            "..XX..",
            ".XXXX.",
            "XXXXXX",
            "XXXXXX",
            ".XXXX.",
            "..XX.."
        }, FilterMode.Point);

        public static Sprite DamageDot() => GetPattern("damage_dot", new[]
        {
            "...XXXX...",
            ".XXXXXXXX.",
            "XXXXXXXXXX",
            "XXXXXXXXXX",
            "XXXXXXXXXX",
            "XXXXXXXXXX",
            "XXXXXXXXXX",
            "XXXXXXXXXX",
            ".XXXXXXXX.",
            "...XXXX..."
        }, FilterMode.Point);

        public static Sprite EmptyDeckIllustration()
        {
            const string key = "empty_deck_illus";
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int w = 48, h = 40;
            var pixels = new Color32[w * h];
            var frame = new Color32(142, 184, 186, 210);
            var inner = new Color32(42, 78, 88, 120);
            var backCard = new Color32(84, 122, 128, 150);
            var gold = new Color32(214, 174, 92, 200);

            void Put(int x, int y, Color32 c)
            {
                if (x >= 0 && x < w && y >= 0 && y < h) pixels[(h - 1 - y) * w + x] = c;
            }

            // Back tilted card silhouette (left shadow card)
            for (var y = 6; y <= 33; y++)
            for (var x = 7; x <= 25; x++)
            {
                var border = x == 7 || x == 25 || y == 6 || y == 33;
                if (border) Put(x, y, backCard);
            }

            // Front main dashed empty card slot
            for (var y = 4; y <= 35; y++)
            for (var x = 15; x <= 39; x++)
            {
                var onTopBottom = y == 4 || y == 35;
                var onLeftRight = x == 15 || x == 39;
                if (onTopBottom || onLeftRight)
                {
                    var dash = ((x + y) / 3) % 2 == 0;
                    if (dash) Put(x, y, frame);
                }
                else
                {
                    Put(x, y, inner);
                }
            }

            // Corner rivets
            foreach (var cx in new[] { 15, 39 })
            foreach (var cy in new[] { 4, 35 })
            {
                Put(cx, cy, gold);
                Put(cx + (cx == 15 ? 1 : -1), cy, gold);
                Put(cx, cy + (cy == 4 ? 1 : -1), gold);
            }

            // Subtle central diamond sigil inside the empty slot
            var mx = 27;
            var my = 19;
            for (var d = -5; d <= 5; d++)
            {
                var span = 5 - Mathf.Abs(d);
                Put(mx - span, my + d, gold);
                Put(mx + span, my + d, gold);
            }
            Put(mx, my, gold);

            return Store(key, w, h, pixels, FilterMode.Point);
        }

        public static Sprite CyanFlameFlicker()
        {
            const string key = "cyan_flame_flicker";
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int w = 24, h = 36;
            var pixels = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                var ny = y / (float)(h - 1); // 0=bottom, 1=top
                var halfWidth = (1f - ny) * (0.45f + 0.55f * Mathf.Sin(ny * Mathf.PI));
                for (var x = 0; x < w; x++)
                {
                    var nx = (x + 0.5f) / w * 2f - 1f;
                    var dist = halfWidth > 0.01f ? Mathf.Abs(nx) / halfWidth : 2f;
                    if (dist >= 1f) continue;
                    var a = Mathf.Clamp01((1f - dist) * (1f - ny * 0.65f));
                    var core = ny < 0.45f && dist < 0.5f;
                    var r = (byte)(core ? 210 : 90);
                    var g = (byte)(core ? 255 : 244);
                    var b = (byte)255;
                    var alpha = (byte)Mathf.RoundToInt(a * a * 230f);
                    pixels[y * w + x] = new Color32(r, g, b, alpha);
                }
            }
            return Store(key, w, h, pixels, FilterMode.Point);
        }

        public static Sprite SoftGlowCircle()
        {
            const string key = "soft_glow_circle";
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int size = 64;
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var nx = (x + 0.5f - half) / half;
                var ny = (y + 0.5f - half) / half;
                var r = Mathf.Sqrt(nx * nx + ny * ny);
                var falloff = Mathf.Clamp01(1f - r);
                var a = (byte)Mathf.RoundToInt(falloff * falloff * falloff * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
            return Store(key, size, size, pixels, FilterMode.Bilinear);
        }

        private static Sprite GetPattern(string key, string[] rows, FilterMode filterMode)
        {
            if (s_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var h = rows.Length;
            var w = rows[0].Length;
            var pixels = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                var row = rows[y];
                for (var x = 0; x < w && x < row.Length; x++)
                {
                    if (row[x] == 'X')
                        pixels[(h - 1 - y) * w + x] = new Color32(255, 255, 255, 255);
                }
            }
            return Store(key, w, h, pixels, filterMode);
        }

        private static Sprite Store(string key, int width, int height, Color32[] pixels, FilterMode filterMode)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "OwnedCardsPixelIcon_" + key,
                filterMode = filterMode,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            s_cache[key] = sprite;
            return sprite;
        }
    }
}
