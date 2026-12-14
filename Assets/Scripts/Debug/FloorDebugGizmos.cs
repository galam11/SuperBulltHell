using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Draws the PCG debug view (zones, walls, glass, desk cells, danger cells, BFS path, spawn points
/// and the director's picks) as Gizmos in the Unity Editor's Scene view.
/// Used both in Play mode (live floor) and in Edit mode (floor preview, see <see cref="FloorPreview"/>).
/// </summary>
public static class FloorDebugGizmos
{
    public static void Draw(FloorGrid grid, bool[] danger, List<Vector2Int> path, DirectorResult director)
    {
        if (grid == null) return;

        // Floor outline.
        Gizmos.color = new Color(1f, 1f, 1f, 0.5f);
        Gizmos.DrawWireCube(new Vector3(grid.Width * 0.5f, grid.Height * 0.5f), new Vector3(grid.Width, grid.Height));

        // Zones.
        Color[] zoneColors = { new(0.3f, 0.6f, 1f, 0.08f), new(1f, 0.6f, 0.2f, 0.08f) };
        foreach (var zone in grid.Zones)
        {
            float width = zone.MaxX - zone.MinX + 1;
            var center = new Vector3(zone.MinX + width * 0.5f, grid.Height * 0.5f);
            var size = new Vector3(width, grid.Height - 2f);
            Gizmos.color = zoneColors[zone.Index % 2];
            Gizmos.DrawCube(center, size);
            Gizmos.color = new Color(zoneColors[zone.Index % 2].r, zoneColors[zone.Index % 2].g, zoneColors[zone.Index % 2].b, 0.6f);
            Gizmos.DrawWireCube(center, size);
#if UNITY_EDITOR
            Handles.Label(new Vector3(zone.MinX + 0.2f, grid.Height - 1.2f), $"Zone {zone.Index}  density {zone.Density}");
#endif
        }

        // Static cells.
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                var c = (Vector3)FloorGrid.Center(new Vector2Int(x, y));
                switch (grid.Get(x, y))
                {
                    case CellType.Wall:
                        Gizmos.color = new Color(0.6f, 0.62f, 0.7f, 0.5f);
                        Gizmos.DrawCube(c, Vector3.one * 0.96f);
                        break;
                    case CellType.Glass:
                        Gizmos.color = new Color(0.55f, 0.85f, 1f, 0.5f);
                        Gizmos.DrawCube(c, Vector3.one * 0.8f);
                        break;
                }
                if (danger != null && danger[y * grid.Width + x])
                {
                    Gizmos.color = new Color(1f, 0.15f, 0.1f, 0.25f);
                    Gizmos.DrawCube(c, Vector3.one * 0.9f);
                }
            }

        Gizmos.color = new Color(0.65f, 0.42f, 0.22f, 0.8f);
        foreach (var desk in grid.DeskCells)
            Gizmos.DrawWireCube((Vector3)FloorGrid.Center(desk), Vector3.one * 0.85f);

        // Rooms: tinted box + name.
        foreach (var room in grid.Rooms)
        {
            if (room.stamp == null) continue;
            var rect = room.Rect;
            var center = new Vector3(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f);
            var color = room.stamp.editorColor;
            Gizmos.color = new Color(color.r, color.g, color.b, 0.12f);
            Gizmos.DrawCube(center, new Vector3(rect.width, rect.height));
            Gizmos.color = color;
            Gizmos.DrawWireCube(center, new Vector3(rect.width, rect.height));
#if UNITY_EDITOR
            Handles.Label(new Vector3(rect.x + 0.1f, rect.yMax - 0.1f), room.Name);
#endif
        }

        // Entrance and stairwell.
        Gizmos.color = new Color(0.3f, 0.5f, 1f);
        Gizmos.DrawCube((Vector3)FloorGrid.Center(grid.Entrance), Vector3.one * 0.7f);
        Gizmos.color = new Color(1f, 0.8f, 0.2f);
        Gizmos.DrawCube((Vector3)FloorGrid.Center(grid.Exit), Vector3.one * 0.7f);

        // Safe path.
        if (path != null)
        {
            Gizmos.color = new Color(0.3f, 1f, 0.4f);
            for (int i = 1; i < path.Count; i++)
                Gizmos.DrawLine(FloorGrid.Center(path[i - 1]), FloorGrid.Center(path[i]));
        }

        // Spawn points and what the director put on them.
        foreach (var point in grid.SpawnPoints)
        {
            Gizmos.color = point.InUse ? Color.red : new Color(1f, 1f, 1f, 0.6f);
            Gizmos.DrawWireSphere(point.Mouth, 0.35f);
            if (!point.IsVent) Gizmos.DrawLine(point.Mouth, point.Mouth + point.Inward * 0.9f);
#if UNITY_EDITOR
            string label = point.Kind.ToString();
            if (director != null)
                foreach (var pick in director.Picks)
                    if (pick.Placed && (pick.Point == point || pick.Partner == point))
                        label += $"\n{pick.Pattern.name} ({pick.Pattern.cost})";
            Handles.Label(point.Mouth + new Vector2(0.4f, point.IsTop ? -0.4f : 0.6f), label);
#endif
        }

#if UNITY_EDITOR
        if (director != null)
            Handles.Label(new Vector3(0.2f, -0.4f),
                $"Budget {director.Spent}/{director.Budget}   Density {director.DensityUsed}/{director.DensityCap}   Value {director.TotalValue:0.0}");
#endif
    }
}
