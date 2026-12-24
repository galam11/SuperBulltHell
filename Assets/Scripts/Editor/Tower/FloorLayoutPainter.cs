using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Tools of the floor grid editor.</summary>
public enum LayoutBrush
{
    Select, Floor, Wall, Glass, Desk, Furniture, Entrance, Exit, Door, Elevator, Window, Vent, Room, Texture, Erase,
}

/// <summary>
/// Draws a <see cref="FloorLayout"/> as a grid in an IMGUI rect and paints it with the current brush.
/// Overlays the pipeline's danger cells and BFS path. Knows nothing about towers or windows:
/// the caller records Undo and saves (see <see cref="Changing"/>).
/// </summary>
public class FloorLayoutPainter
{
    public LayoutBrush Brush = LayoutBrush.Wall;
    /// <summary>Spawn picked with the Select brush (index in layout.spawns), -1 = none.</summary>
    public int SelectedSpawn = -1;
    /// <summary>Called once right before the layout is modified (record Undo here).</summary>
    public System.Action Changing;
    /// <summary>
    /// Painting a small room stamp, not a whole floor: every cell is paintable (no outer wall),
    /// and there is no entrance or exit.
    /// </summary>
    public bool StampMode;
    /// <summary>
    /// Stamp mode only: row 0 is the outer wall under an AgainstWall stamp. Only Door / Elevator / Window
    /// (and Erase) paint there; the other brushes paint the rows above it.
    /// </summary>
    public bool WallRow;
    /// <summary>Stamp the Room brush places (click = its bottom-left corner), and how it is flipped.</summary>
    public RoomStamp RoomStamp;
    public bool RoomMirrored, RoomUpsideDown;
    /// <summary>Room brush turns of 90 degrees counter-clockwise (0-3).</summary>
    public int RoomQuarterTurns;
    /// <summary>Piece the Furniture brush places (click = its bottom-left cell), and how it is turned.</summary>
    public Furniture FurniturePrefab;
    public bool FurnitureMirrored;
    public int FurnitureQuarterTurns;

    /// <summary>What the Texture brush paints, and whether a click fills the whole room or removes the texture.</summary>
    public readonly FloorSurface Surface = new();
    public bool SurfaceWholeRoom = true, SurfaceErase;

    /// <summary>Does the brush show a ghost under the mouse (repaint when the mouse moves) and turn with R?</summary>
    public bool HasGhost => Brush is LayoutBrush.Room or LayoutBrush.Furniture or LayoutBrush.Texture;

    /// <summary>Turn what the brush places by 90 degrees.</summary>
    public void Turn()
    {
        if (Brush == LayoutBrush.Room) RoomQuarterTurns = (RoomQuarterTurns + 1) & 3;
        else if (Brush == LayoutBrush.Furniture) FurnitureQuarterTurns = (FurnitureQuarterTurns + 1) & 3;
    }

    PlacedFurniture FurnitureAt(Vector2Int cell) =>
        new() { prefab = FurniturePrefab, cell = cell, quarterTurns = FurnitureQuarterTurns, mirrored = FurnitureMirrored };

    static readonly Color FloorA = new(0.20f, 0.21f, 0.24f), FloorB = new(0.23f, 0.24f, 0.27f);
    static readonly Color WallColor = new(0.55f, 0.57f, 0.63f);
    static readonly Color GlassColor = new(0.55f, 0.85f, 1f, 0.85f);
    public static readonly Color DeskColor = new(0.65f, 0.42f, 0.22f);
    static readonly Color EntranceColor = new(0.3f, 0.5f, 1f);
    static readonly Color ExitColor = new(1f, 0.8f, 0.2f);
    static readonly Color DangerColor = new(1f, 0.15f, 0.1f, 0.28f);
    static readonly Color PathColor = new(0.3f, 1f, 0.4f, 0.9f);

    public static Color CellColor(CellType type) => type switch
    {
        CellType.Wall => WallColor,
        CellType.Glass => GlassColor,
        _ => FloorA,
    };

