using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The controls around a painted floor in <see cref="SpecialFloorEditor"/>: brushes and what they place, zones, the rooms on the floor and the
/// pattern of the selected spawn. The grid itself is <see cref="FloorLayoutPainter"/>. Every change goes through Undo of the owner asset.
/// </summary>
public class FloorLayoutTools
{
    const int BrushesPerRow = 7;
    const float RoomRowWidth = 420f;

    readonly FloorLayoutPainter painter;
    readonly FurniturePalette palette = new();
    readonly Object owner;

    /// <param name="owner">The asset that holds the layout.</param>
    public FloorLayoutTools(FloorLayoutPainter painter, Object owner)
    {
        this.painter = painter;
        this.owner = owner;
        painter.Changing = () => Undo.RecordObject(owner, "Paint special floor");
    }

    // ---------- Brushes (above the grid) ----------

    /// <param name="width">Space for the furniture pictures.</param>
    public void DrawBrushes(float width)
    {
        for (int i = 0; i < FloorLayoutPainter.Brushes.Length; i += BrushesPerRow)
            using (new EditorGUILayout.HorizontalScope())
                foreach (var (brush, label, tip) in FloorLayoutPainter.Brushes.Skip(i).Take(BrushesPerRow))
                {
                    var old = GUI.backgroundColor;
                    if (SpawnOf(brush) is { } kind) GUI.backgroundColor = FloorLayoutPainter.SpawnColor(kind);
                    if (GUILayout.Toggle(painter.Brush == brush, new GUIContent(label, tip), EditorStyles.miniButton)) painter.Brush = brush;
                    GUI.backgroundColor = old;
                }
        if (painter.Brush == LayoutBrush.Room) DrawRoomBrush();
        if (painter.Brush == LayoutBrush.Furniture) palette.Draw(painter, width);
        if (painter.HasGhost && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.R && !EditorGUIUtility.editingTextField)
        {
            painter.Turn();
            Event.current.Use();
        }
    }

    static SpawnKind? SpawnOf(LayoutBrush brush) => brush switch
    {
        LayoutBrush.Door => SpawnKind.Door,
        LayoutBrush.Elevator => SpawnKind.Elevator,
        LayoutBrush.Window => SpawnKind.Window,
        LayoutBrush.Vent => SpawnKind.Vent,
        _ => null,
    };

