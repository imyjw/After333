using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    internal static class CombatLogPixels
    {
        private static Sprite s_panel;
        private static Sprite s_border;
        private static Sprite s_badge;

        public static Sprite Panel => s_panel != null ? s_panel : s_panel = Frame(6, false);
        public static Sprite Border => s_border != null ? s_border : s_border = Frame(6, true);
        public static Sprite Badge => s_badge != null ? s_badge : s_badge = Frame(2, false);

        // Keep the stair steps at native resolution while the centre stretches.
        private static Sprite Frame(int corner, bool outline)
        {
            int size = corner * 2 + 3;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Min(x, size - 1 - x);
                int dy = Mathf.Min(y, size - 1 - y);
                int edge = (dx / 2 + dy / 2) * 2 - corner;
                if (edge >= 0 && (!outline || dx == 0 || dy == 0 ||
                    (edge == 0 && (dx % 2 == 0 || dy % 2 == 0))))
                    pixels[y * size + x] = Color.white;
            }

            return Make(outline ? "LogBorder" : "LogFill", pixels, size, Vector4.one * (corner + 1));
        }

        // Called only on a row icon cache miss. Shared card and resource art stays untouched.
        public static Sprite CreateIcon(CombatLogRowIcon icon)
        {
            string rows = icon switch
            {
                CombatLogRowIcon.Attack =>
                    "WW........WW" +
                    "WWS......SWW" +
                    ".SWW....SWW." +
                    "..SWW..SWW.." +
                    "...SWWSWW..." +
                    ".G..SWWSS.G." +
                    ".GG.SWWS.GG." +
                    "..GGWSWWSG.." +
                    "..SGG..GGS.." +
                    ".GS.G..G.SG." +
                    "GG........GG" +
                    "G..........G",
                CombatLogRowIcon.Summon =>
                    "....YYYY...." +
                    "....YGGG...." +
                    "....YGGG...." +
                    "....YGGG...." +
                    ".YYYYYYYYYY." +
                    "..GGGGGGGG.." +
                    "...GGGGGG..." +
                    "....GGGG...." +
                    ".....GG....." +
                    "............" +
                    ".BBBBBBBBBB." +
                    ".SSSSSSSSSS.",
                CombatLogRowIcon.Build =>
                    "............" +
                    ".YY..YY..YY." +
                    ".YG..YG..YG." +
                    ".YYYYYYYYYG." +
                    ".GGGGGGGGGG." +
                    "..YGGGGGGD.." +
                    "..YGGGGGGD.." +
                    "..YGG..GGD.." +
                    "..YG....GD.." +
                    "..YG....GD.." +
                    ".GGG....GGG." +
                    "............",
                CombatLogRowIcon.Spell =>
                    "........B..." +
                    ".......BWB.." +
                    "..W...BWWWB." +
                    ".WBW...BWB.." +
                    "..W...GGB..." +
                    ".....WGG..B." +
                    "....GGS....." +
                    "...GGS...W.." +
                    "..GGS......." +
                    ".GGS........" +
                    "GGD........." +
                    "DD..........",
                CombatLogRowIcon.Heal =>
                    "............" +
                    "....LLLL...." +
                    "....LHHH...." +
                    "....LHHH...." +
                    ".LLLLLLHHHH." +
                    ".LHHHHHHHHH." +
                    ".LHHHHHHHHH." +
                    ".HHHHHHHHHH." +
                    "....HHHH...." +
                    "....HHHH...." +
                    "....HHHH...." +
                    "............",
                CombatLogRowIcon.Skull =>
                    "....WWWW...." +
                    "..WWWWWWWW.." +
                    ".WWWWWWWWWW." +
                    ".WWWWWWWWWS." +
                    ".W...WW...S." +
                    ".W...WW...S." +
                    ".WS.SWWSS.S." +
                    "..WWW..WWS.." +
                    "...WWWWWS..." +
                    "...W.WW.S..." +
                    "...S.SS.S..." +
                    "............",
                CombatLogRowIcon.Move =>
                    ".......B...." +
                    ".......WB..." +
                    ".......WWB.." +
                    ".BBBBBBWWWB." +
                    ".SSSSSSSSB.." +
                    ".......SB..." +
                    "....B......." +
                    "...BWBBBBBB." +
                    "..BWWSSSSSS." +
                    ".BWWB......." +
                    "..BS........" +
                    "...S........",
                CombatLogRowIcon.Trap =>
                    "............" +
                    ".W........W." +
                    ".WW......WW." +
                    ".WS.W..W.SW." +
                    ".SS.WW.W.SS." +
                    ".SW.SS.S.WS." +
                    "..SW.GG.WS.." +
                    "..SSGGGGSS.." +
                    "...SSDDSS..." +
                    ".GGGGGGGGGG." +
                    ".DDDDDDDDDD." +
                    "............",
                _ => null,
            };
            if (rows == null) return null;
            const int size = 12;
            var pixels = new Color32[size * size];
            for (int i = 0; i < rows.Length; i++)
            {
                pixels[(size - 1 - i / size) * size + i % size] = rows[i] switch
                {
                    'W' => new Color32(239, 249, 255, 255),
                    'S' => new Color32(129, 162, 196, 255),
                    'Y' => new Color32(255, 239, 157, 255),
                    'G' => new Color32(255, 193, 74, 255),
                    'D' => new Color32(166, 91, 41, 255),
                    'B' => new Color32(94, 211, 255, 255),
                    'L' => new Color32(183, 255, 200, 255),
                    'H' => new Color32(66, 225, 136, 255),
                    _ => default,
                };
            }

            return Make("Log" + icon, pixels, size, Vector4.zero);
        }

        private static Sprite Make(string name, Color32[] pixels, int size, Vector4 border)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f,
                100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
