using System.Collections.Generic;
using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    public sealed class NightBase : MonoBehaviour
    {
        private static Texture2D sheet;
        private static readonly Sprite[] marks = new Sprite[43];
        internal static Sprite Symbol(int id)
        {
            if(marks[id]) return marks[id];
            Rect rect=id<10?new Rect(id*5,377,5,7):id>=40?new Rect((id-40)*24,328,24,24):new Rect((id-10)*16,352,16,16);
            return marks[id]=Sprite.Create(Resources.Load<Texture2D>("Mutants"),rect,Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
        }
        private static readonly Dictionary<RectInt, Sprite> slices = new Dictionary<RectInt, Sprite>();
        internal readonly List<Vector3> lamps = new List<Vector3>();
        internal readonly List<Vector3> puddles = new List<Vector3>();

        private static readonly Dictionary<RectInt,Sprite> extras=new Dictionary<RectInt,Sprite>();
        internal static Sprite Detail(int x,int y,int width,int height)
        {
            var key=new RectInt(x,y,width,height);
            if(!extras.TryGetValue(key,out var sprite) || !sprite)
            {
                sprite=Sprite.Create(Resources.Load<Texture2D>("Mutants"),new Rect(x,512-y-height,width,height),
                    Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
                extras[key]=sprite;
            }
            return sprite;
        }

        internal static Sprite Cut(int x, int y, int w, int h)
        {
            if (!sheet) sheet = Resources.Load<Texture2D>("Night");
            var key = new RectInt(x,y,w,h);
            if (!slices.TryGetValue(key, out var sprite) || !sprite)
            {
                sprite = Sprite.Create(sheet, new Rect(x,512-y-h,w,h), Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
                slices[key] = sprite;
            }
            return sprite;
        }

        private static readonly Dictionary<int,Sprite[]> clips = new Dictionary<int,Sprite[]>();

        internal static Sprite[] Clip(int row, int first, int count)
        {
            int key = row * 16 + first;
            if (clips.TryGetValue(key, out var frames) && frames[0]) return frames;
            frames = new Sprite[count];
            for (int i=0;i<count;i++) frames[i]=row<=4 ? Cut((first+i)*32,336+row*32,32,32) :
                Sprite.Create(Resources.Load<Texture2D>("Mutants"),new Rect((first+i)*32,480-(row-5)*32,32,32),
                    Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
            clips[key]=frames;
            return frames;
        }

        internal static Sprite Gun(Data.WeaponDataSO data)
        {
            int column = data.name switch
            {
                "Weapon_Pistol" => 0, "Weapon_SMG" => 1, "Weapon_AK47" => 2,
                "Weapon_M4A1" => 3, "Weapon_LMG" => 4, "Weapon_Shotgun" => 5, _ => -1
            };
            return column < 0 ? data.WeaponSprite : Cut(column*32,496,32,16);
        }

        internal SpriteRenderer Put(string label, Sprite sprite, float x, float y, int order)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform,false);
            obj.transform.position = new Vector3(x,y,0);
            var view = obj.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = order;
            return view;
        }

        private void Awake()
        {
            var arena = GameObject.Find("Arena");
            if (!arena) return;
            foreach (var old in arena.GetComponentsInChildren<SpriteRenderer>())
                old.enabled = false;

            var random = new System.Random(223);
            for (int i = -10; i < 10; i++)
            for (int j = -6; j < 6; j++)
            {
                int n = random.Next(24);
                var tile = Put("Asphalt",Cut(n%8*48,n/8*48,48,48),2*i+1,2*j+1,-50);
                tile.flipX = random.Next(2)==0;
                tile.flipY = random.Next(2)==0;
            }
            Put("Landing zone",Cut(0,144,192,160),0,0,-42);
            for (int side=-1; side<=1; side+=2)
            {
                for (int i=0;i<3;i++)
                    Put("Lane",Cut(384,0,128,144),side*(7+i*6),-1,-45).transform.rotation=Quaternion.Euler(0,0,90);
                Put("Tracks",Cut(384,0,128,144),.4f,side*6.8f,-45);
                for (int i=-4;i<=4;i++)
                {
                    if(i==0 && side>0) continue;
                    bool gate = Mathf.Abs(i)==1;
                    int pattern=(i+4+(side>0?1:0))%4;
                    Put("Perimeter",gate ? Cut(288,144,96,64) : Detail(pattern*96,192,96,72),i*4,side*9.85f,-25);
                }
                for (int i=-3;i<=3;i++)
                    Put("Fence",Cut(288,144,96,64),side*19,i*4,-26).transform.rotation=Quaternion.Euler(0,0,90);
                Put("Barrier",Cut(448,144,64,64),side*1.48f,8.35f,-9).flipX=side>0;
                for (int i=0;i<4;i++)
                {
                    float x=side*(11+i*1.85f);
                    Put("Sandbags",Cut(192,288,48,48),x,i<2?-9.4f:8.55f,-17);
                    Put("Supply",Cut(192+48*(i==3?5:i%2+1),288,48,48),x,i<2?8.6f:-9.55f,-18);
                }
                for (int i=0;i<14;i++)
                {
                    float a=random.Next(-178,179)*.1f;
                    if(side>0 && Mathf.Abs(a)<6.8f) continue;
                    Put("Grass",Cut(384,288,48,48),a,side*random.Next(80,94)*.1f,-15);
                }
                for (int i=-1;i<=1;i++)
                {
                    float x=side*(i==0?18.1f:4.15f);
                    float y=i==0?side*3.1f:i>0?8.7f:-8.1f;
                    Put("Floodlight",Cut(336,288,48,48),x,y,-8);
                    lamps.Add(new Vector3(x,y+.3f));
                    puddles.Add(new Vector3(x-side*.18f,y-1.78f));
                }
                puddles.Add(new Vector3(side*9,side*4));
            }
            foreach (var p in puddles) Put("Water",Cut(288,208,96,64),p.x,p.y,-40);
            Put("Checkpoint",Cut(384,144,64,64),-5.62f,9.12f,-18);
            Put("Wreck",Cut(192,208,96,80),-14,-7.7f,-10).transform.localScale=Vector3.one*1.55f;
            Put("Underbody",Detail(368,264,96,48),-14,-9,-41).transform.localScale=new Vector3(2,.8f,1);
            Put("Vignette",Detail(384,192,128,72),0,0,22).transform.localScale=new Vector3(7.5f,8,1);
            gameObject.AddComponent<Sector>();
            gameObject.AddComponent<NightWeather>();
            gameObject.AddComponent<Combat.CombatEffects>();
        }
    }
}
