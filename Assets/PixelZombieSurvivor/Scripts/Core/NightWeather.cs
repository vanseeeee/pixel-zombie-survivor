using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    [RequireComponent(typeof(NightBase))]
    public sealed class NightWeather : MonoBehaviour
    {
        private readonly SpriteRenderer[] rain = new SpriteRenderer[220];
        private readonly SpriteRenderer[] lights = new SpriteRenderer[6];
        private readonly SpriteRenderer[] reflections = new SpriteRenderer[6];
        private readonly SpriteRenderer[] mist = new SpriteRenderer[12];
        private readonly SpriteRenderer[] rings = new SpriteRenderer[8];
        private SpriteRenderer flash,sky;
        private float sun;
        private readonly SpriteRenderer[] beacons=new SpriteRenderer[4];
        private readonly Sprite[] shimmer=new Sprite[4];
        private NightBase scene;
        private Outpost outpost;
        private readonly Color amber = new Color(1,.51f,.11f);
        private readonly Color blue = new Color(.44f,.67f,1);
        private float intensity;
        public float RainDensity { get; set; }
        public bool FullLighting { get; set; }
        public bool FullParticles { get; set; }
        private float elapsed;
        private float nextBolt = 9;
        private float lightning;
        private bool enabledEffects;

        private void Start()
        {
            scene=GetComponent<NightBase>();
            outpost=new Outpost(scene);
            RainDensity=PlayerPrefs.GetFloat("PZS.Rain",1);
            FullLighting=PlayerPrefs.GetInt("PZS.Lighting",1)!=0;
            FullParticles=PlayerPrefs.GetInt("PZS.Particles",1)!=0;
            enabledEffects=PlayerPrefs.GetInt("PZS.Weather",1)!=0;
            var glow=NightBase.Cut(384,208,128,80);
            for(int i=0;i<4;i++)
            {
                shimmer[i]=Outpost.Cut(256+i*64,192,64,64);
                float x=(i%2==0?-1:1)*(i<2?3.41f:17.32f);
                float y=i<2?9.44f:-4.24f;
                scene.Put("Beacon",Outpost.Cut(400,96,24,32),x,y,-11);
                beacons[i]=scene.Put("Beacon light",Outpost.Cut(0,192,128,128),x,y+.19f,14);
                beacons[i].transform.localScale=Vector3.one*.88f;
            }
            for (int i=0;i<lights.Length;i++)
            {
                Vector3 p=scene.lamps[i].source;
                lights[i]=scene.Put("Halo",Outpost.Cut(0,192,128,128),p.x,p.y,13);
                lights[i].transform.localScale=Vector3.one*1.42f;
                p=scene.lamps[i].reflection;
                reflections[i]=scene.Put("Reflection",shimmer[i%4],p.x,p.y+.25f,-7);
                reflections[i].transform.localScale=new Vector3(1.02f,1.08f,1);
            }
            for (int i=0;i<rain.Length;i++)
                rain[i]=scene.Put("Rain",RuntimeSprites.White,0,0,25);
            for (int i=0;i<mist.Length;i++)
                mist[i]=scene.Put("Mist",glow,0,0,23);
            for (int i=0;i<rings.Length;i++)
            {
                Vector3 p=scene.puddles[i];
                rings[i]=scene.Put("Ripple",NightBase.Cut(288,496,16,16),p.x,p.y,-37);
            }
            sky=scene.Put("Daylight",RuntimeSprites.White,0,0,19);
            sky.transform.localScale=new Vector3(46,27,1);
            flash=scene.Put("Lightning",RuntimeSprites.White,0,0,27);
            flash.transform.localScale=new Vector3(40,24,1);
            ApplyVisibility();
            Animate();
        }

        internal bool CheckYard(bool expected)
        {
            if(outpost==null || outpost.Visible!=expected || scene.lamps.Count!=lights.Length) return false;
            for(int i=0;i<lights.Length;i++)
            {
                var delta = lights[i].transform.position-reflections[i].transform.position;
                if(Mathf.Abs(delta.x)>.25f || delta.y<1 || delta.y>2) return false;
            }
            return true;
        }

        private void ApplyVisibility()
        {
            foreach(var v in mist) v.enabled=enabledEffects;
            foreach(var v in rain) v.enabled=enabledEffects;
            foreach(var v in rings) v.enabled=enabledEffects;
            flash.enabled=enabledEffects;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                enabledEffects=!enabledEffects;
                PlayerPrefs.SetInt("PZS.Weather",enabledEffects?1:0);
                ApplyVisibility();
            }
            Animate();
        }

        private void Animate()
        {
            float dt=GameManager.Instance.InTransit ? Time.unscaledDeltaTime : Time.deltaTime;
            // Do not advance an entire storm after resume or a stalled first frame.
            if(!(dt>0)) dt=0;
            dt=Mathf.Min(.25f,dt);
            elapsed+=dt;
            float t=elapsed;
            int sector=Sector.Instance.Index;
            var incident=GameManager.Instance.WaveManager.Events;
            bool acid=incident && incident.Current==Waves.Incident.Acid;
            bool dark=Waves.FieldEvents.Dark;
            if(!GameManager.Instance.IsPaused) sun+=dt;
            float day=sector<2 || sector==3 ? .5f-.5f*Mathf.Cos(sun*Mathf.PI/105) : 0;
            outpost.Animate(t,sector==0,FullLighting,dark,day);
            sky.color=dark ? new Color(.03f,.06f,.12f,.28f) :
                Color.Lerp(new Color(.05f,.1f,.2f,.055f),new Color(1,.79f,.49f,.14f),day);
            for(int i=0;i<4;i++)
            {
                float pulse=FullLighting ? .32f+.55f*Mathf.Pow(.5f+.5f*Mathf.Cos(5*t+i%2),3) : .15f;
                beacons[i].color=new Color(1,.055f,.036f,pulse);
            }
            for (int i=0;i<lights.Length;i++)
            {
                Color c=sector==0 ? amber : Sector.Instance.LightColor;
                c.a=.62f+.1f*Mathf.Sin(13*t+i)+.06f*Mathf.Sin(33*t+i*3);
                if(!FullLighting) c.a=.32f;
                c.a*=1-.56f*day;
                if(dark) c.a=.015f;
                lights[i].color=c;
                reflections[i].enabled=FullLighting && !dark;
                int index=(int)(((uint)(enabledEffects ? (int)(t*6) : 0)+(uint)i)%(uint)shimmer.Length);
                if(reflections[i].sprite!=shimmer[index]) reflections[i].sprite=shimmer[index];
                reflections[i].color=new Color(1,1,1,c.a+.38f);
            }
            if (!enabledEffects) return;
            intensity=.66f+.3f*Mathf.Sin(.19f*t);
            if (t>nextBolt)
            {
                nextBolt=t+13+6*Mathf.Sin(t);
                lightning=.27f;
            }
            lightning=Mathf.MoveTowards(lightning,0,dt*1.35f);
            flash.color=new Color(.69f,.8f,1,lightning);
            int budget=FullParticles ? rain.Length : rain.Length/3;
            if(sector==0) budget=Mathf.RoundToInt(budget*RainDensity);
            else if(sector!=3) budget=sector==2 ? 0 : Mathf.Min(45,budget);
            for (int i=0;i<rain.Length;i++)
            {
                if(i>=budget)
                {
                    if(rain[i].enabled) rain[i].enabled=false;
                    continue;
                }
                float age=Mathf.Repeat(i*.618034f+t*(.83f+.07f*(i%7)),1);
                bool hit=age>.93f;
                var drop=rain[i];
                float x=Mathf.Repeat(i*17.27f-t*3.1f,40)-20;
                float y=12-24*age;
                if(sector==0)
                {
                    float floor=11-Mathf.Repeat(i*9.163f,22);
                    y=Mathf.Repeat(floor+12+(.93f-Mathf.Min(.93f,age))*24,24)-12;
                }
                if (sector==3) y=12-24*Mathf.Repeat(i*.618034f+t*.24f,1);
                if (sector==1 || sector==5) y=-y;
                drop.transform.SetPositionAndRotation(new Vector3(x,y),Quaternion.Euler(0,0,hit?0:-17));
                drop.transform.localScale=sector!=0 ? new Vector3(.075f,.07f,1) : hit ? new Vector3(.21f,.043f,1) : new Vector3(.038f,.38f+.105f*(i%5),1);
                Color c=sector==0 ? blue : Sector.Instance.LightColor;
                c.a=intensity*(.21f+.075f*(i%6));
                if(dark) c.a*=.6f;
                if(acid) c=new Color(.64f,1,.17f,c.a);
                drop.color=c;
                if(!drop.enabled) drop.enabled=true;
            }
            for (int i=0;i<rings.Length;i++)
            {
                float age=Mathf.Repeat(t*1.5f+i*.41f,1);
                rings[i].transform.localScale=new Vector3(age,age*.47f,1);
                rings[i].color=new Color(.5f,.77f,1,(1-age)*intensity);
            }
            for (int i=0;i<mist.Length;i++)
            {
                mist[i].enabled=FullParticles;
                if(!FullParticles) continue;
                bool smoke=i<4;
                float age=Mathf.Repeat(t*.35f+i*.25f,1);
                mist[i].transform.position=smoke ? new Vector3(-13-age,-8+age*3) :
                    new Vector3(Mathf.Repeat(t*.6f+i*7,54)-27,i%2==0?10:-10);
                mist[i].transform.localScale=smoke?Vector3.one*(.18f+age*.64f):new Vector3(3,2,1);
                mist[i].color=smoke?new Color(.44f,.5f,.61f,.55f*(1-age)):sector==5?new Color(.85f,.08f,.16f,.48f):new Color(.15f,.46f,.85f,.2f);
            }
        }
    }
}
