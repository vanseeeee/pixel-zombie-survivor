using PixelZombieSurvivor.Building;
using UnityEngine;

namespace PixelZombieSurvivor.Waves
{
    internal static class SpawnSearch
    {
        internal static bool FindSpace(Vector3 requested, float radius, out Vector3 position)
        {
            var grid = GridManager.Instance;
            position = requested;
            if (grid == null) return true;
            for (int i = 0; i < 160; i++)
            {
                float angle = i * 2.399963f;
                Vector3 delta = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Sqrt(i);
                position = grid.ClampToArena(requested + delta, radius);
                bool clear = true;
                foreach (var entry in grid.Occupied)
                {
                    if (entry.Value == null) continue;
                    Vector3 d = position - grid.CellToWorld(entry.Key);
                    float limit = grid.CellSize * .5f + radius;
                    if (Mathf.Abs(d.x) < limit && Mathf.Abs(d.y) < limit)
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear) return true;
            }
            return false;
        }
    }
}
