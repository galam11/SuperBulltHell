using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fairness check for a generated floor: BFS (4-neighbour) from the entrance to the stairwell.
/// Walls, glass and starting desk cells block; cells close to an active spawn mouth are "danger"
/// and also block, so the safe path never runs right past a zombie source.
/// </summary>
public static class PathValidator
{
    static readonly Vector2Int[] Steps = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

    /// <summary>Mark cells within <paramref name="radius"/> of the mouths of spawn points in use.</summary>
    public static bool[] DangerMap(FloorGrid grid, float radius)
    {
        var danger = new bool[grid.Width * grid.Height];
        float r2 = radius * radius;
        foreach (var point in grid.SpawnPoints)
        {
            if (!point.InUse) continue;
            // Look a little into the room for wall spawns, centered for vents.
            Vector2 center = point.Mouth + point.Inward * 0.5f;
            int minX = Mathf.FloorToInt(center.x - radius), maxX = Mathf.FloorToInt(center.x + radius);
            int minY = Mathf.FloorToInt(center.y - radius), maxY = Mathf.FloorToInt(center.y + radius);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    if (!grid.InGrid(x, y)) continue;
                    if ((FloorGrid.Center(new Vector2Int(x, y)) - center).sqrMagnitude <= r2)
                        danger[y * grid.Width + x] = true;
                }
        }
        // The start and the goal are always allowed.
        danger[grid.Entrance.y * grid.Width + grid.Entrance.x] = false;
        danger[grid.Exit.y * grid.Width + grid.Exit.x] = false;
        return danger;
    }

    /// <summary>Cells the player can walk to from the entrance (walls, glass and <paramref name="blockers"/> are in the way; zombies are not).</summary>
    public static bool[] ReachableCells(FloorGrid grid, IEnumerable<Vector2Int> blockers)
    {
        int w = grid.Width;
        var closed = new bool[w * grid.Height];
        foreach (var cell in blockers) closed[cell.y * w + cell.x] = true;
        var reachable = new bool[w * grid.Height];
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(grid.Entrance);
        reachable[grid.Entrance.y * w + grid.Entrance.x] = true;
        while (queue.Count > 0)
        {
            var from = queue.Dequeue();
            foreach (var step in Steps)
            {
                var next = from + step;
                int i = next.y * w + next.x;
                if (!grid.InGrid(next.x, next.y) || closed[i] || reachable[i] || grid.Get(next) != CellType.Floor) continue;
                reachable[i] = true;
                queue.Enqueue(next);
            }
        }
        return reachable;
    }

    /// <summary>Shortest safe path from entrance to exit, or null if there is none.</summary>
    public static List<Vector2Int> FindSafePath(FloorGrid grid, bool[] danger)
    {
        int w = grid.Width, h = grid.Height;
        var blocked = new bool[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                blocked[y * w + x] = grid.Get(x, y) != CellType.Floor || (danger != null && danger[y * w + x]);
        foreach (var desk in grid.DeskCells)
            blocked[desk.y * w + desk.x] = true;
        foreach (var cell in grid.ObjectCells)
            if (grid.InGrid(cell.x, cell.y)) blocked[cell.y * w + cell.x] = true;

        var cameFrom = new int[w * h];
        for (int i = 0; i < cameFrom.Length; i++) cameFrom[i] = -1;

        int start = grid.Entrance.y * w + grid.Entrance.x;
        int goal = grid.Exit.y * w + grid.Exit.x;
        var queue = new Queue<int>();
        queue.Enqueue(start);
        cameFrom[start] = start;

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            if (current == goal) break;
            int cx = current % w, cy = current / w;
            foreach (var s in Steps)
            {
                int nx = cx + s.x, ny = cy + s.y;
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int ni = ny * w + nx;
                if (blocked[ni] || cameFrom[ni] != -1) continue;
                cameFrom[ni] = current;
                queue.Enqueue(ni);
            }
        }

        if (cameFrom[goal] == -1) return null;

        var path = new List<Vector2Int>();
        for (int i = goal; ; i = cameFrom[i])
        {
            path.Add(new Vector2Int(i % w, i / w));
            if (i == start) break;
        }
        path.Reverse();
        return path;
    }
}
