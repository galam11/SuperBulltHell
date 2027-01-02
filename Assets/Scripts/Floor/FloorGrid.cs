using System.Collections.Generic;
using UnityEngine;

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
