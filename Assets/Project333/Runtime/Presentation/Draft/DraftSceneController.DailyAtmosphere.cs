using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Style = Project333.Runtime.Presentation.Startup.StartMenuStyle;

namespace Project333.Runtime.Presentation.Draft
{
    public sealed partial class DraftSceneController
    {
        private Sprite _gateSprite, _checkSprite, _fireSprite, _softSprite;
        private readonly Image[] _fire = new Image[4], _glow = new Image[4], _dust = new Image[20], _relics = new Image[4];
        private Image _fog, _portal, _flight;
        private Transform _pulseTarget;
        private Color _fireColor;

        private static Sprite DailyPixels(string[] rows, params Color[] palette)
        {
            var tex = new Texture2D(rows[0].Length,rows.Length,TextureFormat.RGBA32,false);
            tex.filterMode = FilterMode.Point;
            for (int y=0;y<rows.Length;y++)
                for (int x=0;x<tex.width;x++)
                {
                    char p = rows[y][x];
                    tex.SetPixel(x,tex.height-1-y,p=='.' ? Color.clear : palette[p-'0']);
                }
            return MakeDailySprite(tex);
        }

        private static Sprite MakeDailySprite(Texture2D tex)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.Apply(false,true);
            var sprite = Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private void SetupDailyAtmosphere(RectTransform bg)
        {
            _gateSprite = DailyPixels(new[]{
                ".....000000.....","...0033443300...","..032214412230..",".03213000031230.",
                ".02100555500120.","0320055665500230","0330566666650330","0110566666650110",
                "0330566666650330","0220566666650220","0110566666650110","0330566666650330",
                "0210444444440120","0003333333333000",".01111111111110.","0333333333333330"
            },new Color32(23,22,32,255),new Color32(66,65,76,255),new Color32(118,119,130,255),
                new Color32(202,197,167,255),new Color32(255,194,79,255),new Color32(123,76,38,255),new Color32(21,19,27,255));
            _checkSprite = DailyPixels(new[]{"........00",".......000","......000.","00...000..","000.000...",".00000....","..000....."},new Color(.55f,.95f,.66f));
            _fireSprite = DailyPixels(new[]{
                "....0....","....00...","...000...",".0.010...",".000100.0","000111000","001121100","011222110","011222110",".1122211.","..11111.."
            },new Color(1,1,1,.42f),new Color(1,1,1,.85f),Color.white);
            var tex = new Texture2D(64,64,TextureFormat.RGBA32,false);
            for (int y=0;y<64;y++) for (int x=0;x<64;x++)
            {
                var f = Mathf.Clamp01(1-new Vector2(x-31.5f,y-31.5f).magnitude/32);
                tex.SetPixel(x,y,new Color(1,1,1,f*f));
            }
            _softSprite = MakeDailySprite(tex);
            _portal = Style.Decoration(bg,"Portal",new Vector2(.5f,.46f),Vector2.zero,new Vector2(620,650),_softSprite,Color.white);
            _fog = Style.Decoration(bg,"Mist",new Vector2(.5f,.13f),Vector2.zero,new Vector2(1200,185),_softSprite,new Color(.76f,.86f,.96f,.36f));
            _fog.preserveAspect = _portal.preserveAspect = false;
            for (int i=0;i<_fire.Length;i++)
            {
                float x = i<2 ? .027f : .214f;
                var a = new Vector2(i%2==0 ? x : 1-x,i<2 ? .65f : .575f);
                _glow[i] = Style.Decoration(bg,"Light"+i,a,Vector2.zero,Vector2.one*264,_softSprite,Color.white);
                _fire[i] = Style.Decoration(bg,"Flame"+i,a,Vector2.zero,new Vector2(40,62),_fireSprite,Color.white);
                _fire[i].preserveAspect = false;
                if (i<2)
                {
                    Style.Decoration(bg,"Sconce"+i,a,new Vector2(0,-49),new Vector2(17,44),null,new Color(.20f,.14f,.11f));
                    Style.Decoration(bg,"Brazier"+i,a,new Vector2(0,-31),new Vector2(51,12),null,new Color(.53f,.32f,.16f));
                    Style.Decoration(bg,"Rim"+i,a,new Vector2(0,-26),new Vector2(53,4),null,new Color(.95f,.70f,.36f));
                }
                var at = new Vector2(i%2==0 ? .037f : .963f,i<2 ? .075f : .041f);
                _relics[i] = Style.Decoration(bg,"Offering"+i,at,new Vector2(i<2 ? 0 : i%2==0 ? 35 : -35,0),
                    Vector2.one*(i<2 ? 61 : 45),null,new Color(.78f,.75f,.66f,.88f));
                _relics[i].preserveAspect = true;
                _relics[i].rectTransform.localRotation = Quaternion.Euler(0,0,i%2==0 ? 21 : -22);
            }
            for(int i=0;i<_dust.Length;i++)
                _dust[i] = Style.Decoration(bg,"Dust"+i,new Vector2((i*.38197f)%1,.02f),Vector2.zero,Vector2.one*(3+i%3),null,Color.white);
        }

