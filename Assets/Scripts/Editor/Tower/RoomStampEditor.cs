using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector for <see cref="RoomStamp"/>: size fields and a small paint grid that reuses the Tower Builder's
/// <see cref="FloorLayoutPainter"/> (walls, glass, desks, furniture, vents; doors / elevators / windows in the wall row
/// shown under AgainstWall stamps).
/// </summary>
[CustomEditor(typeof(RoomStamp))]
public class RoomStampEditor : Editor
{
    const float MaxCellSize = 28f;

    readonly FloorLayoutPainter painter = new() { StampMode = true, Brush = LayoutBrush.Wall };
    readonly FurniturePalette palette = new();
    int newWidth, newHeight;

    public override bool RequiresConstantRepaint() => painter.HasGhost; // the ghost follows the mouse

    void OnEnable()
    {
        var stamp = (RoomStamp)target;
        if (!stamp.IsValid) stamp.Resize(6, 4);
        newWidth = stamp.Width;
        newHeight = stamp.Height;
        painter.Changing = () => Undo.RecordObject(stamp, "Paint room stamp");
    }

    public override void OnInspectorGUI()
    {
        var stamp = (RoomStamp)target;
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("anchor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("canMirror"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("canRotate"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("editorColor"));
        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space(6);
        DrawSize(stamp);
        bool wallRow = stamp.anchor == RoomAnchor.AgainstWall;
        DrawBrushes(wallRow);
        if (painter.Brush == LayoutBrush.Furniture)
        {
            palette.Draw(painter, EditorGUIUtility.currentViewWidth - 40f);
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.R && !EditorGUIUtility.editingTextField)
            {
                painter.Turn();
                Event.current.Use();
            }
        }

        if (wallRow)
            EditorGUILayout.HelpBox("Bottom grey row = the outer wall: paint Door / Elev / Window there (zombie spawns). " +
                                    "At the top wall the stamp is flipped.", MessageType.Info);
        else if (stamp.wallSpawns.Count > 0)
            EditorGUILayout.HelpBox("This stamp has wall spawns but is not Against Wall: they are ignored.", MessageType.Warning);

        // Against a wall the grid shows one extra row (the outer wall) under the stamp.
        var display = wallRow ? WithWallRow(stamp) : stamp.shape;
        painter.WallRow = wallRow;
        float cell = Mathf.Min(MaxCellSize, (EditorGUIUtility.currentViewWidth - 40f) / Mathf.Max(1, display.width));
        var area = GUILayoutUtility.GetRect(cell * display.width, cell * display.height, GUILayout.ExpandWidth(false));
        if (painter.OnGUI(area, display, null, true))
        {
            if (wallRow) FromWallRow(stamp, display);
            EditorUtility.SetDirty(stamp);
            Repaint();
        }
        painter.EndEvent();

        EditorGUILayout.Space(4);
        int vents = 0;
        foreach (var spawn in stamp.shape.spawns) if (spawn.kind == SpawnKind.Vent) vents++;
        EditorGUILayout.LabelField($"{stamp.Width} x {stamp.Height} cells, {stamp.shape.desks.Count} desks, {stamp.shape.furniture.Count} furniture, " +
                                   $"{vents} vents, {(wallRow ? stamp.wallSpawns.Count : 0)} wall spawns", EditorStyles.miniLabel);
    }

    /// <summary>The shape shifted up one row, with row 0 = outer wall holding the stamp's wall spawns.</summary>
    static FloorLayout WithWallRow(RoomStamp stamp)
    {
        var shape = stamp.shape;
        var display = RoomStamp.NewShape(shape.width, shape.height + 1);
        for (int x = 0; x < shape.width; x++) display.Set(x, 0, CellType.Wall);
        for (int y = 0; y < shape.height; y++)
            for (int x = 0; x < shape.width; x++)
                display.Set(x, y + 1, shape.Get(x, y));
        foreach (var desk in shape.desks) display.desks.Add(desk + Vector2Int.up);
        foreach (var piece in shape.furniture) display.furniture.Add(piece.MovedBy(Vector2Int.up));
        foreach (var spawn in shape.spawns)
            if (spawn.kind == SpawnKind.Vent)
                display.spawns.Add(new SpawnSpec { kind = SpawnKind.Vent, cell = spawn.cell + Vector2Int.up, side = WallSide.Inside });
        foreach (var spawn in stamp.wallSpawns)
            display.spawns.Add(new SpawnSpec { kind = spawn.kind, cell = new Vector2Int(spawn.cell.x, 0),
                width = spawn.width, side = WallSide.Bottom });
        return display;
    }

    /// <summary>Write a painted <see cref="WithWallRow"/> grid back into the stamp.</summary>
    static void FromWallRow(RoomStamp stamp, FloorLayout display)
    {
        var shape = RoomStamp.NewShape(display.width, display.height - 1);
        for (int y = 1; y < display.height; y++)
            for (int x = 0; x < display.width; x++)
                shape.Set(x, y - 1, display.Get(x, y));
        foreach (var desk in display.desks)
            if (desk.y >= 1) shape.desks.Add(desk + Vector2Int.down);
        foreach (var piece in display.furniture)
            if (piece.cell.y >= 1) shape.furniture.Add(piece.MovedBy(Vector2Int.down));
        stamp.wallSpawns.Clear();
        foreach (var spawn in display.spawns)
        {
            if (spawn.kind == SpawnKind.Vent)
            {
                if (spawn.cell.y >= 1)
                    shape.spawns.Add(new SpawnSpec { kind = SpawnKind.Vent, cell = spawn.cell + Vector2Int.down, side = WallSide.Inside });
            }
            else if (spawn.cell.y == 0)
                stamp.wallSpawns.Add(new SpawnSpec { kind = spawn.kind, cell = new Vector2Int(spawn.cell.x, 0),
                    width = spawn.width, side = WallSide.Bottom });
        }
        stamp.shape = shape;
    }

    void DrawSize(RoomStamp stamp)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("Size", GUILayout.Width(EditorGUIUtility.labelWidth - 4f));
            newWidth = Mathf.Clamp(EditorGUILayout.IntField(newWidth, GUILayout.Width(40)), 1, 24);
            GUILayout.Label("x", GUILayout.Width(10));
            newHeight = Mathf.Clamp(EditorGUILayout.IntField(newHeight, GUILayout.Width(40)), 1, 14);
            using (new EditorGUI.DisabledScope(newWidth == stamp.Width && newHeight == stamp.Height))
                if (GUILayout.Button("Resize", GUILayout.Width(60)))
                {
                    Undo.RecordObject(stamp, "Resize room stamp");
                    stamp.Resize(newWidth, newHeight);
                    EditorUtility.SetDirty(stamp);
                }
        }
    }

    void DrawBrushes(bool wallRow)
    {
        using (new EditorGUILayout.HorizontalScope())
            foreach (var (brush, label, tip) in FloorLayoutPainter.Brushes)
            {
                if (!FloorLayoutPainter.IsStampBrush(brush)) continue;
                if (!wallRow && brush is LayoutBrush.Door or LayoutBrush.Elevator or LayoutBrush.Window) continue;
                if (GUILayout.Toggle(painter.Brush == brush, new GUIContent(label, tip), EditorStyles.miniButton))
                    painter.Brush = brush;
            }
    }
}
