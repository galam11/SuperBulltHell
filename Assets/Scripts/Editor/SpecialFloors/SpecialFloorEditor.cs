using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector for <see cref="SpecialFloor"/> (also shown inside the Special Floors window): opening words, parts from a menu of every
/// <see cref="FloorPart"/> in the project, and the floor itself, previewed or painted with the Tower Builder's painter.
/// </summary>
[CustomEditor(typeof(SpecialFloor))]
public class SpecialFloorEditor : Editor
{
    const float MaxCellSize = 26f;
    /// <summary>The list on the left of the Special Floors window, and margins.</summary>
    const float PaletteMargin = 250f;
    const int PreviewFloorNumber = 5;

    readonly FloorLayoutPainter painter = new();
    readonly FurniturePalette palette = new();
    int previewSeed = 1;
    GeneratedFloor preview;
    string previewState = "";

    SpecialFloor Floor => (SpecialFloor)target;

    public override bool RequiresConstantRepaint() => painter.HasGhost; // the ghost follows the mouse

    void OnEnable() => painter.Changing = () => Undo.RecordObject(Floor, "Paint special floor");

    public override void OnInspectorGUI()
    {
        DrawSummary();
        serializedObject.Update();
        Title("Start");
        Fields("title", "openingLine", "titleSeconds");
        Title("What happens here");
        PartListGUI.Draw(serializedObject.FindProperty("parts"), typeof(FloorPart), "Part", "Add part");
        Title("Zombies");
        Fields("zombies", "hordeSpeedsUp");
        Title("The floor");
        Fields("template", "environment", "handMade");
        serializedObject.ApplyModifiedProperties();
        DrawFloor();
    }

    void DrawSummary()
    {
        var lines = Floor.parts.Select(part => part == null ? "Missing class" : part.Describe() + (part.HoldsExit ? "  (stairwell closed until done)" : ""));
        string summary = string.Join("\n", lines);
        EditorGUILayout.HelpBox(summary == "" ? "Nothing special happens here yet. Add a part." : summary, MessageType.Info);
        foreach (var boss in Floor.parts.OfType<BossPart>())
            if (boss.prefab == null) EditorGUILayout.HelpBox($"{boss.name} has no prefab, so it does not appear.", MessageType.Warning);
        using (new EditorGUI.DisabledScope(Application.isPlaying))
            if (GUILayout.Button(new GUIContent("Play this floor", "Starts the Game scene on this floor alone."), GUILayout.Width(110))) Play();
    }

    void Play()
    {
        if (FindFirstObjectByType<LevelGenerator>() == null)
        {
            EditorUtility.DisplayDialog("Play this floor", "Open the Game scene first (SuperBulltHell > Open Game Scene).", "OK");
            return;
        }
        AssetDatabase.SaveAssets();
        DevStartFloor.Request(Floor);
        EditorApplication.EnterPlaymode();
    }

    // ---------- The floor ----------

