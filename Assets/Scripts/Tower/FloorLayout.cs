using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Which wall a spawn point sits in (or Inside for vents).</summary>
public enum WallSide { Top, Bottom, Left, Right, Inside }

/// <summary>A spawn point on a fixed floor and the horde pattern it fires .</summary>
[Serializable]
public class SpawnSpec
{
    public SpawnKind kind = SpawnKind.Door;
    [Tooltip("First cell: the wall cell for wall spawns, the floor cell for vents.")]
    public Vector2Int cell;
    [Min(1)] public int width = 1;
    public WallSide side = WallSide.Top;
    [Tooltip("Horde pattern that comes out here. Empty = this spawn stays idle.")]
    public PatternDefinition hordePattern;
    [Tooltip("Floors made before patterns were assets stored a name; used only while Horde Pattern is empty.")]
    [FormerlySerializedAs("pattern")]
    [HideInInspector] public string oldPatternName = "";
    [Tooltip("Index of the second spawn for two-point patterns (Crossfire). -1 = none.")]
    [FormerlySerializedAs("partner")]
    public int partnerIndex = -1;
    [Tooltip("Game seconds before the first zombie. Negative = random (HordeSettings.startDelay).")]
    public float startDelay = -1f;

    public bool HasPattern => !string.IsNullOrEmpty(PatternName);
    public string PatternName => hordePattern != null ? hordePattern.name : oldPatternName;

    /// <summary>The pattern to play, looking up an old name in the director's list. Null = idle.</summary>
    public PatternDefinition FindPattern(TowerRules rules) =>
        hordePattern != null ? hordePattern : rules.Find(oldPatternName);

    public void SetPattern(PatternDefinition pattern)
    {
        hordePattern = pattern;
        oldPatternName = "";
    }
}

/// <summary>
/// A whole floor as plain serializable data: cells, desks, entrance/exit, spawns and their patterns, and the rooms on it.
/// Hand-made special floors store one of these; <see cref="ToGrid"/> turns it back into a <see cref="FloorGrid"/>.
/// </summary>
[Serializable]
public class FloorLayout
{
    public int width;
    public int height;
    [Tooltip("Zones split the columns between the pads; WallGap rows and the density cap use them.")]
    [Min(1)] public int zoneCount = 3;
    [FormerlySerializedAs("padColumns")]
    [Min(2)] public int clearColumns = 4;
    public CellType[] cells = Array.Empty<CellType>();
    public List<Vector2Int> desks = new();
    [Tooltip("Pieces of any size: cars, tables, treadmills.")]
    public List<PlacedFurniture> furniture = new();
    public Vector2Int entrance;
    public Vector2Int exit;
    public List<SpawnSpec> spawns = new();
    [Tooltip("Room stamps on this floor (placed by the generator or by hand). Their cells are already in cells/desks/spawns.")]
    public List<PlacedRoom> rooms = new();

    [Tooltip("The different floors (textures) painted on this map.")]
    public List<FloorSurface> surfaces = new();
    [Tooltip("For each cell: 0 = the floor's own look, else the number of its surface, counted from 1. Empty = no cell differs.")]
    public int[] surfaceOfCell = Array.Empty<int>();

    public bool IsValid => width > 0 && height > 0 && cells != null && cells.Length == width * height;

