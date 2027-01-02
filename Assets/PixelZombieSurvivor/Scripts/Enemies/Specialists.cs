using PixelZombieSurvivor.Waves;
using PixelZombieSurvivor.Combat;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Data;
using PixelZombieSurvivor.Building;
using UnityEngine;

namespace PixelZombieSurvivor.Enemies
{
    public sealed partial class Zombie
    {
        private float emergeAt, nextRaise, raiseAt, strikeAt, recoverAt;
        private Vector2 lockedDirection;
        private SpriteRenderer warning, timer;
        private static readonly Color Danger=new Color(1,.23f,.08f);

        public void Push(Vector2 direction,float distance)
        {
            if(emergeAt>0 || !GridManager.Instance) return;
            Vector2 point=body.position+direction.normalized*distance;
            if(!GridManager.Instance.IsOccupied(GridManager.Instance.WorldToCell(point)))
                body.MovePosition(GridManager.Instance.ClampToArena(point));
        }

        // Indicators live on the physics root, independent of walk bob and facing.
        private void Signal(ref SpriteRenderer layer,HordeArt.Cue cue,Color color,float diameter)
        {
            if(!layer)
            {
                var obj=new GameObject("Enemy warning");
                obj.transform.SetParent(transform,false);
                layer=obj.AddComponent<SpriteRenderer>();
                layer.sortingOrder=5;
            }
            layer.sprite=HordeArt.Signal(cue);
            layer.color=color;
            layer.enabled=true;
            layer.transform.localPosition=Vector3.zero;
            layer.transform.localRotation=Quaternion.identity;
            layer.transform.localScale=Vector3.one*(24f*diameter/(124f*data.Scale));
        }

        private void ResetStrike()
        {
            strikeAt=recoverAt=raiseAt=0;
            if(warning) warning.enabled=false;
            if(timer) timer.enabled=false;
        }

        private void SpawnSpecialist()
        {
            ResetStrike();
            nextRaise=Time.time+4;
            emergeAt=0;
            visual.enabled=true;
            if(role!=ZombieRole.Digger) return;
            EnemyRegistry.Unregister(this);
            Signal(ref warning,HordeArt.Cue.Dig,new Color(1,.64f,.18f),1.85f);
            Signal(ref timer,HordeArt.Cue.Timer,Color.white,.1f);
            visual.enabled=false;
            bodyCollider.enabled=false;
            emergeAt=Time.time+data.DigDelay;
        }

        private bool Underground()
        {
            if(emergeAt<=0) return false;
            float t=1-Mathf.Clamp01((emergeAt-Time.time)/data.DigDelay);
            timer.transform.localScale=warning.transform.localScale*t;
            if(Time.time<emergeAt) return true;
            if(!SpawnSearch.FindSpace(body.position,.56f,out var p)) return true;
            if(((Vector2)p-body.position).sqrMagnitude>.001f)
            {
                // A new defence covered the warned cell. Warn again at the actual exit.
                body.position=p;
                emergeAt=Time.time+data.DigDelay;
                return true;
            }
            arrived=Time.time;
            if(crown && crown.sprite) crown.enabled=isElite;
            eyeLight.enabled=true;
            if(contactShadow) contactShadow.enabled=true;
            ResetStrike();
            visual.enabled=true;
            bodyCollider.enabled=true;
            emergeAt=0;
            EnemyRegistry.Register(this);
            return false;
        }

        private bool UpdateRaise()
        {
            if(raiseAt<=0)
            {
                if(Time.time<nextRaise || !waveManager || !waveManager.CanRaiseFallen) return false;
                moving=false;
                animator?.Pause();
                raiseAt=Time.time+data.RaiseDuration;
                Signal(ref warning,HordeArt.Cue.Boundary,new Color(.22f,1,.65f),2.3f);
                Signal(ref timer,HordeArt.Cue.Timer,Color.white,.1f);
                AudioService.Instance?.PlayHostile((int)role);
            }

            float t=1-Mathf.Clamp01((raiseAt-Time.time)/data.RaiseDuration);
            timer.transform.localScale=warning.transform.localScale*t;
            StrikePose(Mathf.Min(2,(int)(t*3)));
            if(Time.time<raiseAt) return true;
            ResetStrike();
            var raised=waveManager.RaiseFallen();
            nextRaise=Time.time+(raised ? 6f : 1f);
            if(raised)
                CombatEffects.Instance?.Beam(transform.position,raised.transform.position,new Color(.35f,1,.67f),.1f);
            recoverAt=Time.time+3f/data.AttackFramesPerSecond;
            StrikePose(3);
            return true;
        }

