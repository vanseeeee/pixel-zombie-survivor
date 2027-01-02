using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Player;
using UnityEngine;

namespace PixelZombieSurvivor.Waves
{
    public enum Incident { Quiet, Drop, Blackout, Acid, Convoy, Sprint, Horde, Siege, Boss }

    public sealed class FieldEvents : MonoBehaviour
    {
        private static readonly string[] labels={"ПЕРЕДЫШКА","ВОЗДУШНЫЙ ГРУЗ","СБОЙ ПИТАНИЯ",
            "КИСЛОТНЫЙ ДОЖДЬ","ВОЕННЫЙ КОНВОЙ","НАШЕСТВИЕ БЕГУНОВ","ОРДА","ЭЛИТНЫЕ ГРОМИЛЫ","БОСС"};
        public static string Label(Incident id) => labels[(int)id];

        public static Incident Plan(int seed,int wave)
        {
            if(wave%5==0) return Incident.Boss;
            if(wave==1) return Incident.Quiet;
            if(wave==2 || wave%5==1) return Incident.Drop;
            int chapter=wave/5;
            if(wave%5==4) return chapter==0 ? Incident.Sprint : (Incident)(5+(seed+chapter)%3);
            return (Incident)(2+(seed+chapter+(wave%5==3 ? 1:0))%3);
        }

        public Incident Current { get; private set; }
        private WaveManager waves;
        private PlayerHealth player;
        private PlayerWeaponController guns;
        private SpriteRenderer aircraft, rotor, box, chute, marker, escort;
        private Vector3 landing;
        private float start, nextRain, hitAt;
        private bool collected;
        private int delivery;
        public bool PowerCut => Current==Incident.Blackout && Time.time-start<7;
        public static bool Dark => GameManager.Instance && GameManager.Instance.WaveManager &&
            GameManager.Instance.WaveManager.Events && GameManager.Instance.WaveManager.Events.PowerCut;

        private SpriteRenderer Make(string label,Sprite sprite,int order)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(transform,false);
            var view=obj.AddComponent<SpriteRenderer>();
            view.sortingOrder=order;
            view.sprite=sprite;
            view.enabled=false;
            return view;
        }

        internal void Begin(WaveManager owner,PlayerHealth survivor)
        {
            waves=owner;
            player=survivor;
            guns=player.GetComponent<PlayerWeaponController>();
            if(!marker)
            {
                marker=Make("Field marker",FieldArt.Get(5),4);
                aircraft=Make("Air support",Sector.Region(0,448,128,64),26);
                rotor=Make("Rotor",RuntimeSprites.White,27);
                rotor.color=new Color(.8f,.89f,1,.56f);
                rotor.transform.localScale=new Vector3(5,.12f,1);
                escort=Make("Escort",FieldArt.Get(7),6);
                box=Make("Supply",FieldArt.Get(0),11);
                chute=Make("Canopy",FieldArt.Get(1),12);
            }
            End();
            Current=owner.Forecast(owner.CurrentWave);
            start=Time.time;
            nextRain=start+1.5f;
            hitAt=0;
            delivery=0;
            if(Current==Incident.Drop || Current==Incident.Convoy) ChooseLanding();
        }

        private void ChooseLanding()
        {
            collected=false;
            float angle=(waves.Seed%99+waves.CurrentWave+delivery*3)*1.8f;
            Vector3 point=player.transform.position+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle))*5;
            if(!SpawnSearch.FindSpace(point,.52f,out landing)) { collected=true; return; }
            marker.sprite=FieldArt.Get(5);
            marker.transform.position=landing;
            marker.enabled=true;
        }

        internal void End()
        {
            Current=Incident.Quiet;
            if(marker) marker.enabled=rotor.enabled=box.enabled=aircraft.enabled=escort.enabled=chute.enabled=false;
        }

        private void Update()
        {
            if(Current==Incident.Quiet || Current==Incident.Boss) return;
            if(!waves || !waves.IsWaveActive || !player || !player.IsAlive) { End(); return; }
            if(Time.deltaTime<=0) return;
            if(Current==Incident.Acid) Rain();
            if(Current==Incident.Drop || Current==Incident.Convoy) Deliver(Time.time-start);
        }

        private void Rain()
        {
            if(hitAt>0)
            {
                float remaining=hitAt-Time.time;
                marker.transform.localScale=Vector3.one*(2.45f+.12f*Mathf.Cos(remaining*14));
                if(remaining>0) return;
                hitAt=0;
                marker.enabled=false;
                if((player.transform.position-landing).sqrMagnitude<2.25f)
                    player.TakeDamage(new DamageInfo(8,landing,Vector2.zero,Faction.Enemy,gameObject));
            }
            if(Time.time<nextRain) return;
            nextRain=Time.time+3.4f;
            hitAt=Time.time+1.1f;
            landing=player.transform.position;
            marker.sprite=FieldArt.Get(6);
            marker.transform.position=landing;
            marker.enabled=true;
        }

        private void Deliver(float t)
        {
            if(collected && t>=5)
            {
                if(aircraft.enabled) aircraft.enabled=rotor.enabled=escort.enabled=false;
                return;
            }
            bool truck=Current==Incident.Convoy;
            float x=landing.x+(t-2)*19;
            if(truck)
            {
                aircraft.sprite=escort.sprite;
                aircraft.sortingOrder=6;
                aircraft.transform.localScale=escort.transform.localScale=Vector3.one*2.35f;
                escort.enabled=t<5;
                escort.transform.position=new Vector3(x-4,9);
            }
            else
            {
                aircraft.sprite=Sector.Region(0,448,128,64);
                aircraft.sortingOrder=26;
                aircraft.transform.localScale=Vector3.one;
                rotor.enabled=t<5;
            }
            aircraft.enabled=t<5;
            aircraft.transform.position=new Vector3(x,truck?9:landing.y+4);
            rotor.transform.SetPositionAndRotation(aircraft.transform.position+Vector3.right*.55f,
                Quaternion.Euler(0,0,t*980));
            if(collected) return;
            marker.transform.localScale=Vector3.one*(1.55f+.18f*Mathf.Sin(6*t));
            if(t<2) return;
            float altitude=Mathf.Max(0,4-2*(t-2));
            box.enabled=true;
            box.transform.position=landing+Vector3.up*altitude;
            chute.enabled=altitude>0;
            chute.transform.position=box.transform.position+Vector3.up*1.05f;
            if(altitude>0 || (player.transform.position-landing).sqrMagnitude>1.8f) return;
            collected=true;
            marker.enabled=box.enabled=false;
            StartMenu.RecordCargo();
            guns.AddAmmoToAll(35);
            player.RestoreHealth(20);
            CurrencyManager.Instance.Add(75);
            AudioService.Instance?.PlayCoin();
            if(truck && delivery++==0) ChooseLanding();
        }
    }
}
