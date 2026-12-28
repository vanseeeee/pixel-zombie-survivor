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
        private NightBase scene;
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
            foreach(var renderer in GetComponentsInChildren<SpriteRenderer>())
            {
                switch(renderer.name)
                {
                    case "Asphalt": floor.Add(renderer); original.Add(renderer.sprite); break;
                    case "Perimeter": props.Add(renderer); originalProps.Add(renderer.sprite); break;
                }
            }
        }

        public IEnumerator Load(int index)
        {
            Index=index;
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
