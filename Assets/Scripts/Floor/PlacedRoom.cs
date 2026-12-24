using System;
using UnityEngine;

/// <summary>
/// One copy of a <see cref="RoomStamp"/> on a floor: where it sits and how it is flipped and turned.
/// Kept on <see cref="FloorGrid.Rooms"/> and <see cref="FloorLayout.rooms"/> so editors can show
/// a labelled box per room and remove hand-placed rooms again.
/// </summary>
[Serializable]
public class PlacedRoom
{
    public RoomStamp stamp;
    [Tooltip("Floor cell of the stamp's bottom-left corner.")]
    public Vector2Int origin;
    [Tooltip("Flipped left-right.")]
    public bool mirrored;
    [Tooltip("Flipped top-bottom.")]
    public bool upsideDown;
    [Tooltip("Turns of 90 degrees counter-clockwise, applied after the flips (0-3).")]
    [Range(0, 3)] public int quarterTurns;

    bool Sideways => (quarterTurns & 1) == 1;
    /// <summary>Size on the floor (width and height swap when turned 90 or 270 degrees).</summary>
    public int Width => stamp == null ? 0 : Sideways ? stamp.Height : stamp.Width;
    public int Height => stamp == null ? 0 : Sideways ? stamp.Width : stamp.Height;
    public RectInt Rect => new(origin.x, origin.y, Width, Height);
    public string Name => stamp != null ? stamp.name : "(missing stamp)";

    /// <summary>Floor cell for stamp cell (sx, sy): flips first, then the turns, then the origin.</summary>
    public Vector2Int ToFloor(int sx, int sy)
    {
        int w = stamp.Width, h = stamp.Height;
        int u = mirrored ? w - 1 - sx : sx;
        int v = upsideDown ? h - 1 - sy : sy;
        var local = (quarterTurns & 3) switch
        {
            1 => new Vector2Int(h - 1 - v, u),
            2 => new Vector2Int(w - 1 - u, h - 1 - v),
            3 => new Vector2Int(v, w - 1 - u),
            _ => new Vector2Int(u, v),
        };
        return origin + local;
    }

    /// <summary>The stamp's piece of furniture as it stands on the floor: flipped and turned with the room.</summary>
    public PlacedFurniture ToFloor(PlacedFurniture piece)
    {
        var rect = piece.Rect;
        Vector2Int a = ToFloor(rect.xMin, rect.yMin), b = ToFloor(rect.xMax - 1, rect.yMax - 1);
        int turns = piece.quarterTurns;
        // Flipping a turned piece = flipping it first and turning it the other way; top-bottom = left-right + half a turn.
        if (mirrored) turns = -turns;
        if (upsideDown) turns = 2 - turns;
        return new PlacedFurniture
        {
            prefab = piece.prefab,
            cell = Vector2Int.Min(a, b),
            quarterTurns = (turns + quarterTurns) & 3,
            mirrored = piece.mirrored ^ mirrored ^ upsideDown,
        };
    }

    /// <summary>
    /// Where one of the stamp's wall spawns lands: first wall cell and which wall. False if the stamp has no
    /// wall spawns in use or this copy does not touch the top/bottom outer wall of a floor <paramref name="floorHeight"/> tall.
    /// </summary>
    public bool TryWallSpawn(SpawnSpec spawn, int floorHeight, out Vector2Int firstCell, out WallSide side)
    {
        firstCell = default;
        side = upsideDown ? WallSide.Top : WallSide.Bottom;
        if (stamp == null || !stamp.HasWallSpawns || (quarterTurns & 3) != 0) return false; // wall side must face down/up
        bool touchesWall = upsideDown ? origin.y + Height == floorHeight - 1 : origin.y == 1;
        if (!touchesWall) return false;
        int width = Mathf.Max(1, spawn.width);
        int a = ToFloor(spawn.cell.x, 0).x, b = ToFloor(spawn.cell.x + width - 1, 0).x;
        firstCell = new Vector2Int(Mathf.Min(a, b), upsideDown ? floorHeight - 1 : 0);
        return true;
    }

    public PlacedRoom Copy() => (PlacedRoom)MemberwiseClone();
}
