using PixelZombieSurvivor.Building;
using PixelZombieSurvivor.Combat;
using PixelZombieSurvivor.Core;
using UnityEngine;

namespace PixelZombieSurvivor.Enemies
{
    public sealed partial class BossController
    {
        private enum Move { Hunt, Aim, Rush, Windup, Recover }
        private Move action;
        private float until, nextRush, nextSwing;
        private Vector2 destination;
        private SpriteRenderer warning, bladeClock;
        private static Sprite[] poses;
        private static Sprite lane, circle;
        private bool ramHit, followUp;
        private const float RushSpeed = 15f;

        private static void LoadAttackArt()
        {
            if(poses==null || !poses[0])
            {
                var sheet=Resources.Load<Texture2D>("Butcher");
                Sprite Cut(int x,int y,int w,int h) => Sprite.Create(sheet,new Rect(x,512-y-h,w,h),
                    Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
                poses=new Sprite[16];
                for(int i=0;i<16;i++) poses[i]=Cut(i%4*96,i/4*96,96,96);
                lane=Cut(0,384,256,64);
                circle=Cut(384,0,128,128);
            }
        }

        private void PrepareButcher()
        {
            LoadAttackArt();
            visual.sprite=poses[0];
            warning=new GameObject("Butcher danger").AddComponent<SpriteRenderer>();
            warning.transform.SetParent(transform,false);
            warning.sortingOrder=6;
            warning.enabled=false;
            bladeClock=Marker("Impact timer",circle,7);
            moveSpeed=3.15f;
            meleeCooldown=1.72f;
            nextRush=Time.time+1.25f;
            nextSwing=Time.time+.85f;
        }

        private void AimRush()
        {
            Vector2 delta=(Vector2)player.transform.position-body.position;
            chargeDirection=delta.normalized;
            destination=GridManager.Instance.ClampToArena(body.position+chargeDirection*Mathf.Min(11,delta.magnitude+1.6f),.86f);
            Vector2 path=destination-body.position;
            chargeDirection=path.normalized;
            visual.flipX=path.x<0;
            action=Move.Aim;
            moving=false;
            ramHit=false;
            castAt=Time.time;
            until=castAt+.78f/PhaseSpeed();
            warning.sprite=lane;
            warning.enabled=true;
            warning.transform.position=body.position+path*.5f;
            warning.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(path.y,path.x)*Mathf.Rad2Deg);
            warning.transform.localScale=new Vector3(path.magnitude*24/256,2.4f*24/64,1);
            AudioService.Instance?.PlayHostile(3);
        }

        private void LiftBlade()
        {
            moving=false;
            action=Move.Windup;
            castAt=Time.time;
            until=castAt+.78f/PhaseSpeed();
            warning.sprite=circle;
            warning.enabled=true;
            warning.transform.localPosition=Vector3.zero;
            warning.transform.localRotation=Quaternion.identity;
            warning.transform.localScale=Vector3.one*(2*meleeRadius*24/124);
            AudioService.Instance?.PlayHostile(5);
        }

        private void ButcherUpdate()
        {
            if(!player || !player.IsAlive || Time.deltaTime<=0) return;
            float now=Time.time;
            if(warning.enabled)
                warning.color=Color.Lerp(new Color(1,.17f,.07f),new Color(1,.86f,.45f),WarningProgress*WarningProgress);
            switch(action)
            {
                case Move.Aim:
                    visual.sprite=poses[until-now>.28f?8:9];
                    if(now<until) return;
                    action=Move.Rush;
                    warning.enabled=false;
                    until=now+(destination-body.position).magnitude/RushSpeed+.04f;
                    AudioService.Instance?.PlayDash();
                    return;
                case Move.Rush:
                    visual.sprite=poses[10+((int)(now*18)%2)];
                    if(now<until && (destination-body.position).sqrMagnitude>.01f) return;
                    nextRush=now+4.4f/PhaseSpeed();
                    if(phase>=2) LiftBlade();
                    else {action=Move.Recover; until=now+.46f;}
                    return;
                case Move.Windup:
                    ExpandRing(bladeClock,warning,WarningProgress);
                    visual.sprite=poses[until-now>.3f?12:13];
                    if(now<until) return;
                    warning.enabled=bladeClock.enabled=false;
                    PerformMeleeSmash();
                    CombatEffects.Instance?.Blast(body.position);
                    nextSwing=now+meleeCooldown/PhaseSpeed();
                    action=Move.Recover;
                    until=now+.52f/PhaseSpeed();
                    return;
                case Move.Recover:
                    visual.sprite=poses[until-now>.18f?14:15];
                    if(now>=until)
                    {
                        action=Move.Hunt;
                        if(followUp)
                        {
                            followUp=false;
                            nextRush=now;
                        }
                    }
                    return;
            }
            Vector2 offset=(Vector2)player.transform.position-body.position;
            float distance=offset.magnitude;
            moving=distance>preferredDistance;
            if(Mathf.Abs(offset.x)>.04f) visual.flipX=offset.x<0;
            visual.sprite=poses[moving?(int)(now*10*PhaseSpeed())%8:0];
            if(now>=nextRush && distance>meleeRange)
            {
                followUp=phase==3 && !secondRush;
                secondRush=followUp;
                AimRush();
                return;
            }
            if(now>=nextSwing && (distance<=meleeRange || BuildingBase.FindNearest(body.position,1.8f)))
            {
                secondRush=false;
                LiftBlade();
            }
        }

        private bool secondRush;

        private void ButcherPhysics()
        {
            if(!player || !player.IsAlive) return;
            if(action!=Move.Hunt && action!=Move.Rush) body.linearVelocity=Vector2.zero;
            if(action==Move.Hunt && moving)
            {
                Vector2 goal=player.transform.position;
                var grid=GridManager.Instance;
                if(grid.TryPlayerApproach(body.position,goal,out var step)) goal=step;
                body.MovePosition(grid.ClampToArena(Vector2.MoveTowards(body.position,goal,
                    moveSpeed*PhaseSpeed()*Time.fixedDeltaTime),.86f));
                return;
            }
            if(action!=Move.Rush) return;
            Vector2 next=Vector2.MoveTowards(body.position,destination,RushSpeed*Time.fixedDeltaTime);
            var wall=BuildingBase.FindNearest(next,1.33f);
            if(wall)
            {
                wall.TakeDamage(new DamageInfo(145*damageMultiplier,next,chargeDirection,Faction.Enemy,gameObject));
                action=Move.Recover;
                until=Time.time+.32f;
                nextRush=Time.time+3;
                nextSwing=until;
                CombatEffects.Instance?.Blast(next);
                return;
            }
            if(!ramHit && ((Vector2)player.transform.position-next).sqrMagnitude<=1.2f*1.2f)
            {
                ramHit=true;
                player.TakeDamage(new DamageInfo(23*damageMultiplier,next,chargeDirection,Faction.Enemy,gameObject));
            }
            body.MovePosition(next);
        }
    }
}
