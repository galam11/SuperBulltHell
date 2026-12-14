using UnityEngine;

/// <summary>
/// Puts copies of a template's hand-painted <see cref="RoomStamp"/>s on a floor.
/// For each room: pick a stamp by weight (another one if it does not fit), try random spots (against the top/bottom wall or anywhere,
/// optionally mirrored) and keep the first spot where
///   - every wall, glass, desk and vent cell lands inside the floor on a free, non-reserved cell
///     (reserved = entrance/exit columns and the space in front of spawns), and
///   - the room keeps at least one empty cell between itself and every other room (a corridor).
/// Pure function of (grid, template, rng), so a seed always reproduces the same floor.
/// </summary>
public static class RoomPlacer
{
    const int TriesPerStamp = 40;
    /// <summary>When a stamp finds no spot, another stamp is picked, up to this many times per room.</summary>
    const int StampsPerRoom = 3;

    /// <summary>Place the rooms. Returns how many were placed.</summary>
    public static int Place(FloorGrid grid, FloorSettings template, System.Random rng, bool[] reserved, bool[] occupied)
    {
        int w = grid.Width, h = grid.Height;
        int clear = Mathf.Clamp(template.clearColumns, 2, w / 3);
        int firstColumn = clear, lastColumn = w - 1 - clear;
        var roomCells = new bool[w * h]; // every cell covered by an already placed room
        int roomCount = FloorGenerator.Range(rng, template.roomsMin, Mathf.Max(template.roomsMin, template.roomsMax));
        int placed = 0;

        for (int i = 0; i < roomCount; i++)
        {
            for (int pick = 0; pick < StampsPerRoom; pick++)
            {
                var stamp = PickStamp(template.rooms, rng);
                if (stamp == null) return placed;
                if (TryPlace(grid, stamp, rng, firstColumn, lastColumn, reserved, occupied, roomCells))
                {
                    placed++;
                    break;
                }
            }
        }
        return placed;
    }

    static bool TryPlace(FloorGrid grid, RoomStamp stamp, System.Random rng, int firstColumn, int lastColumn,
        bool[] reserved, bool[] occupied, bool[] roomCells)
    {
        int h = grid.Height;
        int maxX = lastColumn - stamp.Width + 1, maxY = h - 1 - stamp.Height;
        if (maxX < firstColumn || maxY < 1) return false; // stamp is bigger than the floor

        for (int attempt = 0; attempt < TriesPerStamp; attempt++)
        {
            var placement = new Placement
            {
                Stamp = stamp,
                X = FloorGenerator.Range(rng, firstColumn, maxX),
                Mirrored = stamp.canMirror && rng.NextDouble() < 0.5,
            };
            if (stamp.anchor == RoomAnchor.AgainstWall)
            {
                placement.UpsideDown = rng.NextDouble() < 0.5;
                placement.Y = placement.UpsideDown ? maxY : 1;
            }
            else placement.Y = FloorGenerator.Range(rng, 1, maxY);

            if (!Fits(grid, placement, reserved, occupied, roomCells)) continue;
            Stamp(grid, placement, reserved, occupied, roomCells);
            return true;
        }
        return false;
    }

    /// <summary>One candidate spot for a stamp: bottom-left cell on the floor and its flips.</summary>
    struct Placement
    {
        public RoomStamp Stamp;
        public int X, Y;
        /// <summary>Flipped left-right.</summary>
        public bool Mirrored;
        /// <summary>Flipped top-bottom (an AgainstWall stamp placed at the top wall).</summary>
        public bool UpsideDown;

        /// <summary>Floor cell for stamp cell (sx, sy).</summary>
        public Vector2Int ToFloor(int sx, int sy) => new(
            X + (Mirrored ? Stamp.Width - 1 - sx : sx),
            Y + (UpsideDown ? Stamp.Height - 1 - sy : sy));
    }

    static bool Fits(FloorGrid grid, Placement placement, bool[] reserved, bool[] occupied, bool[] roomCells)
    {
        var shape = placement.Stamp.shape;
        int w = grid.Width;

        // Corridor: the room plus a 1-cell ring around it must not touch another room.
        for (int y = placement.Y - 1; y <= placement.Y + shape.height; y++)
            for (int x = placement.X - 1; x <= placement.X + shape.width; x++)
                if (grid.InGrid(x, y) && roomCells[y * w + x]) return false;

        // Solid cells (wall, glass, desk, vent) need a free interior cell.
        for (int sy = 0; sy < shape.height; sy++)
            for (int sx = 0; sx < shape.width; sx++)
            {
                if (!IsSolid(shape, sx, sy)) continue;
                var cell = placement.ToFloor(sx, sy);
                if (!grid.IsInterior(cell.x, cell.y)) return false;
                int i = cell.y * w + cell.x;
                if (reserved[i] || occupied[i]) return false;
            }
        return true;
    }

    static void Stamp(FloorGrid grid, Placement placement, bool[] reserved, bool[] occupied, bool[] roomCells)
    {
        var shape = placement.Stamp.shape;
        int w = grid.Width;
        for (int sy = 0; sy < shape.height; sy++)
            for (int sx = 0; sx < shape.width; sx++)
            {
                var cell = placement.ToFloor(sx, sy);
                int i = cell.y * w + cell.x;
                roomCells[i] = true;
                var type = shape.Get(sx, sy);
                if (type == CellType.Floor) continue;
                grid.Set(cell.x, cell.y, type);
                occupied[i] = true;
            }

        foreach (var desk in shape.desks)
        {
            var cell = placement.ToFloor(desk.x, desk.y);
            occupied[cell.y * w + cell.x] = true;
            grid.DeskCells.Add(cell);
        }

        foreach (var spawn in shape.spawns)
        {
            if (spawn.kind != SpawnKind.Vent) continue;
            var cell = placement.ToFloor(spawn.cell.x, spawn.cell.y);
            grid.SpawnPoints.Add(SpawnPoint.Create(SpawnKind.Vent, cell, 1, WallSide.Inside, grid));
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    FloorGenerator.Reserve(grid, reserved, cell.x + dx, cell.y + dy);
        }
    }

    /// <summary>Wall, glass, desk or vent: cells that need a free spot on the floor.</summary>
    static bool IsSolid(FloorLayout shape, int x, int y)
    {
        if (shape.Get(x, y) != CellType.Floor) return true;
        var cell = new Vector2Int(x, y);
        if (shape.desks.Contains(cell)) return true;
        foreach (var spawn in shape.spawns)
            if (spawn.kind == SpawnKind.Vent && spawn.cell == cell) return true;
        return false;
    }

    static RoomStamp PickStamp(RoomStamp[] stamps, System.Random rng)
    {
        float total = 0f;
        foreach (var stamp in stamps)
            if (stamp != null && stamp.IsValid) total += stamp.weight;
        if (total <= 0f) return null;
        float roll = (float)rng.NextDouble() * total;
        foreach (var stamp in stamps)
        {
            if (stamp == null || !stamp.IsValid) continue;
            roll -= stamp.weight;
            if (roll < 0f) return stamp;
        }
        return null;
    }
}
