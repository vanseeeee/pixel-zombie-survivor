using UnityEngine;

namespace PixelZombieSurvivor.UI
{
    internal static class FieldMenu
    {
        internal static void Tile(Rect r,Color color,int x=0,int y=0,int w=0,int h=0)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Color old=GUI.color;
            GUI.color=color;
            if(w==0) GUI.DrawTexture(r,Texture2D.whiteTexture);
            else GUI.DrawTextureWithTexCoords(r,Signal.Sheet,new Rect(x/512f,(512-y-h)/512f,w/512f,h/512f));
            GUI.color=old;
        }
        internal static void Print(Rect r,string value,float size,Color tint,bool left=false)
        {
            if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(value)) return;
            var old=GUI.color;
            var lines=value.Split('\n');
            float scale=GUI.matrix.m00;
            float limit=r.height/(10*lines.Length-3);
            foreach(string row in lines) limit=Mathf.Min(limit,(r.width-4)/Mathf.Max(1,6*row.Length-1));
            float step=Mathf.Min(Mathf.Max(1,Mathf.Round(size*scale/9)),Mathf.Max(1,Mathf.Floor(limit*scale)))/scale;
            step=Mathf.Min(limit,step);
            float y=r.center.y-(lines.Length*5-1.5f)*step;
            GUI.color=GUI.enabled ? tint : UiTheme.Muted;
            foreach(string row in lines)
            {
                float x=left ? r.x : r.center.x-(row.Length*3-.5f)*step;
                foreach(char c in row)
                {
                    if(!char.IsWhiteSpace(c)) GUI.DrawTextureWithTexCoords(new Rect(x,y,5*step,7*step),Signal.Sheet,Signal.Glyph(c));
                    x+=step*6;
                }
                y+=step*10;
            }
            GUI.color=old;
        }

        internal static bool Option(Rect r,string text,int icon=-1,bool primary=false)
        {
            bool over=GUI.enabled && r.Contains(Event.current.mousePosition);
            bool pressed=GUI.Button(r,GUIContent.none,GUIStyle.none);
            Color ink=primary ? UiTheme.Background : over ? UiTheme.Gold : UiTheme.Text;
            var fill=primary ? over ? UiTheme.Gold : UiTheme.Accent : over ? UiTheme.PanelSoft : UiTheme.PanelRaised;
            Tile(new Rect(r.x,r.y+3,r.width,r.height),new Color(.01f,.025f,.055f,.85f));
            Tile(r,fill);
            Tile(new Rect(r.x,r.y,r.width,1),new Color(1,1,1,.22f));
            Tile(new Rect(r.x,r.y,3,r.height),primary ? UiTheme.Gold : over ? UiTheme.Accent : new Color(.22f,.33f,.43f));
            if(icon>=0)
            {
                Tile(new Rect(r.x+14,r.center.y-10,20,20),GUI.enabled ? ink : UiTheme.Muted,24*icon,120,24,24);
                Print(new Rect(r.x+51,r.y,r.width-80,r.height),text,18,ink,true);
                if(primary || over) Print(new Rect(r.xMax-29,r.y,22,r.height),">",18,ink);
            }
            else Print(r,text,17,ink);
            return pressed;
        }

        public static void Label(string s,GUIStyle title=null)
        {
            var r=GUILayoutUtility.GetRect(1,title!=null ? 40 : s.Contains("\n")?46:24,GUILayout.ExpandWidth(true));
            Print(r,s,title!=null ? 24:15,title!=null ? UiTheme.Gold : UiTheme.Text);
        }
        public static bool Button(string s,params GUILayoutOption[] options)
        {
            var r=GUILayoutUtility.GetRect(1,9999,32,32,options);
            return Option(r,s);
        }
        public static bool Toggle(bool value,string label) =>
            Button((value?"[+] ":"[ ] ")+label,GUILayout.Height(30),GUILayout.ExpandWidth(true)) ? !value : value;
        public static void Label(Rect r,string s) => Print(r,s,15,UiTheme.Text);
        public static void Box(Rect r,string s)
        {
            Tile(r,UiTheme.Panel);
            Tile(new Rect(r.x,r.y,r.width,3),UiTheme.Accent);
            Print(new Rect(r.x,r.y,r.width,32),s,20,UiTheme.Gold);
        }
        public static bool Button(Rect r,string s) => Option(r,s);
    }
}
