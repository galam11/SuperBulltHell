using UnityEngine;

/// <summary>What a spawn point looks like and where it may sit (doors, elevators, windows in walls; vents inside).</summary>
public enum SpawnKind { Door, Elevator, Window, Vent }

/// <summary>Which wall a spawn point sits in (or Inside for vents).</summary>
public enum WallSide { Top, Bottom, Left, Right, Inside }

/// <summary>A place zombies pour out of. Wall spawns sit in an outer wall (top, bottom or side), vents sit inside the room.</summary>
public class SpawnPoint
{
    public SpawnKind Kind;
    /// <summary>First cell of the spawn (wall cell, or the floor cell for vents).</summary>
    public Vector2Int Cell;
    /// <summary>Width in cells (elevators are 2 wide).</summary>
    public int Width = 1;
    /// <summary>World point where zombies enter the room (inner face of the wall, or vent center).</summary>
    public Vector2 Mouth;
    /// <summary>Unit direction into the room. Zero for vents.</summary>
    public Vector2 Inward;
    public int Zone;
    /// <summary>Which wall the spawn sits in (Inside for vents).</summary>
    public WallSide Side;
    /// <summary>Set by the director when a pattern is assigned here.</summary>
    public bool InUse;

    public bool IsVent => Kind == SpawnKind.Vent;
    public bool IsTop => Side == WallSide.Top;
    public bool IsBottom => Side == WallSide.Bottom;
    /// <summary>In the left or right wall (Inward is horizontal).</summary>
    public bool IsSide => Side is WallSide.Left or WallSide.Right;

    /// <summary>
    /// Build a spawn point and derive its mouth and inward direction from the wall it sits in.
    /// Zones must already exist on the grid (the spawn joins the nearest zone).
    /// </summary>
    public static SpawnPoint Create(SpawnKind kind, Vector2Int cell, int width, WallSide side, FloorGrid grid)
    {
        if (kind == SpawnKind.Vent) side = WallSide.Inside;
        width = Mathf.Max(1, width);
        var point = new SpawnPoint { Kind = kind, Cell = cell, Width = width, Side = side };
        switch (side)
        {
            case WallSide.Top:
                point.Inward = Vector2.down;
                point.Mouth = new Vector2(cell.x + width * 0.5f, cell.y);
                break;
            case WallSide.Bottom:
                point.Inward = Vector2.up;
                point.Mouth = new Vector2(cell.x + width * 0.5f, cell.y + 1);
                break;
            case WallSide.Left:
                point.Inward = Vector2.right;
                point.Mouth = new Vector2(cell.x + 1, cell.y + width * 0.5f);
                break;
            case WallSide.Right:
                point.Inward = Vector2.left;
                point.Mouth = new Vector2(cell.x, cell.y + width * 0.5f);
                break;
            default:
                point.Inward = Vector2.zero;
                point.Mouth = FloorGrid.Center(cell);
                break;
        }
        point.Zone = grid.NearestZone(cell.x);
        return point;
    }
}
