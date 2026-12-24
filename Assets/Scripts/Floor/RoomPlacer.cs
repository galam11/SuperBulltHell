using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Puts copies of a template's hand-painted <see cref="RoomStamp"/>s on a floor.
/// For each room: pick a stamp by the template's weight (another one if it does not fit; the first
/// <see cref="FloorSettings.spawnRoomsMin"/> rooms, and the tower's extra ones at the end, only from stamps with spawns), try random spots (against the
/// top/bottom wall or anywhere, optionally mirrored, Anywhere stamps also turned 90/180/270 degrees) and keep the first spot where
///   - every wall, glass, desk, furniture and vent cell lands inside the floor on a free, non-reserved cell
///     (reserved = entrance/exit columns and the space around vents),
///   - its doors / elevators / windows land in the outer wall on cells no other spawn uses, and
///   - the room keeps at least one empty cell between itself and every other room (a corridor).
/// Rooms are the only source of spawn points.
/// Pure function of (grid, template, rng), so a seed always reproduces the same floor.
/// </summary>
public static class RoomPlacer
{
    const int TriesPerStamp = 40;
    /// <summary>When a stamp finds no spot, another stamp is picked, up to this many times per room.</summary>
    const int StampsPerRoom = 3;

    /// <summary>Place the rooms. Returns how many were placed.</summary>
    /// <param name="extraSpawnRooms">Rooms with spawns on top of the template's numbers (deeper floors get more).</param>
    public static int Place(FloorGrid grid, FloorSettings template, System.Random rng, bool[] reserved, bool[] occupied,
        int extraSpawnRooms = 0)
    {
        int w = grid.Width, h = grid.Height;
        int clear = Mathf.Clamp(template.clearColumns, 2, w / 3);
        int firstColumn = clear, lastColumn = w - 1 - clear;
        var roomCells = new bool[w * h]; // every cell covered by an already placed room
        // The template's own rooms first, so a deep floor full of extra spawns still looks like its area.
        int ownRooms = FloorGenerator.Range(rng, template.roomsMin, Mathf.Max(template.roomsMin, template.roomsMax));
        int roomCount = ownRooms + extraSpawnRooms;
        int placed = 0;

        for (int i = 0; i < roomCount; i++)
        {
            for (int pick = 0; pick < StampsPerRoom; pick++)
            {
                var stamp = PickStamp(template.roomStamps, rng, mustHaveSpawns: i < template.spawnRoomsMin || i >= ownRooms);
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
        bool turns = stamp.canRotate && stamp.anchor == RoomAnchor.Anywhere;

        for (int attempt = 0; attempt < TriesPerStamp; attempt++)
        {
            var placement = new PlacedRoom
            {
                stamp = stamp,
                mirrored = stamp.canMirror && rng.NextDouble() < 0.5,
                quarterTurns = turns ? rng.Next(4) : 0,
            };
            int maxX = lastColumn - placement.Width + 1, maxY = h - 1 - placement.Height;
            if (maxX < firstColumn || maxY < 1) continue; // too big this way round
            int x = FloorGenerator.Range(rng, firstColumn, maxX), y;
            if (stamp.anchor == RoomAnchor.AgainstWall)
            {
                placement.upsideDown = rng.NextDouble() < 0.5;
                y = placement.upsideDown ? maxY : 1;
            }
            else y = FloorGenerator.Range(rng, 1, maxY);
            placement.origin = new Vector2Int(x, y);

            if (!Fits(grid, placement, reserved, occupied, roomCells)) continue;
            Stamp(grid, placement, reserved, occupied, roomCells);
            return true;
        }
        return false;
    }

    static bool Fits(FloorGrid grid, PlacedRoom placement, bool[] reserved, bool[] occupied, bool[] roomCells)
    {
        var shape = placement.stamp.shape;
        int w = grid.Width;

        // Corridor: the room plus a 1-cell ring around it must not touch another room.
        for (int y = placement.origin.y - 1; y <= placement.origin.y + placement.Height; y++)
            for (int x = placement.origin.x - 1; x <= placement.origin.x + placement.Width; x++)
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

        // Wall spawns need free outer-wall cells (not a corner, no other spawn).
        if (placement.stamp.HasWallSpawns)
            foreach (var spawn in placement.stamp.wallSpawns)
            {
                if (!placement.TryWallSpawn(spawn, grid.Height, out var first, out var side)) return false;
                for (int k = 0; k < Mathf.Max(1, spawn.width); k++)
                {
                    int x = first.x + k;
                    if (x < 1 || x > grid.Width - 2 || WallCellTaken(grid, x, side)) return false;
                }
            }
        return true;
    }

    static bool WallCellTaken(FloorGrid grid, int x, WallSide side)
    {
        foreach (var point in grid.SpawnPoints)
            if (point.Side == side && x >= point.Cell.x && x < point.Cell.x + point.Width) return true;
        return false;
    }

    static void Stamp(FloorGrid grid, PlacedRoom placement, bool[] reserved, bool[] occupied, bool[] roomCells)
    {
        var shape = placement.stamp.shape;
        int w = grid.Width;
        grid.Rooms.Add(placement);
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

        foreach (var piece in shape.furniture)
        {
            if (piece.prefab == null) continue;
            var placed = placement.ToFloor(piece);
            if (!piece.IsFlat)
                foreach (var cell in placed.Rect.allPositionsWithin) occupied[cell.y * w + cell.x] = true;
            grid.AddFurniture(placed);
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

        if (placement.stamp.HasWallSpawns)
            foreach (var spawn in placement.stamp.wallSpawns)
                if (placement.TryWallSpawn(spawn, grid.Height, out var first, out var side))
                    grid.SpawnPoints.Add(SpawnPoint.Create(spawn.kind, first, Mathf.Max(1, spawn.width), side, grid));
    }

    /// <summary>Wall, glass, desk, furniture or vent: cells that need a free spot on the floor.</summary>
    public static bool IsSolid(FloorLayout shape, int x, int y)
    {
        if (shape.Get(x, y) != CellType.Floor) return true;
        var cell = new Vector2Int(x, y);
        if (shape.desks.Contains(cell) || shape.FurnitureAt(cell) >= 0) return true;
        foreach (var spawn in shape.spawns)
            if (spawn.kind == SpawnKind.Vent && spawn.cell == cell) return true;
        return false;
    }

    /// <summary>
    /// Pick by the template's weights; with <paramref name="mustHaveSpawns"/> only stamps with spawns
    /// (falls back to any).
    /// </summary>
    static RoomStamp PickStamp(List<WeightedRoomStamp> choices, System.Random rng, bool mustHaveSpawns)
    {
        if (choices == null) return null;
        bool Usable(WeightedRoomStamp choice) => choice != null && choice.IsUsable && (!mustHaveSpawns || choice.stamp.HasSpawns);
        float total = 0f;
        foreach (var choice in choices)
            if (Usable(choice)) total += choice.weight;
        if (total <= 0f) return mustHaveSpawns ? PickStamp(choices, rng, false) : null;
        float roll = (float)rng.NextDouble() * total;
        foreach (var choice in choices)
        {
            if (!Usable(choice)) continue;
            roll -= choice.weight;
            if (roll < 0f) return choice.stamp;
        }
        return null;
    }
}
