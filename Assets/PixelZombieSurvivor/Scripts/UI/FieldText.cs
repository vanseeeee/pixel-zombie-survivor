using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace PixelZombieSurvivor.UI
{
    // One point-filtered sheet for the editor and the portable player.
    internal static class Signal
    {
        private static Texture2D texture;
        internal static Texture2D Sheet => texture ? texture : texture=Resources.Load<Texture2D>("Signal");
        private static readonly Dictionary<RectInt,Sprite> sprites=new Dictionary<RectInt,Sprite>();
        internal static Sprite Cut(int x,int y,int w,int h)
        {
            var key=new RectInt(x,y,w,h);
            if(!sprites.TryGetValue(key,out var sprite) || !sprite)
            {
                var border=h==48 && w==48 && x<464 ? new Vector4(10,10,10,10) : Vector4.zero;
                sprite=Sprite.Create(Sheet,new Rect(x,512-y-h,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,border);
                sprites[key]=sprite;
            }
            return sprite;
        }
        internal static void Bevel(Image panel,int skin=0)
        {
            panel.sprite=Cut(320+48*skin,0,48,48);
            panel.type=Image.Type.Sliced;
            if(skin==0) panel.color=Color.white;
        }
        internal static Sprite Icon(int i) => Cut(24*i,120,24,24);
        internal static Sprite Weapon(Data.WeaponDataSO data)
        {
            int id=data.name switch
            {
                "Weapon_Pistol"=>0,"Weapon_SMG"=>1,"Weapon_AK47"=>2,
                "Weapon_M4A1"=>3,"Weapon_LMG"=>4,"Weapon_Shotgun"=>5,_=>-1
            };
            return id<0 ? data.WeaponSprite : Cut(80*id,152,80,32);
        }

        internal static Rect Glyph(char c)
        {
            c=char.ToUpperInvariant(c);
            const string symbols="Ё•×→←—№";
            int i=c switch
            {
                '−' or '–'=>13, ' ' or ' '=>0,
                >= ' ' and <= '~'=>c-32, >= 'А' and <= 'Я'=>95+c-'А',
                _=>symbols.IndexOf(c)>=0 ? 127+symbols.IndexOf(c) : 31
            };
            return new Rect(i%32*8/512f,(313-i/32*10)/512f,5/512f,7/512f);
        }
    }

    // Unity's dynamic font mesh can lose a whole stem on subpixel scaling.
    // Quantise in screen coordinates, then map the vertices back to the canvas.
    public sealed class FieldText : Text
    {
        public override Texture mainTexture => Signal.Sheet;
        private static readonly Regex tags=new Regex("</?(?:size|color|b)(?:=[^>]+)?>");
        private readonly List<string> lines=new List<string>();
        public override float preferredWidth => text.Length*fontSize*.6f;
        public override float preferredHeight => fontSize*1.1f;
        private void Wrap(string raw,int length)
        {
            lines.Clear();
            foreach(var paragraph in raw.Split('\n'))
            {
                int start=0;
                while(paragraph.Length-start>length)
                {
                    int end=paragraph.LastIndexOf(' ',start+length,length);
                    if(end<=start) end=start+length;
                    lines.Add(paragraph.Substring(start,end-start));
                    start=end;
                    while(start<paragraph.Length && paragraph[start]==' ') start++;
                }
                lines.Add(paragraph.Substring(start));
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(string.IsNullOrEmpty(text)) return;
            Rect box=rectTransform.rect;
            if(box.width<=1 || box.height<=1) return;
            float scale=Mathf.Max(.01f,canvas ? canvas.scaleFactor : 1);
            float width=box.width*scale,height=box.height*scale;
            string raw=text.Contains("<") ? tags.Replace(text,string.Empty) : text;
            int pixel=Mathf.Max(1,Mathf.RoundToInt(fontSize*scale/9f));
            while(true)
            {
                Wrap(raw,Mathf.Max(1,Mathf.FloorToInt((width/pixel+1)/6)));
                if(pixel==1 || pixel*(10*lines.Count-3)<=height) break;
                pixel--;
            }
            // Only irreducibly small viewports need non-integer fallback.
            float step=Mathf.Min(pixel,height/(10*lines.Count-3));
            var pos=rectTransform.position;
            float top=pos.y+box.yMax*scale;
            float y=Mathf.Round(top-(height-(10*lines.Count-3)*step)*((int)alignment/3)*.5f);
            Color32 tint=color;
            float w=5*step/scale,h=7*step/scale;
            foreach(string row in lines)
            {
                float x=Mathf.Round(pos.x+box.xMin*scale+(width-(6*row.Length-1)*step)*((int)alignment%3)*.5f);
                foreach(char c in row)
                {
                    if(!char.IsWhiteSpace(c))
                    {
                        Rect uv=Signal.Glyph(c);
                        int n=mesh.currentVertCount;
                        float left=(x-pos.x)/scale,up=(y-pos.y)/scale;
                        mesh.AddVert(new Vector3(left,up-h),tint,uv.min);
                        mesh.AddVert(new Vector3(left,up),tint,new Vector2(uv.xMin,uv.yMax));
                        mesh.AddVert(new Vector3(left+w,up),tint,uv.max);
                        mesh.AddVert(new Vector3(left+w,up-h),tint,new Vector2(uv.xMax,uv.yMin));
                        mesh.AddTriangle(n,n+1,n+2);
                        mesh.AddTriangle(n,n+2,n+3);
                    }
                    x+=step*6;
                }
                y-=step*10;
            }
        }
    }
}
