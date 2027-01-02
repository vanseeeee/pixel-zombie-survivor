using UnityEngine;
using PixelZombieSurvivor.Waves;

namespace PixelZombieSurvivor.Core
{
    // All tracks, wildlife and aircraft belong to this map and share the simulation clock.
    public sealed class FieldLife : MonoBehaviour
    {
        private readonly SpriteRenderer[] prints=new SpriteRenderer[24];
        private readonly float[] fade=new float[24];
        private readonly Vector2[] stains=new Vector2[32];
        private readonly float[] dry=new float[32];
        private int stain,step,sector=-1;
        private Vector2 last;
        private float clock,bloody;
        private SpriteRenderer rat,crow,chopper,rotor;
        private NightWeather weather;

        private void Awake()
        {
            var scene=GetComponent<NightBase>();
            weather=GetComponent<NightWeather>();
            for(int i=0;i<prints.Length;i++)
            {
                var view=prints[i]=scene.Put("Bootprints",FieldArt.Get(8+i%2*2),0,0,-12);
                view.transform.localScale=Vector3.one*.64f;
                view.enabled=false;
            }
            rat=scene.Put("Rat",FieldArt.Get(16),0,0,-4);
            rat.transform.localScale=Vector3.one*.7f;
            crow=scene.Put("Crow",FieldArt.Get(12),0,0,20);
            chopper=scene.Put("Patrol",Sector.Region(0,448,128,64),0,0,23);
            rotor=scene.Put("Blades",RuntimeSprites.White,0,0,24);
            rotor.transform.localScale=new Vector3(5,.1f,1);
            rotor.color=new Color(.64f,.75f,.84f,.46f);
            Hide();
        }

        private void Hide()
        {
            rat.enabled=crow.enabled=rotor.enabled=chopper.enabled=false;
        }

        internal void Spill(Vector2 position)
        {
            stains[stain]=position;
            dry[stain]=clock+12;
            stain=(stain+1)%dry.Length;
        }

        private void Update()
        {
            var game=GameManager.Instance;
            if(!game || !game.Player || game.InTransit || !game.IsRunning)
            {
                Hide();
                return;
            }
            if(game.IsPaused || !game.WaveManager || !game.WaveManager.Events) return;
            clock+=Time.deltaTime;
            Vector2 p=(Vector2)game.Player.transform.position+Vector2.down*.42f;
            if(sector!=Sector.Instance.Index)
            {
                sector=Sector.Instance.Index;
                last=p;
                bloody=0;
                System.Array.Clear(dry,0,dry.Length);
                foreach(var view in prints) view.enabled=false;
            }
            for(int i=0;i<prints.Length;i++)
            {
                var view=prints[i];
                if(!view.enabled) continue;
                float life=fade[i]-clock;
                if(life<=0) view.enabled=false;
                else if(life<2)
                {
                    Color tint=view.color;
                    tint.a=life*.38f;
                    view.color=tint;
                }
            }
            if((p-last).sqrMagnitude>.36f)
            {
                for(int i=0;i<dry.Length;i++)
                    if(dry[i]>clock && (p-stains[i]).sqrMagnitude<.75f) bloody=clock+1.6f;
                bool red=bloody>clock && PlayerPrefs.GetInt("PZS.Blood",1)!=0;
                if(red || sector==3)
                {
                    var view=prints[step];
                    view.enabled=true;
                    view.color=red ? new Color(.53f,.055f,.09f,.76f) : new Color(.14f,.25f,.37f,.76f);
                    view.transform.SetPositionAndRotation(p,Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.up,p-last)));
                    fade[step]=clock+8;
                    step=(step+1)%prints.Length;
                }
                last=p;
            }
            if(!weather.FullParticles) { Hide(); return; }
            bool outdoor=sector<2 || sector==3;
            float t=clock%17;
            rat.enabled=t<6;
            if(rat.enabled)
            {
                rat.sprite=FieldArt.Get(16+(int)(clock*11)%4);
                rat.transform.position=new Vector3(t*7-21,-6.9f+.38f*Mathf.Sin(t*4));
            }
            t=(clock+13)%23;
            crow.enabled=outdoor && t<7;
            if(crow.enabled)
            {
                crow.sprite=FieldArt.Get(12+(int)(clock*8)%4);
                crow.transform.position=new Vector3(t*6-21,8-t*.65f+.22f*Mathf.Sin(t*5));
            }
            t=(clock+9)%47;
            chopper.enabled=rotor.enabled=outdoor && t<5 && game.WaveManager.Events.Current!=Incident.Drop;
            if(!chopper.enabled) return;
            chopper.transform.position=new Vector3(t*10-25,7-t*.85f);
            rotor.transform.SetPositionAndRotation(chopper.transform.position+Vector3.right*.55f,
                Quaternion.Euler(0,0,clock*930));
        }
    }
}
