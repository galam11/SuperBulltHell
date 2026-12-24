using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>The Room brush's settings: a small map of every <see cref="RoomStamp"/> in the project (grouped by folder), turn and flip.</summary>
public class RoomPalette
{
    const float ButtonWidth = 92f, PictureHeight = 52f, NameHeight = 15f;
    static readonly Color Back = new(0.2f, 0.21f, 0.24f), Picked = new(0.3f, 0.6f, 1f);

    static List<(string folder, List<RoomStamp> rooms)> groups;
    string openFolder;
    bool onlySpawns;

    [InitializeOnLoadMethod]
    static void WatchProject() => EditorApplication.projectChanged += () => groups = null;

    public void Draw(FloorLayoutPainter painter, float width)
    {
        groups ??= AssetDatabase.FindAssets("t:RoomStamp").Select(AssetDatabase.GUIDToAssetPath).GroupBy(path => Path.GetFileName(Path.GetDirectoryName(path)))
            .OrderBy(group => group.Key).Select(group => (group.Key, group.Select(AssetDatabase.LoadAssetAtPath<RoomStamp>).OrderBy(room => room.name).ToList())).ToList();
        if (groups.Count == 0)
        {
            EditorGUILayout.HelpBox("No rooms yet. Create > SuperBulltHell > Room Stamp.", MessageType.Info);
            return;
        }
        int open = Mathf.Max(0, groups.FindIndex(group => group.folder == openFolder));
        using (new EditorGUILayout.HorizontalScope())
        {
            open = EditorGUILayout.Popup("Rooms", open, groups.Select(group => group.folder).ToArray());
            onlySpawns = GUILayout.Toggle(onlySpawns, new GUIContent("Only with zombies", "Rooms with doors, elevators, windows or vents"), EditorStyles.miniButton, GUILayout.Width(120f));
        }
        openFolder = groups[open].folder;

        var rooms = groups[open].rooms.Where(room => room != null && (!onlySpawns || room.HasSpawns)).ToList();
        int perRow = Mathf.Max(1, Mathf.FloorToInt(width / (ButtonWidth + 4f)));
        for (int i = 0; i < rooms.Count; i += perRow)
            using (new EditorGUILayout.HorizontalScope())
                foreach (var room in rooms.Skip(i).Take(perRow)) DrawButton(painter, room);

        using (new EditorGUILayout.HorizontalScope())
        {
            painter.RoomMirrored = GUILayout.Toggle(painter.RoomMirrored, new GUIContent("Flip ↔", "Flip left-right"), EditorStyles.miniButton);
            painter.RoomUpsideDown = GUILayout.Toggle(painter.RoomUpsideDown, new GUIContent("Flip ↕", "Flip top-bottom"), EditorStyles.miniButton);
            if (GUILayout.Button(new GUIContent($"Turn (R) {painter.RoomQuarterTurns * 90}°", "Turn 90 degrees"), EditorStyles.miniButton)) painter.Turn();
            using (new EditorGUI.DisabledScope(painter.RoomStamp == null))
                if (GUILayout.Button(new GUIContent("Edit room", "Opens the room itself: changes it on every floor that uses it"), EditorStyles.miniButton))
                    EditorUtility.OpenPropertyEditor(painter.RoomStamp);
        }
        if (painter.RoomStamp == null)
            EditorGUILayout.HelpBox("Pick a room, then click the map (click = bottom-left corner).", MessageType.None);
        else if (painter.RoomStamp.HasWallSpawns)
            EditorGUILayout.HelpBox(painter.RoomQuarterTurns != 0
                ? "Turned, this room's doors / elevators / windows are not placed (its wall row must face the top or bottom wall)."
                : "Its doors / elevators / windows appear when it touches the bottom wall, or the top wall flipped ↕.", MessageType.None);
    }

    static void DrawButton(FloorLayoutPainter painter, RoomStamp room)
    {
        var area = GUILayoutUtility.GetRect(ButtonWidth, PictureHeight + NameHeight, GUILayout.ExpandWidth(false));
        if (GUI.Button(area, new GUIContent("", $"{room.name}  {room.Width} x {room.Height}"), GUIStyle.none)) painter.RoomStamp = room;
        if (Event.current.type != EventType.Repaint) return;
        EditorGUI.DrawRect(area, painter.RoomStamp == room ? Picked : Back);
        GUI.Label(new Rect(area.x, area.yMax - NameHeight, area.width, NameHeight), room.name, EditorStyles.centeredGreyMiniLabel);
        if (room.IsValid) DrawMap(new Rect(area.x + 3f, area.y + 3f, area.width - 6f, PictureHeight - 4f), room);
    }

    static void DrawMap(Rect area, RoomStamp room)
    {
        var shape = room.shape;
        float cell = Mathf.Min(area.width / shape.width, area.height / shape.height);
        var corner = new Vector2(area.center.x - shape.width * cell * 0.5f, area.center.y + shape.height * cell * 0.5f); // bottom left
        Rect Cells(int x, int y, int width = 1, int height = 1) => new(corner.x + x * cell, corner.y - (y + height) * cell, width * cell, height * cell);

        EditorGUI.DrawRect(Cells(0, 0, shape.width, shape.height), new Color(room.editorColor.r, room.editorColor.g, room.editorColor.b, 0.3f));
        for (int y = 0; y < shape.height; y++)
            for (int x = 0; x < shape.width; x++)
                if (shape.Get(x, y) is var type and not CellType.Floor) EditorGUI.DrawRect(Cells(x, y), FloorLayoutPainter.CellColor(type));
        foreach (var piece in shape.furniture) FurniturePicture.Draw(piece, new Vector2(corner.x + piece.Center.x * cell, corner.y - piece.Center.y * cell), cell, 1f);
        foreach (var desk in shape.desks) EditorGUI.DrawRect(Cells(desk.x, desk.y), FloorLayoutPainter.DeskColor);
        foreach (var spawn in shape.spawns)
            if (spawn.kind == SpawnKind.Vent) EditorGUI.DrawRect(Cells(spawn.cell.x, spawn.cell.y), FloorLayoutPainter.SpawnColor(spawn.kind));
        if (!room.HasWallSpawns) return;
        foreach (var spawn in room.wallSpawns) // a thin line under the room, where the outer wall is
        {
            var at = Cells(spawn.cell.x, 0, Mathf.Max(1, spawn.width));
            EditorGUI.DrawRect(new Rect(at.x, corner.y - 2f, at.width, 4f), FloorLayoutPainter.SpawnColor(spawn.kind));
        }
    }
}
