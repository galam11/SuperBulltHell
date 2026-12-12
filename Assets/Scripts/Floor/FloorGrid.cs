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

public enum SpawnKind { Door, Elevator, Window, Vent }

/// <summary>A place zombies pour out of. Wall spawns sit in the top/bottom wall, vents sit inside the room.</summary>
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
    /// <summary>Set by the director when a pattern is assigned here.</summary>
    public bool InUse;

    public bool IsVent => Kind == SpawnKind.Vent;
    public bool IsTop => Inward.y < -0.5f;
    public bool IsBottom => Inward.y > 0.5f;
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
    /// <summary>Cells where desks start. Used by the path validator; live desks can move afterwards.</summary>
    public readonly List<Vector2Int> DeskCells = new();
    public Vector2Int Entrance;
    public Vector2Int Exit;

    public FloorGrid(int width, int height)
    {
        Width = width;
        Height = height;
        cells = new CellType[width * height];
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

    public int ZoneOf(int x)
    {
        foreach (var zone in Zones)
            if (x >= zone.MinX && x <= zone.MaxX) return zone.Index;
        return -1;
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
