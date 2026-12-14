using UnityEngine;

/// <summary>
/// Builds the static layout of one floor from a seeded random generator:
/// outer walls, entrance/stairwell, zones, spawn points and obstacles: hand-painted room stamps
/// (<see cref="RoomPlacer"/>) when the template has rooms, otherwise random interior walls, glass and desks.
/// Pure function of (config, rng), so a seed always reproduces the same floor.
/// </summary>
public static class FloorGenerator
{
    public static FloorGrid Generate(FloorSettings template, System.Random rng, bool obstacles = true)
    {
        int w = template.width, h = template.height;
        var grid = new FloorGrid(w, h);
        var reserved = new bool[w * h]; // cells obstacles may not use
        var occupied = new bool[w * h]; // cells already holding an obstacle

        // Outer walls.
        for (int x = 0; x < w; x++) { grid.Set(x, 0, CellType.Wall); grid.Set(x, h - 1, CellType.Wall); }
        for (int y = 0; y < h; y++) { grid.Set(0, y, CellType.Wall); grid.Set(w - 1, y, CellType.Wall); }

        // Entrance (left) and stairwell (right).
        grid.Entrance = new Vector2Int(1, Range(rng, 3, h - 4));
        grid.Exit = new Vector2Int(w - 2, Range(rng, 3, h - 4));

        // Pads next to entrance and exit stay clear.
        int pad = Mathf.Clamp(template.clearColumns, 2, w / 3);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (x < pad || x > w - 1 - pad) reserved[y * w + x] = true;

        AddZones(grid, pad, template.zoneCount);

        foreach (var zone in grid.Zones)
            PlaceZoneSpawns(grid, zone, template, rng, reserved);
        PlaceSideSpawns(grid, template, rng, reserved);

        if (obstacles && template.UsesRooms)
            RoomPlacer.Place(grid, template, rng, reserved, occupied);
        else if (obstacles)
        {
            PlaceInteriorWalls(grid, template, rng, reserved, occupied);
            PlaceGlass(grid, template, rng, reserved, occupied);
            foreach (var zone in grid.Zones)
                PlaceDesks(grid, zone, template, rng, reserved, occupied);
        }

        return grid;
    }

    /// <summary>Split the columns between the entrance/exit pads into vertical zones.</summary>
    public static void AddZones(FloorGrid grid, int padColumns, int zoneCount)
    {
        int w = grid.Width;
        int pad = Mathf.Clamp(padColumns, 2, w / 3);
        int first = pad, last = w - 1 - pad;
        zoneCount = Mathf.Clamp(zoneCount, 1, Mathf.Max(1, (last - first + 1) / 3));
        float zoneWidth = (last - first + 1) / (float)zoneCount;
        grid.Zones.Clear();
        for (int i = 0; i < zoneCount; i++)
        {
            grid.Zones.Add(new Zone
            {
                Index = i,
                MinX = first + Mathf.RoundToInt(i * zoneWidth),
                MaxX = first + Mathf.RoundToInt((i + 1) * zoneWidth) - 1,
            });
        }
    }

    static void PlaceZoneSpawns(FloorGrid grid, Zone zone, FloorSettings template, System.Random rng, bool[] reserved)
    {
        int w = grid.Width, h = grid.Height;

        // One spawn in the top wall and one in the bottom wall.
        for (int side = 0; side < 2; side++)
        {
            bool top = side == 0;
            var kind = template.PickWallKind(rng.NextDouble());
            int width = kind == SpawnKind.Elevator ? 2 : 1;
            int x = Range(rng, zone.MinX + 1, Mathf.Max(zone.MinX + 1, zone.MaxX - width));
            int wallY = top ? h - 1 : 0;

            var point = SpawnPoint.Create(kind, new Vector2Int(x, wallY), width, top ? WallSide.Top : WallSide.Bottom, grid);
            point.Zone = zone.Index;
            grid.SpawnPoints.Add(point);

            // Keep the mouth clear so zombies can pour in.
            for (int dy = 1; dy <= 2; dy++)
                for (int dx = -1; dx <= width; dx++)
                    Reserve(grid, reserved, x + dx, top ? wallY - dy : wallY + dy);
        }

        // Optional vent inside the zone.
        if (rng.NextDouble() < template.ventChance)
        {
            int vx = Range(rng, zone.MinX + 1, Mathf.Max(zone.MinX + 1, zone.MaxX - 1));
            int vy = Range(rng, 4, h - 5);
            var vent = SpawnPoint.Create(SpawnKind.Vent, new Vector2Int(vx, vy), 1, WallSide.Inside, grid);
            vent.Zone = zone.Index;
            grid.SpawnPoints.Add(vent);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    Reserve(grid, reserved, vx + dx, vy + dy);
        }
    }