    void DrawFloor()
    {
        if (Floor.template == null)
        {
            EditorGUILayout.HelpBox("Pick a template: it gives the size and the rooms.", MessageType.Info);
            return;
        }
        if (!Floor.handMade)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Random every run. An example:", GUILayout.Width(190));
                if (GUILayout.Button("Another", GUILayout.Width(70))) previewSeed++;
            }
            UpdatePreview();
            DrawGrid(FloorLayout.FromGenerated(preview, Floor.template), false);
            return;
        }
        DrawStartingPoints();
        if (!Floor.HasLayout) return;
        DrawBrushes();
        UpdatePreview();
        if (preview.SafePath == null)
            EditorGUILayout.HelpBox("No safe path from IN to OUT. The floor still plays.", MessageType.Warning);
        if (DrawGrid(Floor.layout, true))
        {
            EditorUtility.SetDirty(Floor);
            Repaint();
        }
        DrawSelectedSpawn();
    }

    void DrawStartingPoints()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            bool empty = GUILayout.Button("Start empty", GUILayout.Width(110));
            bool random = GUILayout.Button(new GUIContent("Start from random", "A random floor of the template, to change by hand."), GUILayout.Width(130));
            if (!empty && !random) return;
            if (Floor.layout.IsValid &&
                !EditorUtility.DisplayDialog("Replace floor", "Replace the painted floor? (Undo works)", "Replace", "Cancel")) return;
            Undo.RecordObject(Floor, "New special floor layout");
            var template = Floor.template;
            Floor.layout = empty
                ? FloorLayout.Empty(template.width, template.height, template.zoneCount, template.clearColumns)
                : FloorLayout.FromGenerated(FloorPipeline.Generate(PreviewFloorNumber, Random.Range(1, 999999), template, Run, Rules, null, !Floor.zombies), template);
            painter.SelectedSpawn = -1;
            EditorUtility.SetDirty(Floor);
        }
    }

    void DrawBrushes()
    {
        const int perRow = 6;
        for (int i = 0; i < FloorLayoutPainter.Brushes.Length; i += perRow)
            using (new EditorGUILayout.HorizontalScope())
                foreach (var (brush, label, tip) in FloorLayoutPainter.Brushes.Skip(i).Take(perRow))
                    if (GUILayout.Toggle(painter.Brush == brush, new GUIContent(label, tip), EditorStyles.miniButton)) painter.Brush = brush;
        if (painter.Brush == LayoutBrush.Room)
            painter.RoomStamp = (RoomStamp)EditorGUILayout.ObjectField("Room", painter.RoomStamp, typeof(RoomStamp), false);
        if (painter.Brush == LayoutBrush.Furniture) palette.Draw(painter, EditorGUIUtility.currentViewWidth - PaletteMargin);
        if (painter.HasGhost && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.R && !EditorGUIUtility.editingTextField)
        {
            painter.Turn();
            Event.current.Use();
        }
    }

    bool DrawGrid(FloorLayout layout, bool editable)
    {
        // As wide as there is room for: the painter picks the cell size that fits.
        var area = GUILayoutUtility.GetRect(10f, MaxCellSize * layout.height, GUILayout.ExpandWidth(true));
        bool changed = painter.OnGUI(area, layout, preview, editable);
        painter.EndEvent();
        return changed;
    }

    void DrawSelectedSpawn()
    {
        int index = painter.SelectedSpawn;
        if (index < 0 || index >= Floor.layout.spawns.Count)
        {
            EditorGUILayout.LabelField("Select brush: click a door or a vent to choose its pattern.", EditorStyles.miniLabel);
            return;
        }
        var spawn = Floor.layout.spawns[index];
        EditorGUILayout.LabelField($"{spawn.kind} ({spawn.side})", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        var pattern = (PatternDefinition)EditorGUILayout.ObjectField("Pattern", spawn.hordePattern, typeof(PatternDefinition), false);
        float delay = EditorGUILayout.FloatField(new GUIContent("Start delay", "Game seconds. Negative = random."), spawn.startDelay);
        int partner = -1;
        if (pattern != null && pattern.placement == PatternPlacement.Pair)
        {
            var others = FloorLayoutPainter.PartnerCandidates(Floor.layout, index);
            var labels = others.Select(o => $"{o}: {Floor.layout.spawns[o].kind} ({Floor.layout.spawns[o].side})").Prepend("(none)").ToArray();
            int picked = EditorGUILayout.Popup("Partner", others.IndexOf(spawn.partnerIndex) + 1, labels);
            partner = picked > 0 ? others[picked - 1] : -1;
        }
        if (!EditorGUI.EndChangeCheck()) return;
        Undo.RecordObject(Floor, "Edit spawn");
        spawn.SetPattern(pattern);
        spawn.startDelay = delay;
        spawn.partnerIndex = partner;
        EditorUtility.SetDirty(Floor);
    }

    /// <summary>Built again only when something changed: this Inspector repaints all the time.</summary>
    void UpdatePreview()
    {
        string state = previewSeed + EditorJsonUtility.ToJson(Floor) + EditorJsonUtility.ToJson(Floor.template);
        if (preview != null && (state == previewState || Event.current.type != EventType.Layout)) return;
        previewState = state;
        preview = TowerPipeline.Generate(Floor, PreviewFloorNumber, previewSeed, Floor.template, Run, Rules);
    }

    static RunSettings Run => AssetDatabase.LoadAssetAtPath<RunSettings>("Assets/Settings/Game/RunSettings.asset");
    static TowerRules Rules => AssetDatabase.LoadAssetAtPath<TowerAsset>("Assets/Settings/Game/Tower.asset").rules;

    static void Title(string text)
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }

    void Fields(params string[] names)
    {
        foreach (string field in names) EditorGUILayout.PropertyField(serializedObject.FindProperty(field));
    }
}
