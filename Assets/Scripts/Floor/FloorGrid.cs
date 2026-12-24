using System.Collections.Generic;
using UnityEngine;

/// <summary>Static cell types. Desks are not cells: they are movable objects (see <see cref="Desk"/>).</summary>
public enum CellType : byte
{
    Floor,
    /// <summary>Blocks the player and destroys zombies.</summary>
    Wall,
    /// <summary>Blocks the player, zombies pass through.</summary>
    Glass,
}

/// <summary>What a spawn point looks like and where it may sit (doors, elevators, windows in walls; vents inside).</summary>
public enum SpawnKind { Door, Elevator, Window, Vent }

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

/// <summary>A vertical strip of the floor. The director's density cap is applied per zone.</summary>
public class Zone
{
    public int Index;
    /// <summary>Inclusive cell column range.</summary>
    public int MinX, MaxX;
    public int Density;
}

/// <summary>
/// Pure data for one generated floor. One cell = one world unit, the floor spans (0,0)..(Width,Height).
/// </summary>
public class FloorGrid
{
    public readonly int Width;
    public readonly int Height;
    readonly CellType[] cells;

    public readonly List<SpawnPoint> SpawnPoints = new();
    public readonly List<Zone> Zones = new();
    /// <summary>
    /// Cells where movable objects start: desks, and every cell under a piece of <see cref="Furniture"/>.
    /// Used by the path validator; live desks can move afterwards.
    /// </summary>
    public readonly List<Vector2Int> DeskCells = new();
    /// <summary>Cells where nothing random may be put, because something special stands there.</summary>
    public readonly List<Vector2Int> KeepClear = new();
    /// <summary>Cells closed by things placed by hand (<see cref="FloorObjects"/>). They stand there only once the floor starts.</summary>
    public readonly List<Vector2Int> ObjectCells = new();
    /// <summary>Pieces of furniture (any size). Add with <see cref="AddFurniture"/>.</summary>
    public readonly List<PlacedFurniture> Furniture = new();
    /// <summary>Room stamps placed on this floor (for editor labels; the cells are already written).</summary>
    public readonly List<PlacedRoom> Rooms = new();
    /// <summary>What each cell's floor looks like, null = like the rest. Empty when no cell differs.</summary>
    FloorSurface[] surfaces;
    public Vector2Int Entrance;
    public Vector2Int Exit;

    public FloorGrid(int width, int height)
    {
        Width = width;
        Height = height;
        cells = new CellType[width * height];
    }

    /// <summary>Add a piece and block the cells under it (a flat piece blocks nothing).</summary>
    public void AddFurniture(PlacedFurniture piece)
    {
        if (piece.prefab == null) return;
        Furniture.Add(piece);
        if (piece.IsFlat) return;
        foreach (var cell in piece.Rect.allPositionsWithin) DeskCells.Add(cell);
    }

    /// <summary>Is this desk cell part of a piece of furniture, not a plain desk?</summary>
    public bool IsFurniture(Vector2Int cell)
    {
        foreach (var piece in Furniture)
            if (piece.Covers(cell) && !piece.IsFlat) return true;
        return false;
    }

    public FloorSurface SurfaceAt(Vector2Int cell) => surfaces != null && InGrid(cell.x, cell.y) ? surfaces[cell.y * Width + cell.x] : null;

    public void SetSurface(Vector2Int cell, FloorSurface surface)
    {
        if (!InGrid(cell.x, cell.y)) return;
        surfaces ??= new FloorSurface[Width * Height];
        surfaces[cell.y * Width + cell.x] = surface;
    }

    public Rect Bounds => new(0f, 0f, Width, Height);

    public bool InGrid(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    /// <summary>Inside the outer walls.</summary>
    public bool IsInterior(int x, int y) => x >= 1 && y >= 1 && x < Width - 1 && y < Height - 1;

    /// <summary>Out-of-grid cells read as Wall.</summary>
    public CellType Get(int x, int y) => InGrid(x, y) ? cells[y * Width + x] : CellType.Wall;
    public CellType Get(Vector2Int c) => Get(c.x, c.y);

    public void Set(int x, int y, CellType type)
    {
        if (InGrid(x, y)) cells[y * Width + x] = type;
    }

    public static Vector2Int CellOf(Vector2 world) =>
        new(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

    public static Vector2 Center(Vector2Int cell) => new(cell.x + 0.5f, cell.y + 0.5f);

    /// <summary>Zone holding column <paramref name="x"/>, or the closest one for pad columns. -1 if there are no zones.</summary>
    public int NearestZone(int x)
    {
        int best = -1, bestDistance = int.MaxValue;
        foreach (var zone in Zones)
        {
            int distance = x < zone.MinX ? zone.MinX - x : x > zone.MaxX ? x - zone.MaxX : 0;
            if (distance < bestDistance) { bestDistance = distance; best = zone.Index; }
        }
        return best;
    }

    /// <summary>True if any static cell under the rect blocks the player (wall or glass) or is outside the interior.</summary>
    public bool RectBlocked(Rect rect)
    {
        int minX = Mathf.FloorToInt(rect.xMin), maxX = Mathf.FloorToInt(rect.xMax - 1e-4f);
        int minY = Mathf.FloorToInt(rect.yMin), maxY = Mathf.FloorToInt(rect.yMax - 1e-4f);
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
                if (!IsInterior(x, y) || Get(x, y) != CellType.Floor) return true;
        return false;
    }
}