    // Optional spawn in the left and right walls, kept a few rows away from the entrance / stairwell.
    static void PlaceSideSpawns(FloorGrid grid, FloorSettings template, System.Random rng, bool[] reserved)
    {
        if (template.sideSpawnChance <= 0f) return;
        int h = grid.Height;
        for (int side = 0; side < 2; side++)
        {
            if (rng.NextDouble() >= template.sideSpawnChance) continue;
            bool left = side == 0;
            int wallX = left ? 0 : grid.Width - 1;
            int avoid = left ? grid.Entrance.y : grid.Exit.y;
            var kind = template.PickWallKind(rng.NextDouble());
            int width = kind == SpawnKind.Elevator ? 2 : 1;

            // Rows 2..h-3 that keep the spawn at least 3 rows from the entrance/exit.
            int y = -1;
            for (int tries = 0; tries < 12 && y < 0; tries++)
            {
                int candidate = Range(rng, 2, h - 3 - width);
                if (candidate + width - 1 < avoid - 2 || candidate > avoid + 2) y = candidate;
            }
            if (y < 0) continue;

            var point = SpawnPoint.Create(kind, new Vector2Int(wallX, y), width, left ? WallSide.Left : WallSide.Right, grid);
            grid.SpawnPoints.Add(point);
            int inward = left ? 1 : -1;
            for (int dx = 1; dx <= 2; dx++)
                for (int dy = -1; dy <= width; dy++)
                    Reserve(grid, reserved, wallX + inward * dx, y + dy);
        }
    }

    // Vertical partial walls hanging from the top or bottom wall (office dividers).
    static void PlaceInteriorWalls(FloorGrid grid, FloorSettings template, System.Random rng, bool[] reserved, bool[] occupied)
    {
        int count = Range(rng, 0, template.interiorWallsMax);
        for (int i = 0; i < count; i++)
        {
            var zone = grid.Zones[rng.Next(grid.Zones.Count)];
            int x = Range(rng, zone.MinX + 1, Mathf.Max(zone.MinX + 1, zone.MaxX - 1));
            int length = Range(rng, 3, Mathf.Max(3, grid.Height / 2 - 2));
            bool fromTop = rng.NextDouble() < 0.5;
            for (int k = 0; k < length; k++)
            {
                int y = fromTop ? grid.Height - 2 - k : 1 + k;
                if (!TryOccupy(grid, reserved, occupied, x, y)) break;
                grid.Set(x, y, CellType.Wall);
            }
        }
    }

    static void PlaceGlass(FloorGrid grid, FloorSettings template, System.Random rng, bool[] reserved, bool[] occupied)
    {
        int count = Range(rng, template.glassPanelsMin, Mathf.Max(template.glassPanelsMin, template.glassPanelsMax));
        for (int i = 0; i < count; i++)
        {
            bool horizontal = rng.NextDouble() < 0.5;
            int length = Range(rng, 2, 4);
            int x = Range(rng, 1, grid.Width - 2);
            int y = Range(rng, 2, grid.Height - 3);
            for (int k = 0; k < length; k++)
            {
                int cx = horizontal ? x + k : x;
                int cy = horizontal ? y : y + k;
                if (!TryOccupy(grid, reserved, occupied, cx, cy)) break;
                grid.Set(cx, cy, CellType.Glass);
            }
        }
    }

    // Small blocks of desks (1-3 wide, 1-2 tall).
    static void PlaceDesks(FloorGrid grid, Zone zone, FloorSettings template, System.Random rng, bool[] reserved, bool[] occupied)
    {
        int clusters = Range(rng, template.deskClustersMin, Mathf.Max(template.deskClustersMin, template.deskClustersMax));
        for (int i = 0; i < clusters; i++)
        {
            int cw = Range(rng, 1, 3), ch = Range(rng, 1, 2);
            int x0 = Range(rng, zone.MinX, Mathf.Max(zone.MinX, zone.MaxX - cw + 1));
            int y0 = Range(rng, 2, Mathf.Max(2, grid.Height - 3 - ch));
            for (int dy = 0; dy < ch; dy++)
                for (int dx = 0; dx < cw; dx++)
                {
                    int x = x0 + dx, y = y0 + dy;
                    if (TryOccupy(grid, reserved, occupied, x, y))
                        grid.DeskCells.Add(new Vector2Int(x, y));
                }
        }
    }

    static bool TryOccupy(FloorGrid grid, bool[] reserved, bool[] occupied, int x, int y)
    {
        if (!grid.IsInterior(x, y)) return false;
        int i = y * grid.Width + x;
        if (reserved[i] || occupied[i]) return false;
        occupied[i] = true;
        return true;
    }

    public static void Reserve(FloorGrid grid, bool[] reserved, int x, int y)
    {
        if (grid.InGrid(x, y)) reserved[y * grid.Width + x] = true;
    }

    /// <summary>Inclusive random int in [min, max].</summary>
    public static int Range(System.Random rng, int min, int max) => max <= min ? min : rng.Next(min, max + 1);
}
