using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector for <see cref="SpecialFloor"/> (also shown inside the Special Floors window): opening words, parts from a menu of every
/// <see cref="FloorPart"/> in the project, and the floor itself, previewed or painted (<see cref="FloorLayoutPainter"/> + <see cref="FloorLayoutTools"/>).
/// </summary>
[CustomEditor(typeof(SpecialFloor))]
public class SpecialFloorEditor : Editor
{
    const float MaxCellSize = 26f;
    /// <summary>The list on the left of the Special Floors window, and margins.</summary>
    const float PaletteMargin = 250f;
    const int PreviewFloorNumber = 5;

    readonly FloorLayoutPainter painter = new();
    FloorLayoutTools tools;
    int previewSeed = 1;
    GeneratedFloor preview;
    static FloorLayout copied;
    string previewState = "";

    SpecialFloor Floor => (SpecialFloor)target;

    public override bool RequiresConstantRepaint() => painter.HasGhost; // the ghost follows the mouse

    void OnEnable() => tools = new FloorLayoutTools(painter, Floor);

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
        Fields("template", "environment", "music", "handMade");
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
        FloorObjectsStage.Save();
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
        DrawObjects();
        tools.DrawBrushes(EditorGUIUtility.currentViewWidth - PaletteMargin);
        UpdatePreview();
        if (preview.SafePath == null)
            EditorGUILayout.HelpBox("No safe path from IN to OUT. The floor still plays.", MessageType.Warning);
        if (DrawGrid(Floor.layout, true))
        {
            EditorUtility.SetDirty(Floor);
            Repaint();
        }
        tools.DrawDetails(Floor.layout, Floor.template, Rules);
    }

    /// <summary>People, items and everything that is not part of the map: placed in the Scene view.</summary>
    void DrawObjects()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button(new GUIContent("Place people, items and objects in the Scene",
                    "Opens this floor in the Scene view, as it looks in the game. Pick a thing in the palette there and click the floor."), GUILayout.Height(26f)))
                FloorObjectsStage.Open(Floor);
            int things = Floor.objects != null ? Floor.objects.transform.childCount : 0;
            GUILayout.Label(things == 0 ? "nothing placed yet" : $"{things} placed", EditorStyles.miniLabel, GUILayout.Width(110f));
        }
    }

    void DrawStartingPoints()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            bool empty = GUILayout.Button("Start empty", GUILayout.Width(110));
            bool random = GUILayout.Button(new GUIContent("Start from random", "A random floor of the template, to change by hand."), GUILayout.Width(130));
            using (new EditorGUI.DisabledScope(!Floor.layout.IsValid))
                if (GUILayout.Button(new GUIContent("Copy map", "To paste it on another special floor."), GUILayout.Width(80))) copied = Floor.layout.Clone();
            bool paste;
            using (new EditorGUI.DisabledScope(copied == null)) paste = GUILayout.Button("Paste map", GUILayout.Width(80));
            if (!empty && !random && !paste) return;
            if (Floor.layout.IsValid &&
                !EditorUtility.DisplayDialog("Replace floor", "Replace the painted floor? (Undo works)", "Replace", "Cancel")) return;
            Undo.RecordObject(Floor, "New special floor layout");
            var template = Floor.template;
            Floor.layout = paste ? copied.Clone() : empty
                ? FloorLayout.Empty(template.width, template.height, template.zoneCount, template.clearColumns)
                : FloorLayout.FromGenerated(FloorPipeline.Generate(PreviewFloorNumber, Random.Range(1, 999999), template, Run, Rules, null, !Floor.zombies), template);
            painter.SelectedSpawn = -1;
            EditorUtility.SetDirty(Floor);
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

    /// <summary>Built again only when something changed: this Inspector repaints all the time.</summary>
    void UpdatePreview()
    {
        string state = previewSeed + EditorJsonUtility.ToJson(Floor) + EditorJsonUtility.ToJson(Floor.template)
            + (Floor.objects != null ? AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(Floor.objects)).ToString() : "");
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
