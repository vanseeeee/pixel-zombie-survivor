using PixelZombieSurvivor.Building;
using PixelZombieSurvivor.Combat;
using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    // One static collider occupies four cells. Neutral cover has no resale value.
    public sealed class SectorCover : DamageableBehaviour
    {
        private Vector2Int center;
        private bool placed,vehicle;

        internal void Place(Vector2Int point, float hp,bool car=false)
        {
            center=point;
            vehicle=car;
            faction=Faction.Neutral;
            SetMaxHealth(hp);
            gameObject.AddComponent<BoxCollider2D>().size=new Vector2(1.94f,1.94f);
            GridManager.Instance.SetCover(center,true);
            placed=true;
        }

        public void Remove()
        {
            if(!placed) return;
            placed=false;
            GridManager.Instance.SetCover(center,false);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        protected override void OnDeath()
        {
            if(vehicle) CombatEffects.Instance?.Blast(transform.position);
            else CombatEffects.Instance?.Impact(transform.position,false);
            Remove();
        }
    }
}