    public bool InGrid(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;
    public bool IsBorder(int x, int y) => x == 0 || y == 0 || x == width - 1 || y == height - 1;

    public CellType Get(int x, int y) => InGrid(x, y) ? cells[y * width + x] : CellType.Wall;

    public void Set(int x, int y, CellType type)
    {
        if (InGrid(x, y)) cells[y * width + x] = type;
    }

    /// <summary>Empty room with outer walls, entrance left and exit right.</summary>
    public static FloorLayout Empty(int width, int height, int zoneCount, int clearColumns)
    {
        var layout = new FloorLayout
        {
            width = width,
            height = height,
            zoneCount = zoneCount,
            clearColumns = clearColumns,
            cells = new CellType[width * height],
            entrance = new Vector2Int(1, height / 2),
            exit = new Vector2Int(width - 2, height / 2),
        };
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (layout.IsBorder(x, y)) layout.Set(x, y, CellType.Wall);
        return layout;
    }

    /// <summary>Bake a generated floor (layout + the director's placed picks) into fixed data.</summary>
    public static FloorLayout FromGenerated(GeneratedFloor floor, FloorSettings template)
    {
        var grid = floor.Grid;
        var layout = new FloorLayout
        {
            width = grid.Width,
            height = grid.Height,
            zoneCount = template != null ? template.zoneCount : grid.Zones.Count,
            clearColumns = template != null ? template.clearColumns : 4,
            cells = new CellType[grid.Width * grid.Height],
            desks = grid.DeskCells.FindAll(cell => !grid.IsFurniture(cell)),
            entrance = grid.Entrance,
            exit = grid.Exit,
        };
        foreach (var piece in grid.Furniture) layout.furniture.Add(piece.Copy());
        foreach (var room in grid.Rooms) layout.rooms.Add(room.Copy());
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
                if (grid.SurfaceAt(new Vector2Int(x, y)) is { } surface) layout.PaintSurface(new[] { new Vector2Int(x, y) }, surface);
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
                layout.Set(x, y, grid.Get(x, y));

        var index = new Dictionary<SpawnPoint, int>();
        foreach (var point in grid.SpawnPoints)
        {
            index[point] = layout.spawns.Count;
            layout.spawns.Add(new SpawnSpec
            {
                kind = point.Kind,
                cell = point.Cell,
                width = point.Width,
                side = point.Side,
            });
        }

        if (floor.Director != null)
            foreach (var pick in floor.Director.Picks)
            {
                if (!pick.Placed || pick.Point == null) continue;
                var spec = layout.spawns[index[pick.Point]];
                spec.SetPattern(pick.Pattern);
                if (pick.Partner != null) spec.partnerIndex = index[pick.Partner];
            }
        return layout;
    }

    /// <summary>Build the runtime grid (cells, zones, spawn points). Patterns are resolved by the pipeline.</summary>
    public FloorGrid ToGrid()
    {
        var grid = new FloorGrid(width, height);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                grid.Set(x, y, Get(x, y));
                if (SurfaceAt(new Vector2Int(x, y)) is { } surface) grid.SetSurface(new Vector2Int(x, y), surface);
            }
        grid.Entrance = entrance;
        grid.Exit = exit;
        grid.DeskCells.AddRange(desks);
        foreach (var piece in furniture) grid.AddFurniture(piece.Copy());
        if (rooms != null)
            foreach (var room in rooms) grid.Rooms.Add(room.Copy());
        FloorGenerator.AddZones(grid, clearColumns, zoneCount);

        foreach (var spec in spawns)
            grid.SpawnPoints.Add(SpawnPoint.Create(spec.kind, spec.cell, spec.width, spec.side, grid));
        return grid;
    }

    // ---------- Surfaces ----------

    /// <summary>The texture painted on a cell, or null.</summary>
    public FloorSurface SurfaceAt(Vector2Int cell)
    {
        if (surfaceOfCell == null || surfaceOfCell.Length != width * height || !InGrid(cell.x, cell.y)) return null;
        int index = surfaceOfCell[cell.y * width + cell.x] - 1;
        return index >= 0 && index < surfaces.Count ? surfaces[index] : null;
    }

    /// <summary>Paint cells with a texture, null = back to the floor's own look. Textures no cell uses any more are forgotten.</summary>
    public void PaintSurface(IEnumerable<Vector2Int> cells, FloorSurface surface)
    {
        if (surfaceOfCell == null || surfaceOfCell.Length != width * height) surfaceOfCell = new int[width * height];
        int number = 0;
        if (surface != null)
        {
            number = surfaces.FindIndex(surface.SameAs) + 1;
            if (number == 0)
            {
                surfaces.Add(surface.Copy());
                number = surfaces.Count;
            }
        }
        foreach (var cell in cells)
            if (InGrid(cell.x, cell.y)) surfaceOfCell[cell.y * width + cell.x] = number;

        for (int i = surfaces.Count; i >= 1; i--)
        {
            if (Array.IndexOf(surfaceOfCell, i) >= 0) continue;
            surfaces.RemoveAt(i - 1);
            for (int c = 0; c < surfaceOfCell.Length; c++)
                if (surfaceOfCell[c] > i) surfaceOfCell[c]--;
        }
    }