        private void SetDailyLighting(string kind)
        {
            _fireColor = kind switch
            {
                "stardust" => new Color(1,.87f,.24f), "card_pack" => new Color(.37f,.72f,1),
                "tickets" => new Color(.33f,1,.78f), _ => new Color(1,.56f,.15f)
            };
            foreach (var item in _relics)
            {
                item.sprite = DailySprite(kind);
                item.enabled = item.sprite != null;
            }
            foreach (var item in _fire) item.color = Color.Lerp(_fireColor,Color.white,.18f);
            AnimateDailyRoom();
        }

        private void AnimateDailyRoom()
        {
            if (_portal == null) return;
            if (_dailyHeader != null && Mathf.Abs(_dailyHeader.rect.width-_dailyWidth)>.5f) LayoutDailyHeader();
            float t = Time.unscaledTime;
            Color tint = _fireColor;
            for(int i=0;i<_fire.Length;i++)
            {
                float wave = Mathf.Sin(t*5+i*2)*.074f + Mathf.Sin(t*11+i)*.048f;
                _fire[i].rectTransform.localScale = new Vector3(1-wave*.4f,1+wave,1);
                tint.a = .62f+wave;
                _glow[i].color = tint;
            }
            tint.a = .49f+.07f*Mathf.Sin(t*1.2f);
            _portal.color = tint;
            _fog.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t*.31f)*110,Mathf.Cos(t*.57f)*14);
            for (int i=0;i<_dust.Length;i++)
            {
                float phase = Mathf.Repeat(i*.173f+t*(.038f+i%5*.006f),1);
                _dust[i].rectTransform.anchoredPosition = new Vector2(36*Mathf.Sin(i+t*.68f),phase*924);
                tint.a = .82f*Mathf.Sin(phase*Mathf.PI);
                _dust[i].color = tint;
            }
        }

        private void StartDailyFlight(string kind)
        {
            string target = kind switch
            {
                "gold" => "ServerGoldIcon", "tickets" => "ServerTicketIcon", "stardust" => "StardustIcon",
                "card_pack" => "GeneralPackIcon", _ => null
            };
            if (_serverWalletText == null || target == null) return;
            var sprite = _lastAward != null && _lastAward.enabled ? _lastAward.sprite : DailySprite(kind);
            if (sprite == null) return;
            Transform origin = _lastAward != null && _lastAward.enabled ? _lastAward.transform : null;
            if (origin == null && _dailyStatus?.History != null && _dailyStatus.History.Length > 0 && _gates[0] != null)
                origin = _gates[Mathf.Clamp(_dailyStatus.History.Length - 1, 0, _gates.Length - 1)].transform;
            if (origin == null && _dailyPay != null) origin = _dailyPay.transform;
            var end = _serverWalletText.transform.Find(target) as RectTransform;
            if (origin != null && end != null && isActiveAndEnabled) StartCoroutine(FlyDailyReward(sprite, origin, end));
        }

        private IEnumerator FlyDailyReward(Sprite sprite, Transform originTransform, RectTransform end)
        {
            Canvas.ForceUpdateCanvases();
            if (_flight == null)
                _flight = Style.Decoration(transform,"DailyRewardFlight",Vector2.zero,Vector2.zero,Vector2.one*56,sprite,Color.white);
            _flight.sprite = sprite;
            _flight.gameObject.SetActive(true);
            _flight.transform.SetAsLastSibling();
            var origin = originTransform.position;
            float start = Time.unscaledTime;
            while (end != null && Time.unscaledTime-start<.72f)
            {
                float u = Mathf.SmoothStep(0,1,(Time.unscaledTime-start)/.72f);
                _flight.transform.position = Vector3.Lerp(origin,end.TransformPoint(end.rect.center),u) + transform.TransformVector(Vector3.left*(105*Mathf.Sin(u*Mathf.PI)));
                _flight.transform.localScale = Vector3.one*(1-.42f*u);
                yield return null;
            }
            _flight.gameObject.SetActive(false);
            _pulseTarget = end;
            start = Time.unscaledTime;
            while (end != null && Time.unscaledTime-start<.22f)
            {
                end.localScale = Vector3.one*(1+.19f*Mathf.Sin(Mathf.PI*(Time.unscaledTime-start)/.22f));
                yield return null;
            }
            if (end != null) end.localScale = Vector3.one;
            _pulseTarget = null;
        }

        private void ReleaseDailyArt()
        {
            if (_pulseTarget != null) _pulseTarget.localScale = Vector3.one;
            foreach (var sprite in new[] { _gateSprite,_checkSprite,_fireSprite,_softSprite })
            {
                if (sprite == null) continue;
                var texture = sprite.texture;
                if (UnityEngine.Application.isPlaying) { Destroy(sprite); Destroy(texture); }
                else { DestroyImmediate(sprite); DestroyImmediate(texture); }
            }
        }
    }
}
