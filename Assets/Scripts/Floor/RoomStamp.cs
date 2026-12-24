using System.Collections.Generic;
using UnityEngine;

/// <summary>Where on the floor a room stamp may be placed.</summary>
public enum RoomAnchor
{
    /// <summary>Any free spot between the entrance and exit columns.</summary>
    Anywhere,
    /// <summary>
    /// Touching the top or bottom outer wall. Paint the stamp with its bottom row against the wall;
    /// it is flipped upside down when placed at the top.
    /// </summary>
    AgainstWall,
}

/// <summary>
/// A small hand-painted piece of a floor (meeting room, desk row, server racks, closet...).
/// Templates list stamps in <see cref="FloorSettings.roomStamps"/> (with a weight per template);
/// <see cref="RoomPlacer"/> puts copies on the floor.
/// The shape reuses <see cref="FloorLayout"/>: cells (floor / wall / glass), desks, furniture and vents.
/// Its entrance, exit and zone fields are ignored. AgainstWall stamps can also hold doors, elevators and
/// windows for the outer wall (<see cref="wallSpawns"/>): spawn points come only from stamps.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Room Stamp", fileName = "RoomStamp")]
public class RoomStamp : ScriptableObject
{
    public RoomAnchor anchor = RoomAnchor.Anywhere;
    [Tooltip("May be flipped left-right when placed.")]
    public bool canMirror = true;
    [Tooltip("Anywhere stamps may be turned 90 / 180 / 270 degrees when placed (a 4x2 desk block can become 2x4). " +
             "AgainstWall stamps never turn: their wall row must face the wall.")]
    public bool canRotate = true;
    [Tooltip("Box color and label of this room in the editors (Tower Builder, Scene view).")]
    public Color editorColor = new(0.35f, 0.75f, 1f);
    [Tooltip("Painted cells. Floor cells are left as floor (corridor space inside the room).")]
    public FloorLayout shape = NewShape(6, 4);
    [Tooltip("AgainstWall only: doors, elevators and windows in the outer wall under the stamp's bottom row " +
             "(cell.x = column). Painted in the Inspector's wall row.")]
    public List<SpawnSpec> wallSpawns = new();

    public int Width => shape != null ? shape.width : 0;
    public int Height => shape != null ? shape.height : 0;
    public bool IsValid => shape != null && shape.IsValid;
    /// <summary>Wall spawns are used only when the stamp sits against a wall.</summary>
    public bool HasWallSpawns => anchor == RoomAnchor.AgainstWall && wallSpawns != null && wallSpawns.Count > 0;

    /// <summary>True if placing this stamp adds at least one spawn point (vent or wall spawn).</summary>
    public bool HasSpawns
    {
        get
        {
            if (HasWallSpawns) return true;
            if (shape?.spawns == null) return false;
            foreach (var spawn in shape.spawns)
                if (spawn.kind == SpawnKind.Vent) return true;
            return false;
        }
    }

    /// <summary>Empty shape of the given size (no outer walls, unlike <see cref="FloorLayout.Empty"/>).</summary>
    public static FloorLayout NewShape(int width, int height) => new()
    {
        width = width,
        height = height,
        cells = new CellType[width * height],
        entrance = new Vector2Int(-1, -1),
        exit = new Vector2Int(-1, -1),
    };

    /// <summary>Resize the shape, keeping the painted cells that still fit (bottom-left anchored).</summary>
    public void Resize(int width, int height)
    {
        var old = shape;
        var resized = NewShape(Mathf.Max(1, width), Mathf.Max(1, height));
        if (old != null && old.IsValid)
        {
            for (int y = 0; y < Mathf.Min(old.height, resized.height); y++)
                for (int x = 0; x < Mathf.Min(old.width, resized.width); x++)
                    resized.Set(x, y, old.Get(x, y));
            foreach (var desk in old.desks)
                if (resized.InGrid(desk.x, desk.y)) resized.desks.Add(desk);
            foreach (var piece in old.furniture)
                if (resized.Holds(piece.Rect)) resized.furniture.Add(piece);
            foreach (var spawn in old.spawns)
                if (spawn.kind == SpawnKind.Vent && resized.InGrid(spawn.cell.x, spawn.cell.y)) resized.spawns.Add(spawn);
        }
        shape = resized;
        wallSpawns?.RemoveAll(spawn => spawn.cell.x < 0 || spawn.cell.x + Mathf.Max(1, spawn.width) > resized.width);
    }
}
