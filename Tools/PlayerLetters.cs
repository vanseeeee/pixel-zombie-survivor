// Portable Windows player. Draw Outpost Grid directly from the 5x7 artwork.
// The editor still uses the imported TTF. No system font installation is needed.
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Text.RegularExpressions;

internal static class PlayerLetters
{
    static Texture2D sheet;
    static readonly Dictionary<char,Rect> glyphs=new Dictionary<char,Rect>();
    static readonly string alphabet=ALPHABET_SOURCE;
    static readonly byte[] pixels=System.Convert.FromBase64String(PIXEL_SOURCE);
    internal static Texture2D Sheet
    {
        get
        {
            if(sheet) return sheet;
            sheet=new Texture2D(128,128,TextureFormat.RGBA32,false)
                {name="Outpost Grid", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[128*128];
            for(int i=0;i<alphabet.Length;i++)
            {
                int x=i%16*8+1,y=i/16*10+1;
                for(int row=0;row<7;row++)
                    for(int col=0;col<5;col++)
                        if((pixels[i*7+row]&(16>>col))!=0)
                            colors[(y+6-row)*128+x+col]=new Color32(255,255,255,255);
                glyphs[alphabet[i]]=new Rect(x/128f,y/128f,5/128f,7/128f);
            }
            sheet.SetPixels32(colors);
            sheet.Apply(false,true);
            return sheet;
        }
    }

    internal static Rect Glyph(char c)
    {
        if(!sheet) _=Sheet;
        return glyphs.TryGetValue(char.ToUpperInvariant(c),out Rect uv) ? uv : glyphs['?'];
    }

    static void Paint(Rect r,string value,float size,Color tint)
    {
        if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(value)) return;
        Color old=GUI.color;
        var lines=value.Split('\n');
        float scale=Mathf.Min(size/10f,r.height/(10*lines.Length));
        foreach(string line in lines)
            scale=Mathf.Min(scale,(r.width-12)/Mathf.Max(1,6*line.Length));
        if(scale<=0) return;
        float y=r.center.y-(lines.Length*5-1.5f)*scale;
        foreach(string line in lines)
        {
            float x=r.center.x-line.Length*3*scale;
            GUI.color=GUI.enabled ? tint : new Color(.52f,.58f,.64f);
            foreach(char c in line)
            {
                if(c!=' ') GUI.DrawTextureWithTexCoords(new Rect(x,y,5*scale,7*scale),Sheet,Glyph(c));
                x+=scale*6;
            }
            y+=scale*10;
        }
        GUI.color=old;
    }
    static readonly Color Gold=new Color(1,.79f,.25f);
    public static void Label(string s,GUIStyle title=null)
    {
        var r=GUILayoutUtility.GetRect(1,title!=null ? 31 : s.Contains("\n")?40:19,GUILayout.ExpandWidth(true));
        Paint(r,s,title!=null ? 26:14,title!=null ? Gold:Color.white);
    }
    public static bool Button(string s,params GUILayoutOption[] options)
    {
        bool hit=GUILayout.Button(GUIContent.none,GUI.skin.button,options);
        Paint(GUILayoutUtility.GetLastRect(),s,18,Color.white);
        return hit;
    }
    public static bool Toggle(bool value,string label)
    {
        return Button((value?"[+] ":"[ ] ")+label,GUILayout.Height(26)) ? !value : value;
    }
    public static void Label(Rect r,string s) => Paint(r,s,15,Color.white);
    public static void Box(Rect r,string s)
    {
        GUI.Box(r,GUIContent.none);
        Paint(new Rect(r.x,r.y,r.width,32),s,20,Gold);
    }
    public static bool Button(Rect r,string s)
    {
        bool hit=GUI.Button(r,GUIContent.none);
        Paint(r,s,16,Color.white);
        return hit;
    }
}

public sealed class PlayerPixelText : Text
{
    public override Texture mainTexture => PlayerLetters.Sheet;
    private static readonly Regex tags=new Regex("</?(?:size|color|b)(?:=[^>]+)?>");
    private readonly List<string> lines=new List<string>();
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
        string raw=tags.Replace(text,string.Empty);
        float px=Mathf.Min(fontSize*.1f,box.height/8);
        for(int pass=0;pass<6;pass++)
        {
            Wrap(raw,Mathf.Max(1,(int)(box.width/(px*6))));
            if(px*(10*lines.Count-3)<=box.height) break;
            px*=.88f;
        }
        px=Mathf.Min(px,box.height/(10*lines.Count-3));
        float y=box.yMax-(box.height-(10*lines.Count-3)*px)*((int)alignment/3)*.5f;
        Color32 tint=color;
        foreach(var line in lines)
        {
            float x=box.xMin+(box.width-(6*line.Length-1)*px)*((int)alignment%3)*.5f;
            foreach(char c in line)
            {
                if(c!=' ')
                {
                    Rect uv=PlayerLetters.Glyph(c);
                    int n=mesh.currentVertCount;
                    mesh.AddVert(new Vector3(x,y-px*7),tint,uv.min);
                    mesh.AddVert(new Vector3(x,y),tint,new Vector2(uv.xMin,uv.yMax));
                    mesh.AddVert(new Vector3(x+px*5,y),tint,uv.max);
                    mesh.AddVert(new Vector3(x+px*5,y-px*7),tint,new Vector2(uv.xMax,uv.yMin));
                    mesh.AddTriangle(n,n+1,n+2);
                    mesh.AddTriangle(n,n+2,n+3);
                }
                x+=px*6;
            }
            y-=px*10;
        }
    }
}
