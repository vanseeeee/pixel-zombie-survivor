using PixelZombieSurvivor.Waves;
using PixelZombieSurvivor.Combat;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Building;
using UnityEngine;

namespace PixelZombieSurvivor.Enemies
{
    public sealed partial class Zombie
    {
        private float emergeAt, nextRaise;
        public void Push(Vector2 direction,float distance)
        {
            if(emergeAt>0 || !GridManager.Instance) return;
            Vector2 point=body.position+direction.normalized*distance;
            if(!GridManager.Instance.IsOccupied(GridManager.Instance.WorldToCell(point)))
                body.MovePosition(GridManager.Instance.ClampToArena(point));
        }
        private SpriteRenderer warning;

        private void SpawnSpecialist()
        {
            nextRaise=Time.time+4;
            emergeAt=0;
            visual.enabled=true;
            if(warning) warning.enabled=false;
            if(artRow!=7) return;
            if(!warning)
            {
                var obj=new GameObject("Dig warning");
                obj.transform.SetParent(transform,false);
                warning=obj.AddComponent<SpriteRenderer>();
                warning.sprite=NightBase.Cut(288,496,16,16);
                warning.color=new Color(1,.4f,.12f);
                warning.sortingOrder=3;
            }
            headGear.enabled=false;
            warning.enabled=true;
            warning.transform.localScale=Vector3.one*2;
            visual.enabled=false;
            bodyCollider.enabled=false;
            emergeAt=Time.time+1.4f;
        }

        private bool Underground()
        {
            if(emergeAt<=0) return false;
            if(Time.time<emergeAt) return true;
            if(!SpawnSearch.FindSpace(transform.position,.56f,out var p)) return true;
            body.position=p;
            arrived=Time.time;
            headGear.enabled=variant!=0;
            eyeLight.enabled=true;
            if(contactShadow) contactShadow.enabled=true;
            warning.enabled=false;
            visual.enabled=true;
            bodyCollider.enabled=true;
            emergeAt=0;
            return false;
        }

        public override void TakeDamage(DamageInfo damage)
        {
            if(emergeAt>0) return;
            if(artRow!=6 && damage.SourceFaction==Faction.Player)
            {
                foreach(var ally in ActiveZombies)
                {
                    if(!ally || ally.artRow!=6 || !ally.IsAlive ||
                       (ally.transform.position-transform.position).sqrMagnitude>5.76f) continue;
                    damage=new DamageInfo(damage.Amount*.55f,damage.Point,damage.Direction,damage.SourceFaction,damage.Source);
                    CombatEffects.Instance?.Beam(ally.transform.position,transform.position,Color.cyan,.04f);
                    break;
                }
            }
            base.TakeDamage(damage);
        }

        private void Explode()
        {
            var p=transform.position;
            CombatEffects.Instance?.Shot(p,Vector3.up,1.8f);
            var hit=new DamageInfo(attackDamage,p,Vector2.zero,Faction.Enemy,gameObject);
            if(player && (player.transform.position-p).sqrMagnitude<6.25f) player.TakeDamage(hit);
            for(int i=BuildingBase.Active.Count-1;i>=0;i--)
            {
                var b=BuildingBase.Active[i];
                if(b && (b.transform.position-p).sqrMagnitude<6.25f) b.TakeDamage(hit);
            }
            Die();
        }
    }
}