        private void StrikePose(int index)
        {
            var frames=art==null ? data.AttackFrames : art.Attack;
            if(frames!=null && frames.Length>0) visual.sprite=frames[Mathf.Min(index,frames.Length-1)];
        }

        private void BeginStrike()
        {
            animator?.Pause();
            lockedDirection=((Vector2)targetTransform.position-body.position).normalized;
            if(lockedDirection.sqrMagnitude<.01f) lockedDirection=Vector2.right;
            strikeAt=Time.time+data.Windup;
            nextAttackTime=Time.time+data.AttackCooldown;
            StrikePose(0);
            AudioService.Instance?.PlayHostile((int)role);
            if(role==ZombieRole.Bomb)
            {
                Signal(ref warning,HordeArt.Cue.Boundary,Danger,2*data.ExplosionRadius);
                Signal(ref timer,HordeArt.Cue.Timer,Danger,.1f);
            }
            else if(data.RangedAttack)
            {
                Signal(ref warning,HordeArt.Cue.Aim,data.ProjectileColor,1);
                float length=data.AttackRange+4f;
                warning.transform.localPosition=lockedDirection*((.55f+length*.5f)/data.Scale);
                warning.transform.localRotation=Quaternion.Euler(0,0,
                    Mathf.Atan2(lockedDirection.y,lockedDirection.x)*Mathf.Rad2Deg);
                warning.transform.localScale=new Vector3(length*24f/(256*data.Scale),.68f,1);
            }
        }

        private bool UpdateStrike()
        {
            if(strikeAt<=0 && recoverAt<=0) return false;
            UpdateVisuals();
            if(recoverAt>0)
            {
                if(Time.time<recoverAt)
                {
                    StrikePose(5-Mathf.Clamp(Mathf.CeilToInt((recoverAt-Time.time)*data.AttackFramesPerSecond)-1,0,2));
                    return true;
                }
                recoverAt=0;
                PlayWalkAnimation();
                return false;
            }

            float t=1-Mathf.Clamp01((strikeAt-Time.time)/data.Windup);
            StrikePose(Mathf.Min(2,(int)(t*3)));
            if(role==ZombieRole.Bomb)
            {
                timer.transform.localScale=warning.transform.localScale*t;
                timer.color=Color.Lerp(Danger,Color.white,t);
            }
            else if(data.RangedAttack)
                warning.color=Color.Lerp(data.ProjectileColor,Color.white,t*t);
            if(Time.time<strikeAt) return true;
            ResetStrike();
            if(role==ZombieRole.Bomb)
            {
                Explode();
                return true;
            }
            recoverAt=Time.time+3f/data.AttackFramesPerSecond;
            StrikePose(3);
            // Once committed, a swing can miss. Do not retarget during the wind-up.
            if(data.RangedAttack) FireAcid(lockedDirection);
            else if(targetTransform && target!=null && target.IsAlive)
            {
                Vector2 delta=(Vector2)targetTransform.position-body.position;
                float reach=Reach(target)+.08f;
                if(delta.sqrMagnitude<=reach*reach && Vector2.Dot(lockedDirection,delta)>=0)
                    target.TakeDamage(new DamageInfo(attackDamage,body.position,lockedDirection,Faction.Enemy,gameObject));
            }
            return true;
        }

        public override void TakeDamage(DamageInfo damage)
        {
            if(emergeAt>0 || !IsAlive) return;
            if(role!=ZombieRole.Shield && damage.SourceFaction==Faction.Player)
            {
                var ally=EnemyRegistry.ShieldNear(body.position);
                if(ally)
                {
                    damage=new DamageInfo(damage.Amount*.55f,damage.Point,damage.Direction,damage.SourceFaction,damage.Source);
                    CombatEffects.Instance?.Beam(ally.transform.position,transform.position,Color.cyan,.04f);
                }
            }
            base.TakeDamage(damage);
        }

        private void Explode()
        {
            var p=transform.position;
            CombatEffects.Instance?.Blast(p);
            var hit=new DamageInfo(attackDamage,p,Vector2.zero,Faction.Enemy,gameObject);
            float squared=data.ExplosionRadius*data.ExplosionRadius;
            if(player && (player.transform.position-p).sqrMagnitude<=squared) player.TakeDamage(hit);
            for(int i=BuildingBase.Active.Count-1;i>=0;i--)
            {
                var b=BuildingBase.Active[i];
                if(b && (b.transform.position-p).sqrMagnitude<=squared) b.TakeDamage(hit);
            }
            Die();
        }
    }
}
