using UnityEngine;

namespace Project333.Runtime.Presentation.Draft
{
    internal static class DeckGlyphs
    {
        private static readonly Sprite[] Cache = new Sprite[4];

        public static Sprite Get(int index)
        {
            if (Cache[index] != null) return Cache[index];
            string[] art;
            switch (index)
            {
                case 0: art = new[]{"....###....","..#######..",".#########.",".##.....##.",".####.####.","..#.#.#.#..","..#######..","....###....","..#######..",".#########.","###.....###"}; break;
                case 1: art = new[]{"##..###..##","##..###..##","###########",".#########.",".###...###.",".####.####.",".#########.",".###...###.",".###...###.","####...####","####...####"}; break;
                case 2: art = new[]{".....#.....","....###....","....###....","...#####...","..#######..","###..#..###","..#######..","...#####...","....###....","....###....",".....#....."}; break;
                default: art = new[]{"#.#.......#.#","###.......###",".#.#.....#.#.",".###.....###.","..#.#...#.#..","..###...###..","...#..#..#...","...#######...",".....###.....","..#########..","###.......###"}; break;
            }
            var texture = new Texture2D(art[0].Length,art.Length,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,hideFlags=HideFlags.HideAndDontSave};
            for (int y=0;y<art.Length;y++)
                for(int x=0;x<art[y].Length;x++)
                    texture.SetPixel(x,art.Length-1-y,art[y][x]=='#'?Color.white:Color.clear);
            texture.Apply(false,true);
            var sprite = Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return Cache[index]=sprite;
        }
    }
}
