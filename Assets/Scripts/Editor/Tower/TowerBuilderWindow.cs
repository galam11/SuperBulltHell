using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// The Tower Builder (SuperBulltHell > Tower Builder). One window over one <see cref="TowerAsset"/>:
///   Structure side panel (collapsible) - ordered sections, each a procedural template (FloorSettings) and a floor count;
///   Floor list - every floor 1..N;
///   Selected floor - random or one of the special floors, a preview, and play from it.
/// Floors are only looked at here. Painting happens in the Special Floors window (<see cref="SpecialFloorsWindow"/>).
/// All changes go through Undo and mark the asset dirty.
/// </summary>
public class TowerBuilderWindow : EditorWindow
{
    const string TowerPrefKey = "SuperBulltHell.TowerBuilder.Tower";
    public static readonly GUIContent GraphTitle = new("Density per floor", "Bars: pattern density that really gets placed " +
        "(average of 10 random floors). Line: the most that fits. * = special floor.");

    const float StructureWidth = 360f;
    const float ListWidth = 170f;

    [SerializeField] TowerAsset tower;
    [SerializeField] RunSettings runSettings;
    [SerializeField] bool showStructure = true;
    [SerializeField] int structureTab;
    [SerializeField] int selectedFloor = 1;
    [SerializeField] Vector2 floorListScroll;
    [SerializeField] Vector2 structureScroll;

    readonly Dictionary<int, int> previewSeeds = new();
    readonly FloorLayoutPainter painter = new();
    readonly TowerDensityGraph densityGraph = new();
    ReorderableList sectionList;
    TowerRulesGUI rulesGUI;
    SerializedObject serializedTower;
    GeneratedFloor preview;
    FloorLayout previewLayout;
    SpecialFloor[] specialFloors;
    GUIContent[] floorChoices;

    [MenuItem("SuperBulltHell/Tower Builder")]
    public static void Open() => Open(null);

    public static void Open(TowerAsset asset)
    {
        var window = GetWindow<TowerBuilderWindow>("Tower Builder");
        window.minSize = new Vector2(900f, 480f);
        if (asset != null) window.SetTower(asset);
        window.Show();
    }

    void OnEnable()
    {
        if (tower == null)
        {
            string path = AssetDatabase.GUIDToAssetPath(EditorPrefs.GetString(TowerPrefKey, ""));
            if (!string.IsNullOrEmpty(path)) tower = AssetDatabase.LoadAssetAtPath<TowerAsset>(path);
        }
        runSettings ??= FindFirst<RunSettings>();
        FindSpecialFloors();
        Undo.undoRedoPerformed += OnUndoRedo;
    }

    void OnDisable() => Undo.undoRedoPerformed -= OnUndoRedo;

    void OnProjectChange()
    {
        FindSpecialFloors();
        Repaint();
    }

    void FindSpecialFloors()
    {
        specialFloors = AssetDatabase.FindAssets("t:SpecialFloor")
            .Select(guid => AssetDatabase.LoadAssetAtPath<SpecialFloor>(AssetDatabase.GUIDToAssetPath(guid))).OrderBy(floor => floor.name).ToArray();
        floorChoices = specialFloors.Select(floor => new GUIContent(floor.name)).Prepend(new GUIContent("Random")).ToArray();
    }

    void OnUndoRedo()
    {
        serializedTower?.Update();
        Repaint();
    }

