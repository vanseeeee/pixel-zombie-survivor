using PixelZombieSurvivor.Combat;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Data;
using PixelZombieSurvivor.Enemies;
using UnityEngine;

namespace PixelZombieSurvivor.Building
{
    public sealed class DefenceModule : MonoBehaviour
    {
        private static readonly Sprite[] sprites = new Sprite[60];
        private static Texture2D sheet;
        private BuildingBase owner;
        private SpriteRenderer housing, barrel;
        private float next;
        private Vector3 home;
        private SpriteRenderer damage;
        private int wear;
        private float nextSpark;

        private static Sprite Slice(int index)
        {
            if (sprites[index]) return sprites[index];
            if (!sheet) sheet=Resources.Load<Texture2D>("Defence");
            Rect rect=index<55 ? new Rect(index%16*24,488-index/16*24,24,24) :
                new Rect((index-55)*32,392,32,24);
            return sprites[index]=Sprite.Create(sheet,rect,Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
        }

        public static Sprite Icon(BuildingDataSO data,int level=1)
        {
            if(data.BuildingType==BuildingType.Station) return FieldArt.Get(23+Mathf.Clamp(level,1,5));
            int row=data.name=="Building_HeavyTurret"?10:(int)data.BuildingType;
            return Slice(row*5+Mathf.Clamp(level-1,0,4));
        }

        public static float Range(BuildingDataSO data,int level)
        {
            switch(data.BuildingType)
            {
                case BuildingType.Wall:
                case BuildingType.MoneyGenerator: return 0;
                case BuildingType.RepairStation:
                case BuildingType.Drone: return data.GetRepairRadius(level);
                default: return data.GetTurretRange(level);
            }
        }

        private void Start()
        {
            owner=GetComponent<BuildingBase>();
            housing=GetComponent<SpriteRenderer>();
            var head=transform.Find("Barrel");
            if(head) barrel=head.GetComponent<SpriteRenderer>();
            home=transform.position;
            owner.Upgraded+=Render;
            owner.HealthChanged+=SetWear;
            SetWear(owner,owner.CurrentHealth,owner.MaxHealth);
            Render(owner);
        }

        private void Render(BuildingBase building)
        {
            if (!building.Data) return;
            if(housing) housing.sprite=Icon(building.Data,building.Level);
            if(barrel) barrel.sprite=Slice(54+Mathf.Clamp(building.Level,1,5));
        }

        private void SetWear(DamageableBehaviour building,float hp,float max)
        {
            float ratio=hp/Mathf.Max(1,max);
            wear=ratio<=.25f?3:ratio<=.5f?2:ratio<=.75f?1:0;
            if(wear==0)
            {
                if(damage) damage.enabled=false;
                return;
            }
            if(!damage)
            {
                damage=new GameObject("Damage").AddComponent<SpriteRenderer>();
                damage.transform.SetParent(transform,false);
                damage.sortingOrder=housing?housing.sortingOrder+1:6;
            }
            damage.sprite=NightBase.Symbol(39+wear);
            damage.enabled=true;
        }

        private void Update()
        {
            home=transform.position;
            if(wear>=2 && owner.IsAlive && Time.time>=nextSpark)
            {
                nextSpark=Time.time+(wear==3 ? .44f : 1.6f);
                CombatEffects.Instance?.Malfunction(home,wear==3);
            }
            if(!owner.IsAlive || !owner.Data || Time.deltaTime<=0) return;
            var data=owner.Data;
            var kind=data.BuildingType;
            if(kind==BuildingType.Station) return;
            if((int)kind<4 || (!owner.Powered && kind!=BuildingType.Mine && !flying)) return;
            int level=owner.Level;
            if(kind==BuildingType.Drone)
            {
                FlyDrone(data,level);
                return;
            }
            if(flying)
            {
                FlyRocket();
                return;
            }
            if(Time.time<next) return;
            float radius=Range(data,level);
            next=Time.time+.15f;
            var target=EnemyRegistry.FindNearest(home,radius);
            if(!target) return;
            next=Time.time+data.GetTurretShotInterval(level)/owner.PowerBonus;
            Vector3 aim=(target.transform.position-home).normalized;
            if(kind==BuildingType.Rocket)
            {
                Launch(target.transform.position,data.TurretProjectileSpeed,data.GetTurretDamage(level));
                return;
            }
            ApplyArea(kind,home,aim,kind==BuildingType.Mine?3:radius,data.GetTurretDamage(level));
            if(kind==BuildingType.Mine) owner.Demolish(false);
        }

        private void ApplyArea(BuildingType kind,Vector3 centre,Vector3 aim,float radius,float amount)
        {
            if(kind==BuildingType.Rocket || kind==BuildingType.Mine)
                CombatEffects.Instance?.Blast(centre);
            var active=EnemyRegistry.Active;
            for(int i=active.Count-1;i>=0;i--)
            {
                if(i>=active.Count) continue;
                var enemy=active[i];
                if (!enemy || !enemy.IsAlive) continue;
                Vector3 p=enemy.transform.position;
                if((p-centre).sqrMagnitude>radius*radius) continue;
                if(kind==BuildingType.Flame && Vector3.Dot((p-home).normalized,aim)<.82f) continue;
                if(kind==BuildingType.Frost && enemy is Zombie zombie) zombie.Chill();
                if(kind==BuildingType.Flame || kind==BuildingType.Fence || kind==BuildingType.Frost)
                    CombatEffects.Instance?.Beam(home,p,kind==BuildingType.Flame?new Color(1,.32f,.04f):Color.cyan,
                        kind==BuildingType.Flame ? .28f:.05f);
                enemy.TakeDamage(new DamageInfo(amount,p,p-centre,Faction.Player,gameObject));
            }
        }

        private SpriteRenderer aircraft;
        private BuildingBase patient;
        private bool flying;
        private Vector3 landing;
        private float departure,travel,blastDamage,nextBeam;

        private void PrepareFlight(Sprite sprite)
        {
            if(!aircraft)
            {
                aircraft=new GameObject("Airborne").AddComponent<SpriteRenderer>();
                aircraft.transform.SetParent(transform,false);
                aircraft.sortingOrder=16;
                aircraft.transform.position=home;
            }
            aircraft.enabled=true;
            aircraft.sprite=sprite;
        }

        private void Launch(Vector3 destination,float speed,float amount)
        {
            PrepareFlight(NightBase.Detail(240,320,32,16));
            flying=true;
            landing=destination;
            blastDamage=amount;
            departure=Time.time;
            travel=Mathf.Max(.18f,(destination-home).magnitude/Mathf.Max(.1f,speed));
            FlyRocket();
        }

        private void FlyRocket()
        {
            float t=Mathf.Clamp01((Time.time-departure)/travel);
            Vector3 arc=Vector3.up*(1.15f*Mathf.Sin(t*Mathf.PI));
            Vector3 tangent=landing-home+Vector3.up*(1.15f*Mathf.PI*Mathf.Cos(t*Mathf.PI));
            aircraft.transform.SetPositionAndRotation(Vector3.Lerp(home,landing,t)+arc,
                Quaternion.Euler(0,0,Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg));
            if(t<1) return;
            flying=false;
            aircraft.enabled=false;
            ApplyArea(BuildingType.Rocket,landing,tangent.normalized,2.4f,blastDamage);
        }

        private void FlyDrone(BuildingDataSO data,int level)
        {
            if(Time.time>=next)
            {
                next=Time.time+.25f;
                float radius=data.GetRepairRadius(level);
                float lowest=1;
                patient=null;
                foreach(var b in BuildingBase.Active)
                {
                    if(!b || b==owner || !b.IsAlive || (b.transform.position-home).sqrMagnitude>radius*radius) continue;
                    float fraction=b.CurrentHealth/b.MaxHealth;
                    if(fraction<lowest) { lowest=fraction; patient=b; }
                }
            }
            bool working=patient && patient.IsAlive && patient.CurrentHealth<patient.MaxHealth;
            Vector3 destination=(working ? patient.transform.position : home)+Vector3.up*.92f;
            PrepareFlight(NightBase.Detail(272+32*((int)(Time.time*27)%3),320,32,24));
            aircraft.transform.position=Vector3.MoveTowards(aircraft.transform.position,destination,
                data.TurretProjectileSpeed*Time.deltaTime);
            if(!working || (destination-aircraft.transform.position).sqrMagnitude>.04f) return;
            patient.Heal(data.GetRepairPerSecond(level)*Time.deltaTime);
            if(Time.time<nextBeam) return;
            nextBeam=Time.time+.11f;
            CombatEffects.Instance?.Beam(aircraft.transform.position,patient.transform.position,Color.green,.055f);
        }
    }
}
