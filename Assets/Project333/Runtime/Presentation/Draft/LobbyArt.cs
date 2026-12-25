using UnityEngine;
using UnityEngine.UI;
using Style = Project333.Runtime.Presentation.Startup.StartMenuStyle;

namespace Project333.Runtime.Presentation.Draft
{
    internal static class LobbyArt
    {
        public enum Mark { Win, Loss, Sword, Chest, Scale, Coin, Pack, Shard, Ticket }
        private static readonly Sprite[] Cache = new Sprite[9];

        public static Sprite Icon(Mark mark)
        {
            int i = (int)mark;
            if (Cache[i] != null) return Cache[i];
            string[] art;
            switch (mark)
            {
                case Mark.Win: art = new[]{"#.....#..#......","#.....#.........","#.....#..#..###.","#..#..#..#..#..#","#..#..#..#..#..#","#..#..#..#..#..#",".##.##...#..#..#"}; break;
                case Mark.Loss: art = new[]{"#..................","#..................","#.....##...###..###","#....#..#.#....#...","#....#..#..##...##.","#....#..#....#....#","####..##..###..###."}; break;
                case Mark.Sword: art = new[]{"..........##",".........###","........###.",".......###..","......###...",".....###....",".#..###.....","..####......","...##.......","..#.##......","##...#......","##.........."}; break;
                case Mark.Chest: art = new[]{"..##########..",".##.#....#.##.","##..#....#..##","#...#....#...#","##############","#....####....#","#####.##.#####","#.#..####..#.#","#.#........#.#","##############"}; break;
                case Mark.Scale: art = new[]{"......#......","..#########..","..#...#...#..",".#.#..#..#.#.","#...#.#.#...#","#####.#.#####",".###..#..###.","......#......","....#####...."}; break;
                case Mark.Coin: art = new[]{"..#####..",".##...##.","##..#..##","#..###..#","#.#####.#","#.......#","##.....##",".##...##.","..#####.."}; break;
                case Mark.Pack: art = new[]{"########","#......#","#..##..#","#.####.#","########","#.####.#","#..##..#","#......#","########"}; break;
                case Mark.Shard: art = new[]{"......##.","....####.","..######.","#########",".#######.","..####...","..##.....",".#......."}; break;
                default: art = new[]{"############","#.......#..#","##..#...#.##",".#.###....#.","##..#...#.##","#.......#..#","############"}; break;
            }
            bool badge = i < 2;
            int w = badge ? 27 : art[0].Length, h = badge ? 13 : art.Length;
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,hideFlags=HideFlags.HideAndDontSave};
            var ink = i==0 ? new Color(1,.85f,.41f) : new Color(1,.59f,.51f);
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                int a=x-(w-art[0].Length)/2, b=y-(h-art.Length)/2;
                int edge=Mathf.Min(x,w-1-x)+Mathf.Min(y,h-1-y);
                var color=Color.clear;
                if (badge && edge>=2)
                    color = x==0 || y==0 || x==w-1 || y==h-1 || edge==2 ? ink :
                        i==0 ? new Color(.26f,.17f,.06f) : new Color(.3f,.075f,.1f);
                if (b>=0 && b<art.Length && a>=0 && a<art[b].Length && art[b][a]=='#')
                    color = badge ? ink : Color.white;
                texture.SetPixel(x,h-1-y,color);
            }
            texture.Apply(false,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f);
            sprite.hideFlags=HideFlags.HideAndDontSave;
            return Cache[i]=sprite;
        }

        public static Image Swords(RectTransform parent, Vector2 anchor, Vector2 pos, int size)
        {
            var first=Style.Decoration(parent,"CrossedSwords",anchor,pos,Vector2.one*size,Icon(Mark.Sword),Style.Gold);
            var second=Style.Decoration(first.rectTransform,"Steel",Vector2.one*.5f,Vector2.zero,Vector2.one*size,Icon(Mark.Sword),Color.white);
            second.rectTransform.localScale=new Vector3(-1,1,1);
            return first;
        }

        public static void Place(RectTransform r,float x,float y,float right,float top)
        {
            r.anchorMin=new Vector2(x,y);
            r.anchorMax=new Vector2(right,top);
            r.offsetMin=r.offsetMax=Vector2.zero;
        }

        public static Text Label(RectTransform parent,string name,Font font,int size,Color color,
            float left,float bottom,float right,float top,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var t=new GameObject(name,typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent,false);
            Place(t.rectTransform,left,bottom,right,top);
            t.font=font;
            t.color=color;
            t.fontSize=t.resizeTextMaxSize=size;
            t.resizeTextMinSize=14;
            t.resizeTextForBestFit=true;
            t.alignment=align;
            t.supportRichText=false;
            t.raycastTarget=false;
            return t;
        }

        public static Button Action(RectTransform parent,Font font,float left,float bottom,float right,float top)
        {
            var plate=Style.Decoration(parent,"Retry",Vector2.zero,Vector2.zero,Vector2.one,null,Color.white);
            Place(plate.rectTransform,left,bottom,right,top);
            Style.Frame(plate);
            plate.raycastTarget=true;
            var button=plate.gameObject.AddComponent<Button>();
            button.targetGraphic=plate;
            Style.PressTint(button);
            Label(plate.rectTransform,"Text",font,24,Style.Gold,0,0,1,1).text=Localization.After333Localization.T("draft.lobby_retry");
            return button;
        }
    }
}