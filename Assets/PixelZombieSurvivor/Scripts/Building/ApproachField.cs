using System.Collections.Generic;
using UnityEngine;

namespace PixelZombieSurvivor.Building
{
    /// <summary>One reverse breadth-first search shared by the whole horde.</summary>
    internal sealed class ApproachField
    {
        private static readonly Vector2Int[] Offsets = {
            Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down
        };
        private readonly Dictionary<Vector2Int,int> distance = new Dictionary<Vector2Int,int>(1024);
        private readonly Queue<Vector2Int> pending = new Queue<Vector2Int>(128);
        private Vector2Int goal;
        private bool dirty = true;

        public void Invalidate() => dirty = true;

        private void Rebuild(GridManager grid, Vector2Int destination)
        {
            distance.Clear();
            goal = destination;
            dirty = false;
            if (!grid.IsInsideFullArena(goal)) return;
            distance.Add(goal,0);
            pending.Enqueue(goal);
            while (pending.Count != 0)
            {
                var cell = pending.Dequeue();
                int cost = distance[cell]+1;
                foreach (var offset in Offsets)
                {
                    var next = cell+offset;
                    if (!grid.IsInsideFullArena(next) || distance.ContainsKey(next) || grid.IsOccupied(next)) continue;
                    distance.Add(next,cost);
                    pending.Enqueue(next);
                }
            }
        }

        public bool TryStep(GridManager grid, Vector2 origin, Vector2 target, out Vector2 waypoint)
        {
            waypoint = target;
            if (grid.Occupied.Count == 0) return true;
            var destination = grid.WorldToCell(target);
            if (dirty || destination != goal) Rebuild(grid,destination);
            var cell = grid.WorldToCell(origin);
            if (!distance.TryGetValue(cell,out int cost)) return false;
            if (cost <= 1) return true;

            // Prefer a diagonal only when neither flank cuts through a wall.
            var step = Vector2Int.zero;
            foreach (var offset in Offsets)
            {
                if (!distance.TryGetValue(cell+offset,out int n) || n >= cost) continue;
                if (step == Vector2Int.zero) step = offset;
                else if (step.x*offset.x + step.y*offset.y == 0 &&
                         distance.TryGetValue(cell+step+offset,out int diagonal) && diagonal == cost-2)
                {
                    step += offset;
                    break;
                }
            }
            Vector2 center = grid.CellToWorld(cell);
            waypoint = grid.CellToWorld(cell+step);
            // Align with narrow entrances before moving past the corner.
            Vector2 lateral = origin-center;
            if (step.x == 0 && Mathf.Abs(lateral.x) > grid.CellSize*.1f &&
                grid.IsOccupied(cell+step+(lateral.x>0 ? Vector2Int.right : Vector2Int.left))) waypoint=center;
            if (step.y == 0 && Mathf.Abs(lateral.y) > grid.CellSize*.1f &&
                grid.IsOccupied(cell+step+(lateral.y>0 ? Vector2Int.up : Vector2Int.down))) waypoint=center;
            return true;
        }
    }
}