    void DrawRoomBrush()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            painter.RoomStamp = (RoomStamp)EditorGUILayout.ObjectField(painter.RoomStamp, typeof(RoomStamp), false);
            painter.RoomMirrored = GUILayout.Toggle(painter.RoomMirrored, new GUIContent("Flip ↔", "Flip left-right"), EditorStyles.miniButton);
            painter.RoomUpsideDown = GUILayout.Toggle(painter.RoomUpsideDown, new GUIContent("Flip ↕", "Flip top-bottom"), EditorStyles.miniButton);
            if (GUILayout.Button(new GUIContent($"Turn (R) {painter.RoomQuarterTurns * 90}°", "Turn 90 degrees"), EditorStyles.miniButton)) painter.Turn();
        }
        if (painter.RoomStamp == null)
            EditorGUILayout.HelpBox("Pick a Room Stamp, then click the grid (click = bottom-left corner).", MessageType.None);
        else if (painter.RoomStamp.HasWallSpawns && painter.RoomQuarterTurns != 0)
            EditorGUILayout.HelpBox("Turned, this room's doors / elevators / windows are not placed (its wall row must face the top or bottom wall).", MessageType.Info);
    }

    // ---------- Details (below the grid) ----------

    public void DrawDetails(FloorLayout layout, FloorSettings template, TowerRules rules)
    {
        DrawSpawn(layout, template, rules);
        EditorGUILayout.Space(8);
        DrawZones(layout);
        EditorGUILayout.Space(8);
        DrawRooms(layout);
    }

    void DrawZones(FloorLayout layout)
    {
        EditorGUILayout.LabelField($"Size {layout.width} x {layout.height}", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        int zones = EditorGUILayout.IntSlider(new GUIContent("Zones", "Zones split the columns between the entrance and the exit."), layout.zoneCount, 1, 6);
        int clear = EditorGUILayout.IntSlider(new GUIContent("Clear columns", "Columns next to the entrance and the exit that belong to no zone."),
            layout.clearColumns, 2, Mathf.Max(2, layout.width / 3));
        if (!EditorGUI.EndChangeCheck()) return;
        Undo.RecordObject(owner, "Edit floor zones");
        layout.zoneCount = zones;
        layout.clearColumns = clear;
        EditorUtility.SetDirty(owner);
    }

    void DrawRooms(FloorLayout layout)
    {
        EditorGUILayout.LabelField("Rooms", EditorStyles.boldLabel);
        if (layout.rooms == null || layout.rooms.Count == 0)
        {
            EditorGUILayout.LabelField("No rooms on this floor. The Room brush places one.", EditorStyles.miniLabel);
            return;
        }
        for (int i = 0; i < layout.rooms.Count; i++)
        {
            var room = layout.rooms[i];
            using (new EditorGUILayout.HorizontalScope(GUILayout.MaxWidth(RoomRowWidth)))
            {
                var swatch = GUILayoutUtility.GetRect(10, 14, GUILayout.Width(10));
                EditorGUI.DrawRect(swatch, room.stamp != null ? room.stamp.editorColor : Color.gray);
                EditorGUILayout.LabelField($"{room.Name}  ({room.origin.x},{room.origin.y})", GUILayout.MinWidth(60));
                if (!GUILayout.Button(new GUIContent("Remove", "Remove the room and its walls, glass, desks and vents"), EditorStyles.miniButton, GUILayout.Width(56))) continue;
                Undo.RecordObject(owner, "Remove room");
                layout.RemoveRoom(i);
                painter.SelectedSpawn = -1;
                EditorUtility.SetDirty(owner);
                GUIUtility.ExitGUI();
            }
        }
    }

    void DrawSpawn(FloorLayout layout, FloorSettings template, TowerRules rules)
    {
        int index = painter.SelectedSpawn;
        if (index < 0 || index >= layout.spawns.Count)
        {
            EditorGUILayout.HelpBox("Select brush: click a door or a vent to choose its pattern.\nDoor / Elevator / Window go in outer walls, Vent inside.", MessageType.None);
            return;
        }

        var spawn = layout.spawns[index];
        EditorGUILayout.LabelField($"Spawn {index}: {spawn.kind} ({spawn.side})", EditorStyles.boldLabel);

        // The floor type's own list, or every pattern in the tower when that list is empty.
        bool ownList = template.allowedPatterns != null && template.allowedPatterns.Length > 0;
        var choices = new List<PatternDefinition> { null };
        choices.AddRange((ownList ? template.allowedPatterns : rules.patterns.ToArray()).Where(p => p != null).Distinct());
        var current = spawn.FindPattern(rules);
        if (!choices.Contains(current)) choices.Add(current); // picked earlier, not allowed here any more

        EditorGUI.BeginChangeCheck();
        int picked = EditorGUILayout.Popup("Pattern", choices.IndexOf(current), choices.Select(p => p != null ? p.name : "(none)").ToArray());
        var pattern = choices[picked];
        bool random = EditorGUILayout.Toggle("Random start delay", spawn.startDelay < 0f);
        float delay = random ? -1f : EditorGUILayout.FloatField("Start delay (s)", Mathf.Max(0f, spawn.startDelay));
        int partner = -1;
        if (pattern != null && pattern.placement == PatternPlacement.Pair)
        {
            var others = FloorLayoutPainter.PartnerCandidates(layout, index);
            var labels = others.Select(o => $"{o}: {layout.spawns[o].kind} ({layout.spawns[o].side})").Prepend("(none)").ToArray();
            int at = EditorGUILayout.Popup("Partner", others.IndexOf(spawn.partnerIndex) + 1, labels);
            partner = at > 0 ? others[at - 1] : -1;
        }
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(owner, "Edit spawn");
            spawn.SetPattern(pattern);
            spawn.startDelay = delay;
            spawn.partnerIndex = partner;
            EditorUtility.SetDirty(owner);
        }

        if (pattern != null)
        {
            EditorGUILayout.LabelField($"cost {pattern.cost}   density {pattern.density}   {pattern.placement}", EditorStyles.miniLabel);
            if (!template.Allows(pattern))
                EditorGUILayout.HelpBox($"{pattern.name} is not allowed on {template.name}. It still plays here.", MessageType.Warning);
            if (pattern.placement == PatternPlacement.Vent && spawn.kind != SpawnKind.Vent ||
                pattern.placement == PatternPlacement.Wall && spawn.kind == SpawnKind.Vent)
                EditorGUILayout.HelpBox($"{pattern.name} is meant for a {pattern.placement} spawn.", MessageType.Info);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button(new GUIContent($"Choose patterns for {template.name}",
                    "Opens the floor type. Its Allowed patterns list is what this Pattern list offers."), EditorStyles.miniButton))
                EditorUtility.OpenPropertyEditor(template); // its own window, so pattern assets can be dragged in from the Project
            if (!GUILayout.Button("Delete spawn", EditorStyles.miniButton, GUILayout.Width(90))) return;
            Undo.RecordObject(owner, "Delete spawn");
            layout.RemoveSpawn(index);
            painter.SelectedSpawn = -1;
            EditorUtility.SetDirty(owner);
        }
    }
}
