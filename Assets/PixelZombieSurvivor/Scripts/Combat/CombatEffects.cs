using PixelZombieSurvivor.Core;
using UnityEngine;

namespace PixelZombieSurvivor.Combat
{
    public sealed class CombatEffects : SingletonBehaviour<CombatEffects>
    {
        private struct Particle
        {
            public SpriteRenderer view;
            public Vector3 velocity;
            public float remaining, duration, floor, spin;
            public Color color;
            public bool bounce;
        }

        private readonly Particle[] pool = new Particle[256];
        private FieldLife life;
        protected override void Awake()
        {
            base.Awake();
            life=GetComponent<FieldLife>();
        }
        private int cursor;
        private readonly System.Random noise = new System.Random();
        private float Unit() => (float)noise.NextDouble();
        private static readonly Color Brass = new Color(1,.68f,.18f);
        private static readonly Color Blood = new Color(.47f,.035f,.09f);

        private void Emit(Sprite sprite, Vector3 p, Vector3 v, float w, float h,
                          Color color, float life, float angle, bool bounce=false, int order=21)
        {
            ref Particle item=ref pool[cursor];
            cursor=(cursor+1)%pool.Length;
            if (!item.view)
            {
                var obj=new GameObject("Combat FX");
                obj.transform.SetParent(transform,false);
                item.view=obj.AddComponent<SpriteRenderer>();
            }
            item.view.enabled=true;
            item.view.sprite=sprite;
            item.view.color=item.color=color;
            item.velocity=v;
            item.duration=item.remaining=life;
            item.bounce=bounce;
            item.spin=bounce?Unit()*840-420:0;
            item.floor=p.y-.25f-Unit()*.4f;
            item.view.sortingOrder=order;
            item.view.transform.SetPositionAndRotation(p,Quaternion.Euler(0,0,angle));
            item.view.transform.localScale=new Vector3(w,h,1);
        }

        public void DashTrace(SpriteRenderer actor)
        {
            var scale=actor.transform.lossyScale;
            Emit(actor.sprite,actor.transform.position,Vector3.zero,actor.flipX ? -scale.x : scale.x,
                scale.y,new Color(.47f,.84f,1f,.42f),.14f,0,order:actor.sortingOrder-1);
        }

        public void Beam(Vector3 from, Vector3 to, Color color, float width)
        {
            var delta=to-from;
            Emit(RuntimeSprites.White,(from+to)*.5f,Vector3.zero,delta.magnitude,width,color,.16f,
                 Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        }

        public void Shot(Vector3 p, Vector3 aim, float strength)
        {
            float angle=Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg;
            Emit(NightBase.Cut(256,496,32,16),p+aim*.33f,aim*2,strength,.62f,Color.white,.085f,angle);
            var glow=NightBase.Cut(384,208,128,80);
            Emit(glow,p,Vector3.zero,strength,strength,Brass,.11f,0);
            Emit(glow,p,Vector3.up*.68f+aim*.55f,.21f,.31f,new Color(.72f,.81f,.86f,.42f),.49f,0);
            Emit(RuntimeSprites.White,p-aim*.48f,new Vector3(Unit()*4-2,2+Unit()),.13f,.052f,Brass,14,angle,true);
        }

        public void Number(Vector3 p,int amount,bool critical)
        {
            if(amount<=0 || PlayerPrefs.GetInt("PZS.Digits",1)==0) return;
            float size=critical?1.6f:1.15f;
            p+=Vector3.up*.62f;
            do
            {
                Emit(NightBase.Symbol(amount%10),p,Vector3.up*1.35f,size,size,
                     critical?Brass:Color.white,.61f,0);
                p.x-=size*.18f;
                amount/=10;
            } while(amount>0);
        }

        public void Blast(Vector3 p)
        {
            Emit(NightBase.Cut(384,208,128,80),p,Vector3.zero,1.3f,1.9f,Brass,.27f,0);
            for(int i=0;i<14;i++)
            {
                float a=i*2.399963f;
                var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                Emit(RuntimeSprites.White,p,dir*(3+Unit()*7),.19f,.065f,Brass,.22f,a*Mathf.Rad2Deg);
            }
            Impact(p,false);
            Malfunction(p,true);
            AudioService.Instance?.PlayShot(.62f);
        }

        public void Malfunction(Vector3 p,bool smoke)
        {
            Emit(RuntimeSprites.White,p,new Vector3(Unit()*3-1.5f,2),.08f,.04f,Brass,.27f,45);
            if(smoke) Emit(NightBase.Cut(384,208,128,80),p,new Vector3(-.2f,.77f),
                .28f,.47f,new Color(.28f,.3f,.33f,.82f),1.9f,0);
        }

        public void Clear()
        {
            for(int i=0;i<pool.Length;i++)
            {
                pool[i].remaining=0;
                if(pool[i].view) pool[i].view.enabled=false;
            }
        }

        public void Impact(Vector3 p, bool flesh)
        {
            if(flesh && PlayerPrefs.GetInt("PZS.Blood",1)==0) return;
            if(flesh && life) life.Spill(p);
            if(flesh)
            {
                float size=.18f+Unit()*.3f;
                Emit(NightBase.Detail(272,264,96,48),p+Vector3.down*.34f,Vector3.zero,
                    size,size,new Color(1,1,1,.78f),22,Unit()*48-24,order:-32);
            }
            for(int i=0;i<5;i++)
            {
                float a=Unit()*Mathf.PI*2;
                Vector3 v=new Vector3(Mathf.Cos(a),Mathf.Sin(a))*(1+Unit()*3);
                Emit(RuntimeSprites.White,p,v,.07f+Unit()*.11f,.05f,
                     flesh?Blood:i%2==0?Brass:Color.gray,flesh?18:.32f,a*Mathf.Rad2Deg,true);
            }
        }

        private void Update()
        {
            float dt=Time.deltaTime;
            for(int i=0;i<pool.Length;i++)
            {
                ref Particle q=ref pool[i];
                if(q.remaining<=0) continue;
                q.remaining-=dt;
                if(q.remaining<=0) { q.view.enabled=false; continue; }
                var tr=q.view.transform;
                if(q.bounce && q.view.sortingOrder>0)
                {
                    q.velocity.y-=16*dt;
                    tr.Rotate(0,0,q.spin*dt);
                    if(tr.position.y<=q.floor && q.velocity.y<0)
                    {
                        q.velocity.y*=-.33f;
                        q.velocity.x*=.6f;
                        if(q.velocity.y<.65f)
                        {
                            q.velocity=Vector3.zero;
                            q.view.sortingOrder=-30;
                        }
                    }
                }
                tr.position+=q.velocity*dt;
                Color c=q.color;
                c.a*=Mathf.Clamp01(q.remaining/Mathf.Min(1,q.duration));
                q.view.color=c;
            }
        }
    }
}
