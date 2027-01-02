using System.Collections;
using System.Collections.Generic;
using PixelZombieSurvivor.Building;
using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    public sealed class Sector : SingletonBehaviour<Sector>
    {
        public static readonly string[] Names={"Военная база","Заброшенный город","Заражённая больница",
            "Зимний лес","Секретная лаборатория","Эпицентр заражения"};
        private static readonly Color[] Tint={Color.white,new Color(1,.55f,.29f),new Color(1,.29f,.22f),
            new Color(.8f,.94f,1),new Color(.14f,1,.91f),new Color(1,.18f,.31f)};
        private static readonly Dictionary<RectInt,Sprite> cache=new Dictionary<RectInt,Sprite>();
        private readonly List<SpriteRenderer> floor=new List<SpriteRenderer>();
        private readonly List<Sprite> original=new List<Sprite>();
        private readonly List<Sprite> originalProps=new List<Sprite>();
        private readonly List<SpriteRenderer> props=new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> hazards=new List<SpriteRenderer>();
        [System.Serializable] private class Layout { public string name; public int[] centers; }
        [System.Serializable] private class Config { public Layout[] sectors; }
        private readonly List<SpriteRenderer> baseProps=new List<SpriteRenderer>();
        private Config config;
        private SectorCover[] cover=System.Array.Empty<SectorCover>();
        private NightBase scene;

        internal float[] SaveCover()
        {
            var hp=new float[cover.Length];
            for(int i=0;i<hp.Length;i++) hp[i]=cover[i] && cover[i].IsAlive ? cover[i].CurrentHealth : 0;
            return hp;
        }

        internal void ClearFor(Vector2 position,float radius)
        {
            foreach(var item in cover)
            {
                if(!item) continue;
                Vector2 delta=position-(Vector2)item.transform.position;
                if(Mathf.Abs(delta.x)<1+radius && Mathf.Abs(delta.y)<1+radius) item.Remove();
            }
        }

        internal SectorCover Obstruction(Vector2 position,float radius)
        {
            foreach(var item in cover)
            {
                if(!item || !item.IsAlive) continue;
                Vector2 delta=position-(Vector2)item.transform.position;
                if(Mathf.Abs(delta.x)<1+radius && Mathf.Abs(delta.y)<1+radius) return item;
            }
            return null;
        }

        private readonly Sprite[] furnishings=new Sprite[6];
        private Sprite Furniture(int id)
        {
            if(!furnishings[id])
                furnishings[id]=Sprite.Create(Resources.Load<Texture2D>("Rooms"),
                    new Rect(id%3*48,48-id/3*48,48,48),Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
            return furnishings[id];
        }

        private void CreateCover(int index,float[] saved)
        {
            foreach(var block in cover) if(block) block.Remove();
            int[] coords=config.sectors[index].centers;
            cover=new SectorCover[coords.Length/2];
            for(int i=0;i<cover.Length;i++)
            {
                bool restored=saved!=null && saved.Length==cover.Length;
                if(restored && saved[i]<=0) continue;
                var center=new Vector2Int(coords[i*2],coords[i*2+1]);
                var root=new GameObject("Cover "+i);
                root.transform.SetParent(transform,false);
                root.transform.position=new Vector3(center.x,center.y);
                int prop=index==1 && i%3==0 ? i%2 : index==2 && i%3!=1 ? 2+i%2 :
                    index==4 && i%3!=2 ? 4+i%2 : -1;
                var sprite=prop>=0 ? Furniture(prop) : Region(384,128+(index-1)*48,64,48);
                var view=scene.Put("Cover art",sprite,center.x,center.y,3);
                view.transform.SetParent(root.transform,true);
                if(prop<0) view.transform.localScale=new Vector3(.75f,1,1);
                var block=root.AddComponent<SectorCover>();
                block.Place(center,index==3?90:180,prop==0 || prop==1);
                if(restored) block.RestoreVitals(block.MaxHealth,saved[i]);
                cover[i]=block;
            }
        }
        private float tick;
        public int Index { get; private set; }
        public Color LightColor => Tint[Index];

        internal static Sprite Region(int x,int y,int w,int h)
        {
            var key=new RectInt(x,y,w,h);
            if(!cache.TryGetValue(key,out var sprite) || !sprite)
            {
                sprite=Sprite.Create(Resources.Load<Texture2D>("Defence"),new Rect(x,512-y-h,w,h),
                    Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
                cache[key]=sprite;
            }
            return sprite;
        }

        private void Start()
        {
            scene=GetComponent<NightBase>();
            config=JsonUtility.FromJson<Config>(Resources.Load<TextAsset>("SectorLayouts").text);
            foreach(var renderer in GetComponentsInChildren<SpriteRenderer>())
            {
                switch(renderer.name)
                {
                    case "Barrier": case "Sandbags": case "Supply": case "Wreck":
                    case "Underbody": case "Checkpoint": case "Lane": case "Grass": case "Tracks":
                        baseProps.Add(renderer); break;
                    case "Asphalt": floor.Add(renderer); original.Add(renderer.sprite); break;
                    case "Perimeter": props.Add(renderer); originalProps.Add(renderer.sprite); break;
                }
            }
        }

        public IEnumerator Load(int index,float[] saved=null)
        {
            if(config.sectors[index].name!=Names[index])
                throw new System.InvalidOperationException("Sector layout order mismatch");
            Index=index;
            CreateCover(index,saved);
            foreach(var item in baseProps) item.enabled=index==0;
            AudioService.Instance?.EnterSector(index);
            for(int i=0;i<floor.Count;i++)
            {
                floor[i].sprite=index==0?original[i]:Region((i*13+i/11)%8*48,128+(index-1)*48,48,48);
                if(i%60==59) yield return null;
            }
            for(int i=0;i<props.Count;i++)
                props[i].sprite=index==0?originalProps[i]:Region(384,128+(index-1)*48,64,48);
            foreach(var h in hazards) Destroy(h.gameObject);
            hazards.Clear();
            if(index==0) yield break;
            for(int i=0;i<index+3;i++)
            {
                float angle=i*2*Mathf.PI/(index+3)+index;
                Vector3 p=new Vector3(Mathf.Cos(angle)*10,Mathf.Sin(angle)*6);
                for(int attempt=0;attempt<16 && Obstruction(p,.8f);attempt++)
                {
                    angle+=.31f;
                    p=new Vector3(Mathf.Cos(angle)*10,Mathf.Sin(angle)*6);
                }
                var h=scene.Put("Hazard",NightBase.Cut(288,208,96,64),p.x,p.y,-34);
                h.color=Tint[index]*2;
                hazards.Add(h);
                var glow=scene.Put("Pool light",NightBase.Cut(384,208,128,80),p.x,p.y,-33);
                glow.color=Tint[index]*new Color(1,1,1,.56f);
                glow.transform.SetParent(h.transform,true);
            }
        }

        private void Update()
        {
            var game=GameManager.Instance;
            if(!game || !game.Player || game.State!=GameState.WaveActive || game.IsPaused || Time.time<tick) return;
            tick=Time.time+1;
            foreach(var h in hazards)
            {
                var delta=game.Player.transform.position-h.transform.position;
                if(delta.x*delta.x+4*delta.y*delta.y>2.25f) continue;
                if(Index==3) game.Player.GetComponent<Player.PlayerController>().Freeze(1.2f);
                else if(Index==2) game.Player.Heal(3);
                else game.Player.TakeDamage(new DamageInfo(Index==4?9:5,h.transform.position,delta,Faction.Enemy,gameObject));
            }
        }
    }
}