    public static Color SpawnColor(SpawnKind kind) => kind switch
    {
        SpawnKind.Door => new Color(1f, 0.55f, 0.2f),
        SpawnKind.Elevator => new Color(0.75f, 0.45f, 1f),
        SpawnKind.Window => new Color(0.3f, 0.9f, 0.95f),
        _ => new Color(0.45f, 0.95f, 0.45f),
    };

    static GUIStyle labelStyle, roomLabelStyle;

    /// <summary>Cell size that fits the layout into <paramref name="area"/>.</summary>
    public static float CellSize(Rect area, FloorLayout layout) =>
        Mathf.Max(6f, Mathf.Floor(Mathf.Min(area.width / layout.width, area.height / layout.height)));

    /// <summary>Draw (and, if <paramref name="editable"/>, paint) the layout. Returns true if it changed.</summary>
    public bool OnGUI(Rect area, FloorLayout layout, GeneratedFloor overlay, bool editable)
    {
        if (layout == null || !layout.IsValid) return false;
        float size = CellSize(area, layout);
        var origin = new Vector2(area.x, area.y);
        Rect CellRect(int x, int y) => new(origin.x + x * size, origin.y + (layout.height - 1 - y) * size, size, size);

        bool changed = false;
        if (editable) changed = HandleInput(layout, origin, size);

        if (Event.current.type != EventType.Repaint) return changed;
        labelStyle ??= new GUIStyle(EditorStyles.miniBoldLabel)
        {
            alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.black }, clipping = TextClipping.Overflow,
        };

        var grid = overlay?.Grid;
        for (int y = 0; y < layout.height; y++)
            for (int x = 0; x < layout.width; x++)
            {
                var r = CellRect(x, y);
                var type = layout.Get(x, y);
                EditorGUI.DrawRect(r, ((x + y) & 1) == 0 ? FloorA : FloorB);
                if (layout.SurfaceAt(new Vector2Int(x, y)) is { } surface && type != CellType.Wall) DrawSurface(r, surface, ((x + y) & 1) == 1);
                if (type == CellType.Wall) EditorGUI.DrawRect(r, WallColor);
                else if (type == CellType.Glass) EditorGUI.DrawRect(Shrink(r, 0.12f), GlassColor);
                if (overlay?.DangerCells != null && grid != null && overlay.DangerCells.Length == layout.width * layout.height
                    && overlay.DangerCells[y * layout.width + x])
                    EditorGUI.DrawRect(r, DangerColor);
            }

        // Zone borders.
        if (grid != null)
            foreach (var zone in grid.Zones)
            {
                var r = CellRect(zone.MinX, layout.height - 1);
                EditorGUI.DrawRect(new Rect(r.x, origin.y, 1f, layout.height * size), new Color(1f, 1f, 1f, 0.15f));
            }

        foreach (var piece in layout.furniture)
            if (piece.IsFlat) DrawFurniture(piece, CellRect, 1f);
        foreach (var desk in layout.desks) EditorGUI.DrawRect(Shrink(CellRect(desk.x, desk.y), 0.08f), DeskColor);
        foreach (var piece in layout.furniture)
            if (!piece.IsFlat) DrawFurniture(piece, CellRect, 1f);

        if (layout.rooms != null)
            foreach (var room in layout.rooms) DrawRoom(room, CellRect, false);
        if (editable && Brush == LayoutBrush.Room && RoomStamp != null && RoomStamp.IsValid)
        {
            var hover = MouseCell(layout, origin, size);
            if (layout.InGrid(hover.x, hover.y))
                DrawRoom(new PlacedRoom { stamp = RoomStamp, origin = hover, mirrored = RoomMirrored, upsideDown = RoomUpsideDown,
                    quarterTurns = RoomQuarterTurns },
                    CellRect, true);
        }

