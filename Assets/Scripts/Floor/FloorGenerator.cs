using UnityEngine;

/// <summary>
/// Builds the static layout of one floor from a seeded random generator:
/// outer walls, entrance/stairwell, zones, and the template's hand-painted room stamps (<see cref="RoomPlacer"/>).
/// Nothing else is random: every interior wall, glass, desk and every spawn point (door, elevator, window, vent)
/// comes from a stamp.
/// Pure function of (config, rng), so a seed always reproduces the same floor.
/// </summary>
public static class FloorGenerator
{
    public static FloorGrid Generate(FloorSettings template, System.Random rng, bool obstacles = true, int extraSpawnRooms = 0)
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

        if (obstacles)
            RoomPlacer.Place(grid, template, rng, reserved, occupied, extraSpawnRooms);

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

    public static void Reserve(FloorGrid grid, bool[] reserved, int x, int y)
    {
        if (grid.InGrid(x, y)) reserved[y * grid.Width + x] = true;
    }

    /// <summary>Inclusive random int in [min, max].</summary>
    public static int Range(System.Random rng, int min, int max) => max <= min ? min : rng.Next(min, max + 1);
}