    void SetTower(TowerAsset asset)
    {
        tower = asset;
        sectionList = null;
        rulesGUI = null;
        serializedTower = null;
        if (tower != null)
            EditorPrefs.SetString(TowerPrefKey, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(tower)));
    }

    static T FindFirst<T>() where T : Object
    {
        foreach (var guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null) return asset;
        }
        return null;
    }

    // ---------- Header ----------

    void OnGUI()
    {
        DrawHeader();
        if (tower == null)
        {
            EditorGUILayout.HelpBox("Pick a Tower asset, or create one.", MessageType.Info);
            if (GUILayout.Button("Create Tower asset", GUILayout.Width(180))) CreateTower();
            return;
        }

        if (serializedTower == null || serializedTower.targetObject != tower)
        {
            serializedTower = new SerializedObject(tower);
            sectionList = null;
            rulesGUI = null;
        }
        serializedTower.Update();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (showStructure)
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(StructureWidth)))
                    DrawStructure();
                var line = GUILayoutUtility.GetRect(1f, 1f, GUILayout.Width(1f), GUILayout.ExpandHeight(true));
                EditorGUI.DrawRect(line, new Color(0f, 0f, 0f, 0.35f));
            }
            DrawFloors();
        }

        painter.EndEvent();
    }

    void DrawHeader()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            EditorGUI.BeginChangeCheck();
            showStructure = GUILayout.Toggle(showStructure, "Structure", EditorStyles.toolbarButton, GUILayout.Width(70));
            var picked = (TowerAsset)EditorGUILayout.ObjectField(tower, typeof(TowerAsset), false, GUILayout.Width(220));
            if (EditorGUI.EndChangeCheck()) SetTower(picked);
            GUILayout.Space(8);
            GUILayout.Label("Run", GUILayout.Width(28));
            runSettings = (RunSettings)EditorGUILayout.ObjectField(runSettings, typeof(RunSettings), false, GUILayout.Width(150));
            GUILayout.FlexibleSpace();
            if (tower != null) DrawSceneLink();
        }
    }

    /// <summary>Shows whether the open scene's LevelGenerator plays this tower, with a button to assign it.</summary>
    void DrawSceneLink()
    {
        var level = Object.FindFirstObjectByType<LevelGenerator>();
        if (level == null)
        {
            GUILayout.Label("No LevelGenerator in the open scene", EditorStyles.miniLabel);
            return;
        }
        if (level.Tower == tower)
        {
            GUILayout.Label("Scene plays this tower", EditorStyles.miniLabel);
            return;
        }
        if (GUILayout.Button("Use in scene", EditorStyles.toolbarButton, GUILayout.Width(90)))
        {
            var so = new SerializedObject(level);
            so.FindProperty("tower").objectReferenceValue = tower;
            so.ApplyModifiedProperties();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(level.gameObject.scene);
        }
    }

    void CreateTower()
    {
        string path = EditorUtility.SaveFilePanelInProject("New Tower", "Tower", "asset", "Save the tower asset",
            "Assets/Settings/Game");
        if (string.IsNullOrEmpty(path)) return;
        var asset = CreateInstance<TowerAsset>();
        var template = FindFirst<FloorSettings>();
        asset.sections.Add(new TowerSection { name = "Offices", template = template, floorCount = 5 });
        HordePatternBuilder.AddAllTo(asset);
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        SetTower(asset);
    }

    // ---------- Structure panel ----------

    void DrawStructure()
    {
        structureTab = GUILayout.Toolbar(structureTab, new[] { "Structure", "Difficulty & patterns" });
        EditorGUILayout.LabelField(GraphTitle, EditorStyles.boldLabel);
        if (densityGraph.Draw(tower, runSettings, 110f)) Repaint();

        structureScroll = EditorGUILayout.BeginScrollView(structureScroll);
        if (structureTab == 1)
        {
            rulesGUI ??= new TowerRulesGUI(serializedTower);
            rulesGUI.Draw();
            serializedTower.ApplyModifiedProperties();
            EditorGUILayout.EndScrollView();
            return;
        }
        sectionList ??= BuildSectionList();
        sectionList.DoLayoutList();
        serializedTower.ApplyModifiedProperties();

        EditorGUILayout.LabelField($"Total: {tower.TotalFloors} floors", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Special floors stay on their floor number when counts or order change. " +
                                "Last floor ends the run (ESCAPED).", MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    ReorderableList BuildSectionList()
    {
        var property = serializedTower.FindProperty("sections");
        var list = new ReorderableList(serializedTower, property, true, true, true, true)
        {
            elementHeight = EditorGUIUtility.singleLineHeight * 4 + 16,
            drawHeaderCallback = r => EditorGUI.LabelField(r, "Structure  (top = first floors)"),
        };
        list.onAddCallback = l =>
        {
            int i = property.arraySize;
            property.InsertArrayElementAtIndex(i);
            var element = property.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("name").stringValue = $"Section {i + 1}";
            element.FindPropertyRelative("floorCount").intValue = 5;
            if (i == 0) element.FindPropertyRelative("template").objectReferenceValue = FindFirst<FloorSettings>();
        };
        list.drawElementCallback = (rect, index, active, focused) =>
        {
            var element = property.GetArrayElementAtIndex(index);
            float line = EditorGUIUtility.singleLineHeight;
            var row1 = new Rect(rect.x, rect.y + 4, rect.width, line);
            var row2 = new Rect(rect.x, rect.y + 6 + line, rect.width, line);
            var row3 = new Rect(rect.x, rect.y + 8 + line * 2, rect.width, line);

            int first = tower.FirstFloorOf(index);
            int count = Mathf.Max(1, element.FindPropertyRelative("floorCount").intValue);
            var template = element.FindPropertyRelative("template").objectReferenceValue as FloorSettings;
            string range = count == 1 ? $"Floor {first}" : $"Floors {first}-{first + count - 1}";

            float nameWidth = Mathf.Min(120f, row1.width * 0.4f);
            EditorGUI.PropertyField(new Rect(row1.x, row1.y, nameWidth, line), element.FindPropertyRelative("name"), GUIContent.none);
            EditorGUI.PropertyField(new Rect(row1.x + nameWidth + 4, row1.y, row1.width - nameWidth - 4, line),
                element.FindPropertyRelative("template"), GUIContent.none);

            EditorGUI.LabelField(new Rect(row2.x, row2.y, 50, line), "Floors");
            var countProp = element.FindPropertyRelative("floorCount");
            if (GUI.Button(new Rect(row2.x + 50, row2.y, 22, line), "-")) countProp.intValue = Mathf.Max(1, countProp.intValue - 1);
            countProp.intValue = Mathf.Max(1, EditorGUI.IntField(new Rect(row2.x + 74, row2.y, 40, line), countProp.intValue));
            if (GUI.Button(new Rect(row2.x + 116, row2.y, 22, line), "+")) countProp.intValue++;
            if (template == null) range += "  (no template: fallback)";
            EditorGUI.LabelField(new Rect(row2.x + 144, row2.y, row2.width - 144, line), range,
                template == null ? EditorStyles.boldLabel : EditorStyles.miniLabel);

            // How much more (or less) these floors hold than the tower's own rules give them.
            var row4 = new Rect(rect.x, rect.y + 10 + line * 3, rect.width, line);
            float half = row4.width * 0.5f;
            EditorGUI.LabelField(new Rect(row4.x, row4.y, 80, line), new GUIContent("Extra density",
                "Added to the density cap per zone on these floors: more patterns fit. May be negative."));
            EditorGUI.PropertyField(new Rect(row4.x + 84, row4.y, 40, line), element.FindPropertyRelative("extraDensity"), GUIContent.none);
            EditorGUI.LabelField(new Rect(row4.x + half, row4.y, 80, line), new GUIContent("Extra budget",
                "Added to the director's budget on these floors. Raise it with the density when a floor is not full. May be negative."));
            EditorGUI.PropertyField(new Rect(row4.x + half + 84, row4.y, 40, line), element.FindPropertyRelative("extraBudget"), GUIContent.none);

            // Look: the section's own prefab set, else the template's.
            var lookProp = element.FindPropertyRelative("environmentOverride");
            EditorGUI.LabelField(new Rect(row3.x, row3.y, 50, line), new GUIContent("Look",
                "Prefab set for this section's floors. Empty = the template's look (or the scene default)."));
            float lookWidth = row3.width - 50;
            EditorGUI.PropertyField(new Rect(row3.x + 50, row3.y, lookWidth * 0.55f, line), lookProp, GUIContent.none);
            if (lookProp.objectReferenceValue == null)
            {
                var inherited = template != null ? template.environment : null;
                EditorGUI.LabelField(new Rect(row3.x + 54 + lookWidth * 0.55f, row3.y, lookWidth * 0.45f - 4, line),
                    inherited != null ? $"from template: {inherited.name}" : "scene default", EditorStyles.miniLabel);
            }
        };
        return list;
    }

    // ---------- Floor list and selected floor ----------

    void DrawFloors()
    {
        int total = tower.TotalFloors;
        if (total == 0)
        {
            EditorGUILayout.HelpBox("The tower has no floors. Add a section in the Structure panel.", MessageType.Info);
            return;
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            DrawFloorList(total);
            using (new EditorGUILayout.VerticalScope())
                DrawSelectedFloor();
        }
    }

    void DrawFloorList(int total)
    {
        using var scroll = new EditorGUILayout.ScrollViewScope(floorListScroll, false, false,
            GUIStyle.none, GUI.skin.verticalScrollbar, GUI.skin.scrollView, GUILayout.Width(ListWidth));
        floorListScroll = scroll.scrollPosition;

        int lastSection = -1;
        for (int floor = 1; floor <= total; floor++)
        {
            int sectionIndex = tower.SectionIndexFor(floor);
            if (sectionIndex != lastSection)
            {
                lastSection = sectionIndex;
                EditorGUILayout.LabelField(tower.sections[sectionIndex].name, EditorStyles.boldLabel);
            }
            FloorRow(floor, tower.SpecialAt(floor));
        }

        bool header = false;
        foreach (var slot in tower.specialFloors)
        {
            if (slot.floorNumber <= total || slot.floor == null) continue;
            if (!header)
            {
                EditorGUILayout.LabelField("Past the end (not played)", EditorStyles.boldLabel);
                header = true;
            }
            FloorRow(slot.floorNumber, slot.floor);
        }
    }

    void FloorRow(int floor, SpecialFloor special)
    {
        string label = $"{floor,3}  {(special != null ? special.name : "random")}";
        var style = new GUIStyle(EditorStyles.label) { fontStyle = special != null ? FontStyle.Bold : FontStyle.Normal };
        bool selected = floor == selectedFloor;
        var rect = GUILayoutUtility.GetRect(new GUIContent(label), style);
        if (selected) EditorGUI.DrawRect(rect, new Color(0.24f, 0.48f, 0.9f, 0.45f));
        if (GUI.Button(rect, label, style))
        {
            selectedFloor = floor;
            GUI.FocusControl(null);
        }
    }

    void DrawSelectedFloor()
    {
        if (runSettings == null)
        {
            EditorGUILayout.HelpBox("Assign Run settings in the toolbar.", MessageType.Warning);
            return;
        }

        int floor = selectedFloor;
        var section = tower.SectionFor(floor);
        var special = tower.SpecialAt(floor);
        EditorGUILayout.LabelField($"Floor {floor}   {(section != null ? section.name : "past the end")}", EditorStyles.boldLabel);
        DrawFloorChoice(floor, special);

        if (tower.TemplateFor(floor) == null)
        {
            EditorGUILayout.HelpBox("This floor has no template.", MessageType.Warning);
            return;
        }
        if (special == null || !special.HasLayout) DrawSeed(floor);
        if (Event.current.type == EventType.Layout || preview == null) UpdatePreview(floor);
        if (special == null) DrawMakeSpecial(floor, section);
        DrawStatus(preview);
        var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        painter.OnGUI(area, previewLayout, preview, false);
    }

    /// <summary>What this floor is: random, or one of the special floors in the project.</summary>
    void DrawFloorChoice(int floor, SpecialFloor special)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("This floor is", GUILayout.Width(80));
            // A new asset can be on the floor before the project change event arrives.
            if (special != null && !specialFloors.Contains(special)) FindSpecialFloors();
            int current = System.Array.IndexOf(specialFloors, special) + 1;
            int picked = EditorGUILayout.Popup(current, floorChoices, GUILayout.Width(200));
            if (picked != current) SetSpecial(floor, picked > 0 ? specialFloors[picked - 1] : null);
            if (special != null && GUILayout.Button(new GUIContent("Edit", "Opens it in Special Floors"), GUILayout.Width(50))) SpecialFloorsWindow.Open(special);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Play from here", GUILayout.Width(110))) PlayFrom(floor);
        }
    }

    void SetSpecial(int floor, SpecialFloor special)
    {
        Undo.RecordObject(tower, special != null ? "Pick special floor" : "Make floor random");
        tower.SetSpecial(floor, special);
        EditorUtility.SetDirty(tower);
        GUIUtility.ExitGUI(); // the rest of this window is drawn for what the floor was
    }

    int SeedOf(int floor) => previewSeeds.TryGetValue(floor, out int seed) ? seed : 1000 + floor * 7919;

    void DrawSeed(int floor)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("Random every run. Preview seed", GUILayout.Width(200));
            previewSeeds[floor] = EditorGUILayout.IntField(SeedOf(floor), GUILayout.Width(80));
            if (GUILayout.Button("Another", GUILayout.Width(70))) previewSeeds[floor] = Random.Range(1, 999999);
        }
    }

    void UpdatePreview(int floor)
    {
        var template = tower.TemplateFor(floor);
        preview = TowerPipeline.Generate(tower, floor, SeedOf(floor), template, runSettings);
        previewLayout = FloorLayout.FromGenerated(preview, template);
    }

    /// <summary>Keeps the random floor on screen: a new special floor with the same map, placed here and opened for editing.</summary>
    void DrawMakeSpecial(int floor, TowerSection section)
    {
        if (section == null || !GUILayout.Button(new GUIContent("Make special floor from this",
                "Keeps the floor you see: makes a special floor with this map and these hordes, puts it here and opens it for editing."), GUILayout.Width(200))) return;
        UpdatePreview(floor);
        var special = SpecialFloorPresets.CreateFrom(preview, section);
        FindSpecialFloors();
        SpecialFloorsWindow.Open(special);
        SetSpecial(floor, special);
    }

    void DrawStatus(GeneratedFloor floor)
    {
        if (floor == null) return;
        int patterns = floor.Director?.Picks.Count ?? 0;
        string budget = floor.Director != null ? $"   cost {floor.Director.Spent}   density {floor.Director.DensityUsed}/{floor.Director.DensityCap}" : "";
        if (!floor.NoZombies && floor.Grid != null && floor.Grid.SpawnPoints.Count == 0)
            EditorGUILayout.HelpBox("No spawn points: no zombies on this floor. Spawns come only from rooms: give the " +
                                    "template stamps with doors / elevators / windows / vents.", MessageType.Warning);
        if (floor.SafePath == null)
            EditorGUILayout.HelpBox("No safe path from IN to OUT (walls, glass, desks or danger zones block it). " +
                                    "The floor still plays.", MessageType.Warning);
        else
            EditorGUILayout.LabelField($"Safe path: {floor.SafePath.Count} cells   patterns {patterns}{budget}", EditorStyles.miniLabel);
    }

    // ---------- Play ----------

    void PlayFrom(int floor)
    {
        var level = Object.FindFirstObjectByType<LevelGenerator>();
        if (level == null)
        {
            EditorUtility.DisplayDialog("Play from here", "Open the Game scene first (SuperBulltHell > Open Game Scene).", "OK");
            return;
        }
        if (level.Tower != tower &&
            !EditorUtility.DisplayDialog("Play from here", "The open scene plays a different tower (or none). Play anyway?", "Play", "Cancel"))
            return;
        AssetDatabase.SaveAssets();
        DevStartFloor.Request(floor);
        EditorApplication.EnterPlaymode();
    }
}
