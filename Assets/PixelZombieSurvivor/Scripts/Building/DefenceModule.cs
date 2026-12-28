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
            Render(owner);
        }

        private void Render(BuildingBase building)
        {
            if (!building.Data) return;
            if(housing) housing.sprite=Icon(building.Data,building.Level);
            if(barrel) barrel.sprite=Slice(54+Mathf.Clamp(building.Level,1,5));
        }

        private void Update()
        {
            if(!owner.IsAlive || !owner.Data || Time.time<next) return;
            var data=owner.Data;
            var kind=data.BuildingType;
            if((int)kind<4) return;
            int level=owner.Level;
            float radius=Range(data,level);
            next=Time.time+.15f;
            if(kind==BuildingType.Drone)
            {
                Repair(radius,data.GetRepairPerSecond(level));
                return;
            }
            var target=EnemyRegistry.FindNearest(home,radius);
            if(!target) return;
            next=Time.time+data.GetTurretShotInterval(level);
            Vector3 aim=(target.transform.position-home).normalized;
            Vector3 centre=home;
            if(kind==BuildingType.Rocket)
            {
                centre=target.transform.position;
                radius=2.4f;
                CombatEffects.Instance?.Beam(home,centre,Color.yellow,.1f);
            }
            if(kind==BuildingType.Mine) radius=3;
            if(kind==BuildingType.Rocket || kind==BuildingType.Mine)
                CombatEffects.Instance?.Shot(centre,aim,1.8f);
            var active=EnemyRegistry.Active;
            for(int i=active.Count-1;i>=0;i--)
            {
                var enemy=active[i];
                if (!enemy || !enemy.IsAlive) continue;
                Vector3 p=enemy.transform.position;
                if((p-centre).sqrMagnitude>radius*radius) continue;
                if(kind==BuildingType.Flame && Vector3.Dot((p-home).normalized,aim)<.82f) continue;
                if(kind==BuildingType.Frost && enemy is Zombie zombie) zombie.Chill();
                if(kind==BuildingType.Flame || kind==BuildingType.Fence || kind==BuildingType.Frost)
                    CombatEffects.Instance?.Beam(home,p,kind==BuildingType.Flame?new Color(1,.32f,.04f):Color.cyan,
                        kind==BuildingType.Flame ? .28f:.05f);
                enemy.TakeDamage(new DamageInfo(data.GetTurretDamage(level),p,p-home,Faction.Player,gameObject));
            }
            if(kind==BuildingType.Mine) owner.Demolish(false);
        }

        private void Repair(float radius,float rate)
        {
            BuildingBase best=null;
            float lowest=1;
            foreach(var b in BuildingBase.Active)
            {
                if(!b || b==owner || !b.IsAlive || (b.transform.position-home).sqrMagnitude>radius*radius) continue;
                float fraction=b.CurrentHealth/b.MaxHealth;
                if(fraction<lowest) { lowest=fraction; best=b; }
            }
            if(!best) return;
            next=Time.time+.5f;
            best.Heal(rate*.5f);
            CombatEffects.Instance?.Beam(home,best.transform.position,Color.green,.055f);
        }
    }
}
