using PixelZombieSurvivor.Building;
using PixelZombieSurvivor.Combat;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Player;
using PixelZombieSurvivor.Data;
using UnityEngine;

namespace PixelZombieSurvivor.Enemies
{
    public sealed partial class BossController
    {
        public enum Pattern { None, Acid, Hatch, Ram, Rockets, Pulse, Slam, Rush }
        public Pattern WarningPattern
        {
            get
            {
                if(!IsAlive) return Pattern.None;
                if(sector!=0) return attack;
                if(action==Move.Aim) return Pattern.Rush;
                return action==Move.Windup ? Pattern.Slam : Pattern.None;
            }
        }

        // Both the ground indicator and the HUD read the same scaled clock as the hit.
        public float WarningProgress => WarningPattern==Pattern.None ? 0f :
            Mathf.InverseLerp(castAt,sector==0 ? until : releaseAt,Time.time);

        private static void ExpandRing(SpriteRenderer clock, SpriteRenderer edge, float progress)
        {
            clock.enabled=true;
            clock.color=Color.Lerp(edge.color,Color.white,progress*.8f);
            clock.transform.position=edge.transform.position;
            clock.transform.localScale=edge.transform.localScale*Mathf.Lerp(.08f,1,progress);
        }

        private Pattern attack;
        private WaveSettingsSO tuning;
#if UNITY_EDITOR
        public bool WarningVisible => attack!=Pattern.None && attack!=Pattern.Slam &&
            (rushLane.enabled || zones[0].ring.enabled);
        public float LastRelease { get; private set; }
        public int ReleasedSpecials { get; private set; }
#endif
        private sealed class Zone
        {
            public Vector2 center;
            public float radius, expires, tick;
            public bool infected;
            public SpriteRenderer ring, clock, fill, missile;
        }

        private readonly Zone[] zones=new Zone[7];
        private static readonly Sprite[] bossFrames=new Sprite[40];
        private static readonly Sprite[] patches=new Sprite[6];
        private SpriteRenderer rushLane;
        private PlayerController survivor;
        private int sequence, zoneCount, burstLeft;
        private float castAt, releaseAt, recoveryEnd, nextRound;
        private Vector2 lockedAim, rushEnd;
        private bool crushed;
        private static readonly Color Acid=new Color(.64f,1,.1f);
        private static readonly Color Infection=new Color(1,.21f,.54f);
        private static readonly Color Strike=new Color(1,.36f,.09f);

        private SpriteRenderer Marker(string label,Sprite sprite,int order)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(transform,false);
            var view=obj.AddComponent<SpriteRenderer>();
            view.sprite=sprite;
            view.sortingOrder=order;
            view.enabled=false;
            return view;
        }