        if (editable && Brush == LayoutBrush.Texture)
            foreach (var cell in TextureCells(layout, MouseCell(layout, origin, size)))
                Outline(CellRect(cell.x, cell.y), new Color(1f, 1f, 1f, 0.5f), 1f);

        if (editable && Brush == LayoutBrush.Furniture && FurniturePrefab != null)
        {
            var piece = FurnitureAt(MouseCell(layout, origin, size));
            if (CanAdd(layout, piece)) DrawFurniture(piece, CellRect, 0.6f);
        }

        if (!StampMode)
        {
            EditorGUI.DrawRect(Shrink(CellRect(layout.entrance.x, layout.entrance.y), 0.1f), EntranceColor);
            GUI.Label(CellRect(layout.entrance.x, layout.entrance.y), "IN", labelStyle);
            EditorGUI.DrawRect(Shrink(CellRect(layout.exit.x, layout.exit.y), 0.1f), ExitColor);
            GUI.Label(CellRect(layout.exit.x, layout.exit.y), "OUT", labelStyle);
        }

        // Path.
        if (overlay?.SafePath != null)
            foreach (var cell in overlay.SafePath)
                EditorGUI.DrawRect(Shrink(CellRect(cell.x, cell.y), 0.38f), PathColor);

        // Spawns: colored by kind, pattern initials on top, partner links.
        for (int i = 0; i < layout.spawns.Count; i++)
        {
            var s = layout.spawns[i];
            var r = SpawnRect(s, CellRect);
            EditorGUI.DrawRect(Shrink(r, 0.06f), SpawnColor(s.kind));
            if (s.HasPattern)
            {
                Outline(r, new Color(0.9f, 0.1f, 0.1f), 2f);
                GUI.Label(r, Initials(s.PatternName), labelStyle);
            }
            if (i == SelectedSpawn) Outline(r, Color.white, 2f);
            if (s.partnerIndex >= 0 && s.partnerIndex < layout.spawns.Count)
            {
                var other = SpawnRect(layout.spawns[s.partnerIndex], CellRect);
                Handles.color = new Color(1f, 0.3f, 0.3f, 0.8f);
                Handles.DrawDottedLine(r.center, other.center, 3f);
            }
        }
        return changed;
    }

    /// <summary>One floor cell with a texture, as in the game.</summary>
    static void DrawSurface(Rect r, FloorSurface surface, bool alt)
    {
        if (surface.picture != null)
        {
            SurfacePalette.DrawPicture(r, surface.picture, surface.tint);
            return;
        }
        var tile = surface.look == null ? null : alt && surface.look.tileAlt != null ? surface.look.tileAlt : surface.look.tile;
        var art = tile != null ? tile.GetComponentInChildren<SpriteRenderer>() : null;
        var color = (art != null ? art.color : Color.gray) * surface.tint;
        color.a = 1f;
        EditorGUI.DrawRect(r, color);
    }

    /// <summary>Cells a click of the Texture brush paints. The outer walls keep their look.</summary>
    List<Vector2Int> TextureCells(FloorLayout layout, Vector2Int cell)
    {
        if (!layout.InGrid(cell.x, cell.y) || layout.IsBorder(cell.x, cell.y)) return new List<Vector2Int>();
        return SurfaceWholeRoom ? layout.RoomCells(cell) : new List<Vector2Int> { cell };
    }

    static void DrawFurniture(PlacedFurniture piece, System.Func<int, int, Rect> cellRect, float alpha)
    {
        if (piece.prefab == null) return;
        var first = cellRect(piece.cell.x, piece.cell.y);
        var last = cellRect(piece.cell.x + piece.Width - 1, piece.cell.y + piece.Height - 1);
        var r = Rect.MinMaxRect(first.xMin, last.yMin, last.xMax, first.yMax);
        if (!piece.IsFlat) EditorGUI.DrawRect(r, new Color(DeskColor.r, DeskColor.g, DeskColor.b, 0.25f * alpha));
        FurniturePicture.Draw(piece, r.center, first.width, alpha);
        Outline(r, new Color(DeskColor.r, DeskColor.g, DeskColor.b, alpha), 1f);
    }

    bool CanAdd(FloorLayout layout, PlacedFurniture piece) =>
        layout.CanAdd(piece, hasBorder: !StampMode) && !(StampMode && WallRow && piece.cell.y == 0);

    /// <summary>A room as a tinted box with its name; a ghost also shows the stamp's cells (Room brush hover).</summary>
    void DrawRoom(PlacedRoom room, System.Func<int, int, Rect> cellRect, bool ghost)
    {
        if (room.stamp == null) return;
        var color = room.stamp.editorColor;
        var r = Rect.MinMaxRect(cellRect(room.origin.x, room.origin.y + room.Height - 1).xMin,
            cellRect(room.origin.x, room.origin.y + room.Height - 1).yMin,
            cellRect(room.origin.x + room.Width - 1, room.origin.y).xMax,
            cellRect(room.origin.x + room.Width - 1, room.origin.y).yMax);
        if (ghost)
        {
            var shape = room.stamp.shape;
            for (int sy = 0; sy < shape.height; sy++)
                for (int sx = 0; sx < shape.width; sx++)
                {
                    if (!RoomPlacer.IsSolid(shape, sx, sy) || shape.FurnitureAt(new Vector2Int(sx, sy)) >= 0) continue;
                    var cell = room.ToFloor(sx, sy);
                    var type = shape.Get(sx, sy);
                    var fill = type == CellType.Wall ? WallColor : type == CellType.Glass ? GlassColor
                        : shape.desks.Contains(new Vector2Int(sx, sy)) ? DeskColor : SpawnColor(SpawnKind.Vent);
                    fill.a = 0.6f;
                    EditorGUI.DrawRect(Shrink(cellRect(cell.x, cell.y), 0.08f), fill);
                }
            foreach (var piece in shape.furniture)
                if (piece.prefab != null) DrawFurniture(room.ToFloor(piece), cellRect, 0.6f);
        }
        // No color over the floor while its texture is chosen.
        if (Brush != LayoutBrush.Texture) EditorGUI.DrawRect(r, new Color(color.r, color.g, color.b, ghost ? 0.12f : 0.18f));
        Outline(r, new Color(color.r, color.g, color.b, 0.95f), ghost ? 1f : 2f);
        roomLabelStyle ??= new GUIStyle(EditorStyles.miniBoldLabel)
        {
            alignment = TextAnchor.UpperLeft, clipping = TextClipping.Overflow, wordWrap = false,
            padding = new RectOffset(3, 0, 1, 0),
        };
        roomLabelStyle.normal.textColor = Color.Lerp(color, Color.white, 0.6f);
        GUI.Label(r, room.Name, roomLabelStyle);
    }

    static Vector2Int MouseCell(FloorLayout layout, Vector2 origin, float size)
    {
        var m = Event.current.mousePosition;
        return new Vector2Int(Mathf.FloorToInt((m.x - origin.x) / size),
            layout.height - 1 - Mathf.FloorToInt((m.y - origin.y) / size));
    }

    static Rect SpawnRect(SpawnSpec s, System.Func<int, int, Rect> cellRect)
    {
        var first = cellRect(s.cell.x, s.cell.y);
        int w = Mathf.Max(1, s.width);
        if (w == 1) return first;
        bool horizontal = s.side is WallSide.Top or WallSide.Bottom;
        var last = horizontal ? cellRect(s.cell.x + w - 1, s.cell.y) : cellRect(s.cell.x, s.cell.y + w - 1);
        return Rect.MinMaxRect(Mathf.Min(first.xMin, last.xMin), Mathf.Min(first.yMin, last.yMin),
            Mathf.Max(first.xMax, last.xMax), Mathf.Max(first.yMax, last.yMax));
    }

    static string Initials(string pattern)
    {
        if (string.IsNullOrEmpty(pattern)) return "";
        var parts = pattern.Split(' ');
        return parts.Length > 1 ? $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}"
            : pattern.Length > 1 ? pattern.Substring(0, 2) : pattern;
    }

    static Rect Shrink(Rect r, float fraction)
    {
        float d = r.width * fraction;
        return new Rect(r.x + d, r.y + d, r.width - 2 * d, r.height - 2 * d);
    }

    static void Outline(Rect r, Color color, float t)
    {
        EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, t), color);
        EditorGUI.DrawRect(new Rect(r.x, r.yMax - t, r.width, t), color);
        EditorGUI.DrawRect(new Rect(r.x, r.y, t, r.height), color);
        EditorGUI.DrawRect(new Rect(r.xMax - t, r.y, t, r.height), color);
    }

    // ---------- Painting ----------

    bool HandleInput(FloorLayout layout, Vector2 origin, float size)
    {
        var e = Event.current;
        if (e.button != 0 || (e.type != EventType.MouseDown && e.type != EventType.MouseDrag)) return false;

        int x = Mathf.FloorToInt((e.mousePosition.x - origin.x) / size);
        int y = layout.height - 1 - Mathf.FloorToInt((e.mousePosition.y - origin.y) / size);
        if (!layout.InGrid(x, y)) return false;
        e.Use();

        // Point tools act on click only; area tools also on drag.
        bool pointTool = Brush is LayoutBrush.Select or LayoutBrush.Room or LayoutBrush.Furniture or LayoutBrush.Entrance or LayoutBrush.Exit
            or LayoutBrush.Door or LayoutBrush.Elevator or LayoutBrush.Window or LayoutBrush.Vent;
        if (pointTool && e.type == EventType.MouseDrag) return false;

        var cell = new Vector2Int(x, y);
        if (Brush == LayoutBrush.Select)
        {
            SelectedSpawn = layout.SpawnAt(cell);
            return false;
        }
        return Apply(layout, cell);
    }

    bool Apply(FloorLayout layout, Vector2Int cell)
    {
        int x = cell.x, y = cell.y;
        bool border = !StampMode && layout.IsBorder(x, y);
        bool corner = (x == 0 || x == layout.width - 1) && (y == 0 || y == layout.height - 1);
        bool special = !StampMode && (cell == layout.entrance || cell == layout.exit);
        bool wallRowCell = StampMode && WallRow && y == 0;
        if (wallRowCell && Brush is LayoutBrush.Floor or LayoutBrush.Wall or LayoutBrush.Glass or LayoutBrush.Desk
                or LayoutBrush.Vent or LayoutBrush.Room)
            return false;

        switch (Brush)
        {
            case LayoutBrush.Floor:
            case LayoutBrush.Wall:
            case LayoutBrush.Glass:
            {
                if (border || special) return false;
                var type = Brush == LayoutBrush.Floor ? CellType.Floor : Brush == LayoutBrush.Wall ? CellType.Wall : CellType.Glass;
                int vent = layout.SpawnAt(cell);
                if (layout.Get(x, y) == type && !layout.desks.Contains(cell) && layout.FurnitureAt(cell) < 0 && (type == CellType.Floor || vent < 0)) return false;
                Begin();
                RemoveFurniture(layout, cell);
                layout.Set(x, y, type);
                layout.desks.Remove(cell);
                if (type != CellType.Floor && vent >= 0) RemoveSpawn(layout, vent);
                return true;
            }
            case LayoutBrush.Desk:
                if (border || special || layout.desks.Contains(cell) || layout.SpawnAt(cell) >= 0) return false;
                Begin();
                RemoveFurniture(layout, cell);
                layout.Set(x, y, CellType.Floor);
                layout.desks.Add(cell);
                return true;
            case LayoutBrush.Furniture:
            {
                var piece = FurnitureAt(cell);
                if (!CanAdd(layout, piece)) return false;
                Begin();
                if (!piece.IsFlat)
                    foreach (var covered in piece.Rect.allPositionsWithin) ClearInterior(layout, covered);
                layout.AddFurniture(piece);
                return true;
            }
            case LayoutBrush.Texture:
            {
                var surface = SurfaceErase || (Surface.look == null && Surface.picture == null && Surface.tint == Color.white) ? null : Surface;
                var cells = TextureCells(layout, cell);
                if (cells.TrueForAll(c => surface == null ? layout.SurfaceAt(c) == null : surface.SameAs(layout.SurfaceAt(c)))) return false;
                Begin();
                layout.PaintSurface(cells, surface);
                return true;
            }
            case LayoutBrush.Entrance:
            case LayoutBrush.Exit:
                if (border || special) return false;
                Begin();
                ClearInterior(layout, cell);
                if (Brush == LayoutBrush.Entrance) layout.entrance = cell; else layout.exit = cell;
                return true;
            case LayoutBrush.Vent:
                if (border || special) return false;
                Begin();
                ClearInterior(layout, cell);
                layout.spawns.Add(new SpawnSpec { kind = SpawnKind.Vent, cell = cell, side = WallSide.Inside });
                SelectedSpawn = layout.spawns.Count - 1;
                return true;
            case LayoutBrush.Door:
            case LayoutBrush.Elevator:
            case LayoutBrush.Window:
            {
                if (StampMode ? !wallRowCell : !border || corner) return false;
                var side = wallRowCell ? WallSide.Bottom
                    : y == layout.height - 1 ? WallSide.Top : y == 0 ? WallSide.Bottom : x == 0 ? WallSide.Left : WallSide.Right;
                bool horizontal = side is WallSide.Top or WallSide.Bottom;
                var kind = Brush == LayoutBrush.Door ? SpawnKind.Door : Brush == LayoutBrush.Elevator ? SpawnKind.Elevator : SpawnKind.Window;
                int width = kind == SpawnKind.Elevator ? 2 : 1;
                var second = horizontal ? new Vector2Int(x + 1, y) : new Vector2Int(x, y + 1);
                if (width == 2 && (wallRowCell ? !layout.InGrid(second.x, second.y)
                        : !layout.IsBorder(second.x, second.y) || IsCorner(layout, second))) return false;
                Begin();
                RemoveSpawn(layout, layout.SpawnAt(cell));
                if (width == 2) RemoveSpawn(layout, layout.SpawnAt(second));
                layout.spawns.Add(new SpawnSpec { kind = kind, cell = cell, width = width, side = side });
                SelectedSpawn = layout.spawns.Count - 1;
                return true;
            }
            case LayoutBrush.Room:
            {
                if (StampMode || RoomStamp == null || !RoomStamp.IsValid) return false;
                var room = new PlacedRoom { stamp = RoomStamp, origin = cell, mirrored = RoomMirrored, upsideDown = RoomUpsideDown,
                    quarterTurns = RoomQuarterTurns };
                var rect = room.Rect;
                if (rect.xMin < 1 || rect.yMin < 1 || rect.xMax > layout.width - 1 || rect.yMax > layout.height - 1) return false;
                Begin();
                return layout.AddRoom(room);
            }
            case LayoutBrush.Erase:
            {
                int spawn = layout.SpawnAt(cell);
                if (border || wallRowCell)
                {
                    if (spawn < 0) return false;
                    Begin();
                    RemoveSpawn(layout, spawn);
                    return true;
                }
                if (special || (layout.Get(x, y) == CellType.Floor && !layout.desks.Contains(cell) && layout.FurnitureAt(cell) < 0 && spawn < 0
                        && layout.FurnitureAt(cell, flat: true) < 0)) return false;
                Begin();
                // Flat pieces lie under the rest: the first click clears what stands on the cell, the next one takes them too.
                if (layout.Get(x, y) == CellType.Floor && !layout.desks.Contains(cell) && layout.FurnitureAt(cell) < 0 && spawn < 0)
                    layout.furniture.RemoveAt(layout.FurnitureAt(cell, flat: true));
                ClearInterior(layout, cell);
                return true;
            }
        }
        return false;
    }

    static bool IsCorner(FloorLayout layout, Vector2Int c) =>
        (c.x == 0 || c.x == layout.width - 1) && (c.y == 0 || c.y == layout.height - 1);

    void ClearInterior(FloorLayout layout, Vector2Int cell)
    {
        layout.Set(cell.x, cell.y, CellType.Floor);
        layout.desks.Remove(cell);
        RemoveFurniture(layout, cell);
        RemoveSpawn(layout, layout.SpawnAt(cell));
    }

    static void RemoveFurniture(FloorLayout layout, Vector2Int cell)
    {
        int piece = layout.FurnitureAt(cell);
        if (piece >= 0) layout.furniture.RemoveAt(piece);
    }

    void RemoveSpawn(FloorLayout layout, int index)
    {
        if (index < 0) return;
        layout.RemoveSpawn(index);
        if (SelectedSpawn == index) SelectedSpawn = -1;
        else if (SelectedSpawn > index) SelectedSpawn--;
    }

    bool begun;

    /// <summary>Start of one paint step: lets the caller record Undo once per event.</summary>
    void Begin()
    {
        if (begun) return;
        begun = true;
        Changing?.Invoke();
    }

    /// <summary>Call at the end of each OnGUI so the next event records Undo again.</summary>
    public void EndEvent() => begun = false;

    /// <summary>Brushes in toolbar order with short labels.</summary>
    public static readonly (LayoutBrush brush, string label, string tip)[] Brushes =
    {
        (LayoutBrush.Select, "Select", "Click a spawn to edit its pattern"),
        (LayoutBrush.Floor, "Floor", "Empty floor"),
        (LayoutBrush.Wall, "Wall", "Blocks player, destroys zombies"),
        (LayoutBrush.Glass, "Glass", "Blocks player, zombies pass"),
        (LayoutBrush.Desk, "Desk", "Shoved and broken by zombies"),
        (LayoutBrush.Furniture, "Furniture", "A piece of any size: car, table, treadmill (click = bottom-left cell, R turns). Pick it in the palette"),
        (LayoutBrush.Entrance, "In", "Entrance (player start)"),
        (LayoutBrush.Exit, "Out", "Stairwell (goal)"),
        (LayoutBrush.Door, "Door", "Spawn in an outer wall"),
        (LayoutBrush.Elevator, "Elev", "2-wide spawn in an outer wall"),
        (LayoutBrush.Window, "Window", "Spawn in an outer wall"),
        (LayoutBrush.Vent, "Vent", "Spawn inside the room"),
        (LayoutBrush.Room, "Room", "Place a room stamp (click = bottom-left corner). Pick the stamp in the side panel"),
        (LayoutBrush.Texture, "Texture", "Another floor under a whole room or single cells"),
        (LayoutBrush.Erase, "Erase", "Back to floor / remove spawn"),
    };

    /// <summary>Brushes a room stamp can use (cells, desks, vents; doors / elevators / windows in its wall row).</summary>
    public static bool IsStampBrush(LayoutBrush brush) =>
        brush is LayoutBrush.Floor or LayoutBrush.Wall or LayoutBrush.Glass or LayoutBrush.Desk or LayoutBrush.Furniture
            or LayoutBrush.Vent or LayoutBrush.Erase or LayoutBrush.Door or LayoutBrush.Elevator or LayoutBrush.Window;

    /// <summary>Spawn indices other than <paramref name="self"/> (candidates for a Crossfire partner).</summary>
    public static List<int> PartnerCandidates(FloorLayout layout, int self)
    {
        var list = new List<int>();
        for (int i = 0; i < layout.spawns.Count; i++)
            if (i != self && layout.spawns[i].kind != SpawnKind.Vent) list.Add(i);
        return list;
    }
}
