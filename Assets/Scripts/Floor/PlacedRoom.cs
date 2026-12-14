using System;
using UnityEngine;

/// <summary>
/// One copy of a <see cref="RoomStamp"/> on a floor: where it sits and how it is flipped.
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

    public int Width => stamp != null ? stamp.Width : 0;
    public int Height => stamp != null ? stamp.Height : 0;
    public RectInt Rect => new(origin.x, origin.y, Width, Height);
    public string Name => stamp != null ? stamp.name : "(missing stamp)";

    /// <summary>Floor cell for stamp cell (sx, sy).</summary>
    public Vector2Int ToFloor(int sx, int sy) => new(
        origin.x + (mirrored ? Width - 1 - sx : sx),
        origin.y + (upsideDown ? Height - 1 - sy : sy));

    public bool Contains(Vector2Int cell) => stamp != null && Rect.Contains(cell);

    /// <summary>
    /// Where one of the stamp's wall spawns lands: first wall cell and which wall. False if the stamp has no
    /// wall spawns in use or this copy does not touch the top/bottom outer wall of a floor <paramref name="floorHeight"/> tall.
    /// </summary>
    public bool TryWallSpawn(SpawnSpec spawn, int floorHeight, out Vector2Int firstCell, out WallSide side)
    {
        firstCell = default;
        side = upsideDown ? WallSide.Top : WallSide.Bottom;
        if (stamp == null || !stamp.HasWallSpawns) return false;
        bool touchesWall = upsideDown ? origin.y + Height == floorHeight - 1 : origin.y == 1;
        if (!touchesWall) return false;
        int width = Mathf.Max(1, spawn.width);
        int a = ToFloor(spawn.cell.x, 0).x, b = ToFloor(spawn.cell.x + width - 1, 0).x;
        firstCell = new Vector2Int(Mathf.Min(a, b), upsideDown ? floorHeight - 1 : 0);
        return true;
    }

    public PlacedRoom Copy() => (PlacedRoom)MemberwiseClone();
}