        private void PrepareEncounter()
        {
            tuning=database.WaveSettings;
            if(!bossFrames[0])
            {
                var sheet=Resources.Load<Texture2D>("Commanders");
                for(int i=0;i<patches.Length;i++)
                    patches[i]=Sprite.Create(sheet,new Rect(768+i%3*64,448-i/3*64,64,64),
                        Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
                for(int i=0;i<bossFrames.Length;i++)
                    bossFrames[i]=Sprite.Create(sheet,new Rect(i%8*96,416-i/8*96,96,96),
                        Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
            }
            visual.sprite=bossFrames[(sector-1)*8];
            LoadAttackArt();
            rushLane=Marker("Charge lane",lane,6);
            for(int i=0;i<zones.Length;i++)
            {
                zones[i]=new Zone {
                    ring=Marker("Impact warning",circle,6),
                    clock=Marker("Impact timer",circle,7),
                    fill=Marker("Contaminated ground",patches[0],-5),
                    missile=Marker("Incoming rocket",NightBase.Detail(240,320,32,16),18)
                };
            }
        }

        private void Mark(Vector2 point,float radius,Color tint)
        {
            var z=zones[zoneCount++];
            z.center=GridManager.Instance.ClampToArena(point,.25f);
            z.radius=radius;
            z.ring.enabled=true;
            z.ring.color=tint;
            z.ring.transform.position=z.center;
            z.ring.transform.localScale=Vector3.one*(radius*48/124);
        }

        private void WindUp(Pattern kind)
        {
            attack=kind;
            moving=false;
            castAt=Time.time;
            releaseAt=castAt+(kind==Pattern.Slam ? .68f : tuning.WarningSeconds)/Mathf.Sqrt(PhaseSpeed());
            Vector2 point=player.transform.position;
            lockedAim=(point-body.position).normalized;
            if(lockedAim.sqrMagnitude<.01f) lockedAim=Vector2.right;
            visual.flipX=lockedAim.x<0;
            zoneCount=kind==Pattern.Slam ? 6 : 0;
            if(kind==Pattern.Ram)
            {
                rushEnd=GridManager.Instance.ClampToArena(body.position+lockedAim*12,.86f);
                Vector2 delta=rushEnd-body.position;
                rushLane.enabled=true;
                rushLane.color=Color.cyan;
                rushLane.transform.position=body.position+delta*.5f;
                rushLane.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                rushLane.transform.localScale=new Vector3(delta.magnitude*24/256,.94f,1);
            }
            else if(kind==Pattern.Slam) Mark(body.position,meleeRadius,Strike);
            else
            {
                int count=kind==Pattern.Pulse ? phase+3 : phase+1;
                for(int i=0;i<count;i++)
                {
                    float angle=sequence*1.7f+(i-1)*Mathf.PI*2/(count-1);
                    Vector2 offset=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    Vector2 spot=i==0 ? point : point+offset*3.4f;
                    if(kind==Pattern.Rockets && i==1)
                    {
                        var tower=BuildingBase.FindNearest(point,12);
                        if(tower) spot=tower.transform.position;
                    }
                    Mark(spot,kind==Pattern.Rockets?1.55f:1.85f,
                        kind==Pattern.Acid ? Acid : kind==Pattern.Rockets ? Strike : Infection);
                }
            }
            AudioService.Instance?.PlayHostile(sector+2);
        }

        private void Detonate(Zone z)
        {
            CombatEffects.Instance?.Blast(z.center);
            var delta=(Vector2)player.transform.position-z.center;
            if(delta.sqrMagnitude<=z.radius*z.radius)
                player.TakeDamage(new DamageInfo(tuning.RocketDamage*damageMultiplier,z.center,delta,Faction.Enemy,gameObject));
            for(int i=BuildingBase.Active.Count-1;i>=0;i--)
            {
                var b=BuildingBase.Active[i];
                if(!b || !b.IsAlive) continue;
                delta=(Vector2)b.transform.position-z.center;
                if(delta.sqrMagnitude<=z.radius*z.radius)
                    b.TakeDamage(new DamageInfo(23*damageMultiplier,z.center,delta,Faction.Enemy,gameObject));
            }
        }

        private void ReleaseAttack()
        {
#if UNITY_EDITOR
            if(attack!=Pattern.Slam) { ReleasedSpecials++; LastRelease=Time.time; }
#endif
            rushLane.enabled=false;
            recoveryEnd=Time.time+.45f;
            if(attack!=Pattern.Slam) nextVolleyTime=Time.time+volleyCooldown/PhaseSpeed();
            for(int i=attack==Pattern.Slam ? 6 : 0;i<zoneCount;i++)
            {
                var z=zones[i];
                z.clock.enabled=z.missile.enabled=false;
                if(attack==Pattern.Acid || attack==Pattern.Hatch)
                {
                    z.infected=attack==Pattern.Hatch;
                    z.tick=Time.time;
                    z.expires=Time.time+tuning.HazardSeconds;
                    z.fill.enabled=true;
                    z.fill.sprite=patches[z.infected?3:0];
                    z.fill.color=Color.white;
                    z.fill.transform.position=z.center;
                    z.fill.transform.localScale=Vector3.one*(z.radius*48/64);
                    if(z.infected && i>0) waveManager.SpawnReinforcements(z.center,1);
                }
                else
                {
                    z.ring.enabled=false;
                    if(attack!=Pattern.Slam) Detonate(z);
                }
            }
            if(attack==Pattern.Slam)
            {
                PerformMeleeSmash();
                CombatEffects.Instance?.Impact(body.position,false);
            }
            else if(attack==Pattern.Ram)
            {
                crushed=false;
                chargeUntil=Time.time+Vector2.Distance(rushEnd,body.position)/tuning.RamSpeed+.05f;
                AudioService.Instance?.PlayDash();
            }
            else if(attack==Pattern.Rockets)
            {
                burstLeft=phase+1;
                nextRound=Time.time+.38f;
            }
            else if(attack==Pattern.Acid || attack==Pattern.Pulse ||
                    (sector==5 && phase==3 && attack==Pattern.Hatch)) FireVolley(lockedAim);
            if(attack==Pattern.Acid || attack==Pattern.Hatch)
                nextVolleyTime=Mathf.Max(nextVolleyTime,Time.time+tuning.HazardSeconds+.1f);
            attack=Pattern.None;
        }

        private void TickGround()
        {
            foreach(var z in zones)
            {
                if(z.expires<=0) continue;
                if(Time.time>=z.expires)
                {
                    z.fill.enabled=z.ring.enabled=false;
                    z.expires=0;
                    continue;
                }
                z.ring.transform.position=z.fill.transform.position=z.center;
                z.fill.sprite=patches[(z.infected?3:0)+(int)(Time.time*6)%3];
                z.fill.color=new Color(1,1,1,Mathf.Clamp01((z.expires-Time.time)*3));
                if(Time.time<z.tick) continue;
                z.tick=Time.time+tuning.HazardInterval;
                Vector2 delta=(Vector2)player.transform.position-z.center;
                if(delta.sqrMagnitude>z.radius*z.radius) continue;
                if(z.infected && survivor && !survivor.IsDashing) survivor.Freeze(.65f);
                player.TakeDamage(new DamageInfo((z.infected ? tuning.AcidDamage*.5f : tuning.AcidDamage)*damageMultiplier,z.center,delta,Faction.Enemy,gameObject));
            }
        }

        private bool TickEncounter()
        {
            if(!player || !player.IsAlive || Time.deltaTime<=0) return true;
            float now=Time.time;
            TickGround();
            if(!player.IsAlive) return true;
            int first=(sector-1)*8;
            if(attack!=Pattern.None)
            {
                float t=WarningProgress;
                if(attack==Pattern.Ram)
                    rushLane.color=Color.Lerp(Color.cyan,Color.white,t*t);
                else
                    for(int i=attack==Pattern.Slam ? 6 : 0;i<zoneCount;i++)
                        ExpandRing(zones[i].clock,zones[i].ring,t);
                visual.sprite=bossFrames[first+(t<.55f?4:5)];
                if(attack==Pattern.Rockets)
                {
                    for(int i=0;i<zoneCount;i++)
                    {
                        var z=zones[i];
                        z.missile.enabled=true;
                        Vector2 arc=Vector2.up*(4*Mathf.Sin(t*Mathf.PI));
                        Vector2 velocity=z.center-body.position+Vector2.up*(4*Mathf.PI*Mathf.Cos(t*Mathf.PI));
                        z.missile.transform.SetPositionAndRotation(Vector2.Lerp(body.position,z.center,t)+arc,
                            Quaternion.Euler(0,0,Mathf.Atan2(velocity.y,velocity.x)*Mathf.Rad2Deg));
                    }
                }
                if(now>=releaseAt) ReleaseAttack();
                return true;
            }
            if(burstLeft>0 && now>=nextRound)
            {
                burstLeft--;
                nextRound=now+.2f;
                FireVolley(lockedAim);
            }
            if(now<chargeUntil || now<recoveryEnd)
            {
                visual.sprite=bossFrames[first+(now<chargeUntil || recoveryEnd-now>.2f?6:7)];
                return true;
            }
            bool floating=sector==2 || sector==5;
            int frame=moving || floating ? (int)(now*(moving?8:4))%4 : 0;
            visual.sprite=bossFrames[first+frame];
            if(now<nextVolleyTime || burstLeft>0) return false;
            sequence++;
            Pattern kind=(Pattern)sector;
            if(sector==5)
            {
                int cycle=(sequence-1)%(phase*2);
                kind=cycle switch { 1=>Pattern.Acid, 2=>Pattern.Hatch, 3=>Pattern.Rockets,
                    4=>Pattern.Ram, _=>Pattern.Pulse };
            }
            WindUp(kind);
            return true;
        }

        private void RamStep()
        {
            Vector2 next=Vector2.MoveTowards(body.position,rushEnd,tuning.RamSpeed*Time.fixedDeltaTime);
            var obstacle=BuildingBase.FindNearest(next,1.38f);
            var cover=Sector.Instance.Obstruction(next,.81f);
            if(obstacle || cover)
            {
                DamageableBehaviour victim=obstacle ? (DamageableBehaviour)obstacle : cover;
                victim.TakeDamage(new DamageInfo(105*damageMultiplier,next,lockedAim,Faction.Enemy,gameObject));
                CombatEffects.Instance?.Blast(next);
                chargeUntil=0;
                recoveryEnd=Time.time+.6f;
                return;
            }
            if(!crushed && ((Vector2)player.transform.position-next).sqrMagnitude<=1.56f)
            {
                crushed=true;
                if(survivor && !survivor.IsDashing) survivor.Freeze(1.3f);
                player.TakeDamage(new DamageInfo(tuning.RamDamage*damageMultiplier,next,lockedAim,Faction.Enemy,gameObject));
            }
            body.MovePosition(next);
            if((next-rushEnd).sqrMagnitude<.001f) chargeUntil=0;
        }
    }
}
