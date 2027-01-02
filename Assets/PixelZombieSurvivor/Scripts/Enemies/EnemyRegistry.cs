using System.Collections.Generic;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Data;
using UnityEngine;

namespace PixelZombieSurvivor.Enemies
{
    /// <summary>
    /// Lightweight registry of hostile damageables. Turrets use it to target both
    /// regular zombies and the boss without depending on the Zombie component.
    /// </summary>
    public static class EnemyRegistry
    {
        private static readonly List<DamageableBehaviour> enemies = new List<DamageableBehaviour>();

        public static IReadOnlyList<DamageableBehaviour> Active => enemies;

        public static void Register(DamageableBehaviour enemy)
        {
            if (enemy != null && !enemies.Contains(enemy))
            {
                enemies.Add(enemy);
                revision=-1;
            }
        }

        public static void Unregister(DamageableBehaviour enemy)
        {
            if (enemy != null)
            {
                enemies.Remove(enemy);
                revision=-1;
            }
        }

        private static readonly Dictionary<Vector2Int,List<DamageableBehaviour>> cells =
            new Dictionary<Vector2Int,List<DamageableBehaviour>>();
        private static int revision = -1;
        private static Vector2Int Cell(Vector2 p) => Vector2Int.FloorToInt(p / 4f);

        private static void Reindex()
        {
            if(revision==Time.frameCount) return;
            revision=Time.frameCount;
            foreach(var bucket in cells.Values) bucket.Clear();
            foreach(var enemy in enemies)
            {
                if(!enemy || !enemy.IsAlive) continue;
                var key=Cell(enemy.transform.position);
                if(!cells.TryGetValue(key,out var bucket))
                    cells[key]=bucket=new List<DamageableBehaviour>(8);
                bucket.Add(enemy);
            }
        }

        private enum Filter { All, Zombies, Shields }

        internal static Zombie NearestZombie(Vector2 position,float maxRange)
            => Closest(position,maxRange,Filter.Zombies) as Zombie;

        public static DamageableBehaviour FindNearest(Vector2 position, float maxRange)
            => Closest(position,maxRange,Filter.All);

        internal static Zombie ShieldNear(Vector2 position) => Closest(position,2.4f,Filter.Shields) as Zombie;

        private static DamageableBehaviour Closest(Vector2 position,float maxRange,Filter filter)
        {
            Reindex();
            DamageableBehaviour nearest=null;
            float best=maxRange*maxRange;
            var min=Cell(position-Vector2.one*maxRange);
            var max=Cell(position+Vector2.one*maxRange);
            for(int x=min.x;x<=max.x;x++)
            for(int y=min.y;y<=max.y;y++)
            {
                if(!cells.TryGetValue(new Vector2Int(x,y),out var bucket)) continue;
                foreach(var enemy in bucket)
                {
                    if(!enemy || !enemy.IsAlive || enemy.Faction!=Faction.Enemy) continue;
                    if(filter!=Filter.All)
                    {
                        if(!(enemy is Zombie z)) continue;
                        if(filter==Filter.Shields && (!z.Data || z.Data.Role!=ZombieRole.Shield)) continue;
                    }
                    float distance=((Vector2)enemy.transform.position-position).sqrMagnitude;
                    if(distance<best) { best=distance; nearest=enemy; }
                }
            }
            return nearest;
        }

        internal static Vector2 Separation(Zombie self,Vector2 position,float radius)
        {
            Reindex();
            Vector2 force=Vector2.zero;
            var min=Cell(position-Vector2.one*radius);
            var max=Cell(position+Vector2.one*radius);
            for(int x=min.x;x<=max.x;x++)
            for(int y=min.y;y<=max.y;y++)
            {
                if(!cells.TryGetValue(new Vector2Int(x,y),out var bucket)) continue;
                foreach(var other in bucket)
                {
                    if(!other || other==self || !other.IsAlive) continue;
                    Vector2 delta=position-(Vector2)other.transform.position;
                    float squared=delta.sqrMagnitude;
                    if(squared>=radius*radius) continue;
                    if(squared<.00001f)
                    {
                        force+=self.GetEntityId().CompareTo(other.GetEntityId())<0?Vector2.left:Vector2.right;
                        continue;
                    }
                    float d=Mathf.Sqrt(squared);
                    force+=delta*((radius-d)/(radius*d));
                }
            }
            return Vector2.ClampMagnitude(force,.72f);
        }

        public static int CountHostiles()
        {
            int count = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null && enemies[i].IsAlive)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