    /// <summary>
    /// The room around a cell: all cells of the room stamp there, else every floor cell reached without passing a wall, glass or a stamp.
    /// </summary>
    public List<Vector2Int> RoomCells(Vector2Int cell)
    {
        var found = new List<Vector2Int>();
        for (int i = rooms.Count - 1; i >= 0; i--)
        {
            if (!rooms[i].Rect.Contains(cell)) continue;
            foreach (var inside in rooms[i].Rect.allPositionsWithin) found.Add(inside);
            return found;
        }
        if (Get(cell.x, cell.y) != CellType.Floor) return found;
        var seen = new HashSet<Vector2Int> { cell };
        found.Add(cell);
        for (int i = 0; i < found.Count; i++)
            foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var next = found[i] + step;
                if (Get(next.x, next.y) != CellType.Floor || rooms.Exists(room => room.Rect.Contains(next)) || !seen.Add(next)) continue;
                found.Add(next);
            }
        return found;
    }

    /// <summary>Deep copy (for copy/paste and "regenerate" previews).</summary>
    public FloorLayout Clone() => JsonUtility.FromJson<FloorLayout>(JsonUtility.ToJson(this));

    public bool Holds(RectInt rect) => rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= width && rect.yMax <= height;

    /// <summary>Index of the piece of furniture that blocks <paramref name="cell"/> (or, with <paramref name="flat"/>, lies flat on it), or -1.</summary>
    public int FurnitureAt(Vector2Int cell, bool flat = false)
    {
        for (int i = 0; i < furniture.Count; i++)
            if (furniture[i].Covers(cell) && furniture[i].IsFlat == flat) return i;
        return -1;
    }

    /// <summary>Can this piece stand here? Not on outer walls (<paramref name="hasBorder"/>: a floor, not a stamp), the entrance or the exit.</summary>
    public bool CanAdd(PlacedFurniture piece, bool hasBorder)
    {
        var rect = piece.Rect;
        if (piece.prefab == null || !Holds(rect)) return false;
        foreach (var cell in rect.allPositionsWithin)
            if (cell == entrance || cell == exit || (hasBorder && IsBorder(cell.x, cell.y))) return false;
        return true;
    }

    /// <summary>
    /// Put a piece down in place of whatever stood on its cells (check with <see cref="CanAdd"/> first). A flat piece goes under what
    /// stands there and only replaces other flat pieces.
    /// </summary>
    public void AddFurniture(PlacedFurniture piece)
    {
        foreach (var cell in piece.Rect.allPositionsWithin)
        {
            if (!piece.IsFlat) EmptyCell(cell);
            else if (FurnitureAt(cell, flat: true) is var under and >= 0) furniture.RemoveAt(under);
        }
        furniture.Add(piece);
    }

    /// <summary>Nothing stands on the cell any more: no wall, glass, desk, blocking furniture (the whole piece) or vent. Flat pieces stay.</summary>
    public void EmptyCell(Vector2Int cell)
    {
        Set(cell.x, cell.y, CellType.Floor);
        desks.Remove(cell);
        int piece = FurnitureAt(cell);
        if (piece >= 0) furniture.RemoveAt(piece);
        int spawn = SpawnAt(cell);
        if (spawn >= 0 && spawns[spawn].kind == SpawnKind.Vent) RemoveSpawn(spawn);
    }

    /// <summary>Index of the spawn covering <paramref name="cell"/>, or -1.</summary>
    public int SpawnAt(Vector2Int cell)
    {
        for (int i = 0; i < spawns.Count; i++)
        {
            var s = spawns[i];
            bool horizontal = s.side is WallSide.Top or WallSide.Bottom;
            for (int k = 0; k < Mathf.Max(1, s.width); k++)
            {
                var c = horizontal ? new Vector2Int(s.cell.x + k, s.cell.y) : new Vector2Int(s.cell.x, s.cell.y + k);
                if (c == cell) return i;
            }
        }
        return -1;
    }

    /// <summary>Remove a spawn and fix partnerIndex indices that pointed past it.</summary>
    public void RemoveSpawn(int index)
    {
        if (index < 0 || index >= spawns.Count) return;
        spawns.RemoveAt(index);
        foreach (var s in spawns)
        {
            if (s.partnerIndex == index) s.partnerIndex = -1;
            else if (s.partnerIndex > index) s.partnerIndex--;
        }
    }

    /// <summary>
    /// Stamp a room onto this layout by hand: its walls, glass, desks and vents overwrite what is there
    /// (outer walls, entrance and exit are kept). Its doors / elevators / windows are added only if the room
    /// touches the top or bottom outer wall. Returns false if the room does not fit inside the outer walls.
    /// </summary>
    public bool AddRoom(PlacedRoom room)
    {
        if (room?.stamp == null || !room.stamp.IsValid) return false;
        var rect = room.Rect;
        if (rect.xMin < 1 || rect.yMin < 1 || rect.xMax > width - 1 || rect.yMax > height - 1) return false;
        var shape = room.stamp.shape;
        for (int sy = 0; sy < shape.height; sy++)
            for (int sx = 0; sx < shape.width; sx++)
            {
                var cell = room.ToFloor(sx, sy);
                if (cell == entrance || cell == exit || !RoomPlacer.IsSolid(shape, sx, sy)) continue;
                ClearCell(cell);
                var type = shape.Get(sx, sy);
                if (type != CellType.Floor) Set(cell.x, cell.y, type);
            }
        foreach (var desk in shape.desks)
        {
            var cell = room.ToFloor(desk.x, desk.y);
            if (cell != entrance && cell != exit) desks.Add(cell);
        }
        foreach (var piece in shape.furniture)
        {
            var placed = room.ToFloor(piece);
            if (CanAdd(placed, hasBorder: true) && placed.IsFlat) AddFurniture(placed);
        }
        foreach (var piece in shape.furniture)
        {
            var placed = room.ToFloor(piece);
            if (CanAdd(placed, hasBorder: true) && !placed.IsFlat) AddFurniture(placed);
        }
        foreach (var spawn in shape.spawns)
        {
            if (spawn.kind != SpawnKind.Vent) continue;
            var cell = room.ToFloor(spawn.cell.x, spawn.cell.y);
            if (cell != entrance && cell != exit)
                spawns.Add(new SpawnSpec { kind = SpawnKind.Vent, cell = cell, side = WallSide.Inside });
        }
        if (room.stamp.HasWallSpawns)
            foreach (var spawn in room.stamp.wallSpawns)
            {
                if (!room.TryWallSpawn(spawn, height, out var first, out var side)) continue;
                int width = Mathf.Max(1, spawn.width);
                if (first.x < 1 || first.x + width - 1 > this.width - 2) continue;
                for (int k = 0; k < width; k++) RemoveSpawn(SpawnAt(new Vector2Int(first.x + k, first.y)));
                spawns.Add(new SpawnSpec { kind = spawn.kind, cell = first, width = width, side = side });
            }
        rooms.Add(room);
        return true;
    }

    /// <summary>Remove a room and turn its walls, glass, desks and vents back into floor.</summary>
    public void RemoveRoom(int index)
    {
        if (index < 0 || index >= rooms.Count) return;
        var room = rooms[index];
        rooms.RemoveAt(index);
        if (room.stamp == null || !room.stamp.IsValid) return;
        var shape = room.stamp.shape;
        for (int sy = 0; sy < shape.height; sy++)
            for (int sx = 0; sx < shape.width; sx++)
                if (RoomPlacer.IsSolid(shape, sx, sy)) ClearCell(room.ToFloor(sx, sy));
        foreach (var piece in shape.furniture)
        {
            if (!piece.IsFlat) continue;
            var placed = room.ToFloor(piece);
            furniture.RemoveAll(other => other.prefab == placed.prefab && other.cell == placed.cell);
        }
        if (room.stamp.HasWallSpawns)
            foreach (var spawn in room.stamp.wallSpawns)
                if (room.TryWallSpawn(spawn, height, out var first, out _))
                {
                    int at = SpawnAt(first);
                    if (at >= 0 && spawns[at].kind == spawn.kind) RemoveSpawn(at);
                }
    }

    // Outer walls are never touched.
    void ClearCell(Vector2Int cell)
    {
        if (InGrid(cell.x, cell.y) && !IsBorder(cell.x, cell.y)) EmptyCell(cell);
    }
}
