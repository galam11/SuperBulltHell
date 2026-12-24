using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// The Tower Builder (SuperBulltHell > Tower Builder). One window over one <see cref="TowerAsset"/>:
///   Structure side panel (collapsible) - ordered sections, each a procedural template (FloorSettings) and a floor count;
///   Floor list - every floor 1..N;
///   Selected floor - preview a random floor, lock it (bake the preview), edit a locked floor in the grid,
///               regenerate or unlock it, and play from it.
/// All changes go through Undo and mark the asset dirty.
/// </summary>
public class TowerBuilderWindow : EditorWindow
{
    const string TowerPrefKey = "SuperBulltHell.TowerBuilder.Tower";
    public static readonly GUIContent GraphTitle = new("Density per floor", "Bars: pattern density that really gets placed " +
        "(average of 10 random floors). Line: the most that fits. * = locked floor.");

    const float StructureWidth = 360f;
    const float ListWidth = 170f;
    const float SidePanelWidth = 240f;

    [SerializeField] TowerAsset tower;
    [SerializeField] RunSettings runSettings;
    [SerializeField] bool showStructure = true;
    [SerializeField] int structureTab;
    [SerializeField] int selectedFloor = 1;
    [SerializeField] Vector2 floorListScroll;
    [SerializeField] Vector2 structureScroll;
    [SerializeField] Vector2 sideScroll;

    readonly Dictionary<int, int> previewSeeds = new();
    readonly FloorLayoutPainter painter = new();
    readonly FurniturePalette furniturePalette = new();
    readonly TowerDensityGraph densityGraph = new();
    ReorderableList sectionList;
    TowerRulesGUI rulesGUI;
    SerializedObject serializedTower;
    GeneratedFloor preview;
    FloorLayout previewLayout;
    static FloorLayout clipboard;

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
        painter.Changing = () => Undo.RecordObject(tower, "Edit floor");
        wantsMouseMove = true; // Room and Furniture brush hover preview
        Undo.undoRedoPerformed += OnUndoRedo;
    }

    void OnDisable() => Undo.undoRedoPerformed -= OnUndoRedo;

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
        if (Event.current.type == EventType.MouseMove && painter.HasGhost) Repaint();
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.R && painter.HasGhost
            && GUIUtility.keyboardControl == 0)
        {
            painter.Turn();
            Event.current.Use();
            Repaint();
        }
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
        int orphans = 0;
        foreach (var locked in tower.lockedFloors)
            if (locked.floorNumber > tower.TotalFloors) orphans++;
        if (orphans > 0)
            EditorGUILayout.HelpBox($"{orphans} locked floor(s) are past the end of the tower and are not played. " +
                                    "Add floors, or unlock them in the floor list.", MessageType.Warning);
        EditorGUILayout.HelpBox("Locks stay on their floor number when counts or order change. " +
                                "Last floor ends the run (ESCAPED).", MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    ReorderableList BuildSectionList()
    {
        var property = serializedTower.FindProperty("sections");
        var list = new ReorderableList(serializedTower, property, true, true, true, true)
        {
            elementHeight = EditorGUIUtility.singleLineHeight * 5 + 18,
            drawHeaderCallback = r => EditorGUI.LabelField(r, "Structure  (top = first floors)"),
        };
        list.onAddCallback = l =>
        {
            int i = property.arraySize;
            property.InsertArrayElementAtIndex(i);
            var element = property.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("name").stringValue = $"Section {i + 1}";
            element.FindPropertyRelative("floorCount").intValue = 5;
            element.FindPropertyRelative("special").objectReferenceValue = null;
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
            var specialProp = element.FindPropertyRelative("special");
            bool special = specialProp.objectReferenceValue != null;
            int count = special ? 1 : Mathf.Max(1, element.FindPropertyRelative("floorCount").intValue);
            var template = element.FindPropertyRelative("template").objectReferenceValue as FloorSettings;
            string range = count == 1 ? $"Floor {first}" : $"Floors {first}-{first + count - 1}";

            float nameWidth = Mathf.Min(120f, row1.width * 0.4f);
            EditorGUI.PropertyField(new Rect(row1.x, row1.y, nameWidth, line), element.FindPropertyRelative("name"), GUIContent.none);
            using (new EditorGUI.DisabledScope(special))
                EditorGUI.PropertyField(new Rect(row1.x + nameWidth + 4, row1.y, row1.width - nameWidth - 4, line),
                    element.FindPropertyRelative("template"), GUIContent.none);

            // One special floor (roof, safe zone, boss) in place of the template and the floor count.
            var row5 = new Rect(rect.x, rect.y + 12 + line * 4, rect.width, line);
            EditorGUI.LabelField(new Rect(row5.x, row5.y, 50, line), new GUIContent("Special",
                "Makes this section one special floor (roof, safe zone, boss). Make them in SuperBulltHell > Special Floors."));
            EditorGUI.PropertyField(new Rect(row5.x + 50, row5.y, row5.width - 104, line), specialProp, GUIContent.none);
            using (new EditorGUI.DisabledScope(!special))
                if (GUI.Button(new Rect(row5.xMax - 50, row5.y, 50, line), "Edit"))
                    SpecialFloorsWindow.Open((SpecialFloor)specialProp.objectReferenceValue);

            EditorGUI.LabelField(new Rect(row2.x, row2.y, 50, line), "Floors");
            var countProp = element.FindPropertyRelative("floorCount");
            using (new EditorGUI.DisabledScope(special))
            {
                if (GUI.Button(new Rect(row2.x + 50, row2.y, 22, line), "-")) countProp.intValue = Mathf.Max(1, countProp.intValue - 1);
                countProp.intValue = Mathf.Max(1, EditorGUI.IntField(new Rect(row2.x + 74, row2.y, 40, line), countProp.intValue));
                if (GUI.Button(new Rect(row2.x + 116, row2.y, 22, line), "+")) countProp.intValue++;
            }
            if (special) range += "  SPECIAL";
            else if (template == null) range += "  (no template: fallback)";
            EditorGUI.LabelField(new Rect(row2.x + 144, row2.y, row2.width - 144, line), range,
                template == null && !special ? EditorStyles.boldLabel : EditorStyles.miniLabel);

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
            FloorRow(floor, tower.FindLocked(floor) != null, tower.sections[sectionIndex].special);
        }

        bool header = false;
        foreach (var locked in tower.lockedFloors)
        {
            if (locked.floorNumber <= total) continue;
            if (!header)
            {
                EditorGUILayout.LabelField("Past the end (not played)", EditorStyles.boldLabel);
                header = true;
            }
            FloorRow(locked.floorNumber, true, null);
        }
    }

    void FloorRow(int floor, bool locked, SpecialFloor special)
    {
        string label = $"{floor,3}  {(special != null ? special.title : locked ? "LOCKED" : "random")}";
        var style = new GUIStyle(EditorStyles.label) { fontStyle = locked ? FontStyle.Bold : FontStyle.Normal };
        bool selected = floor == selectedFloor;
        var rect = GUILayoutUtility.GetRect(new GUIContent(label), style);
        if (selected) EditorGUI.DrawRect(rect, new Color(0.24f, 0.48f, 0.9f, 0.45f));
        if (GUI.Button(rect, label, style))
        {
            selectedFloor = floor;
            painter.SelectedSpawn = -1;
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
        var template = section?.template;
        var locked = tower.FindLocked(floor);
        if (section?.special != null)
        {
            DrawSpecialFloor(floor, section.special, locked != null);
            return;
        }

        EditorGUILayout.LabelField(
            $"Floor {floor}   {(section != null ? section.name : "past the end")}   " +
            $"{(template != null ? template.name : "")}", EditorStyles.boldLabel);

        if (locked == null) DrawRandomFloor(floor, template);
        else DrawLockedFloor(floor, locked, template);
    }

    /// <summary>A special floor is only shown here; it is edited in its own window.</summary>
    void DrawSpecialFloor(int floor, SpecialFloor special, bool alsoLocked)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField($"Floor {floor}   {special.name}   SPECIAL", EditorStyles.boldLabel);
            if (GUILayout.Button("Edit", GUILayout.Width(70))) SpecialFloorsWindow.Open(special);
            if (GUILayout.Button("Play from here", GUILayout.Width(110))) PlayFrom(floor);
        }
        if (alsoLocked)
            EditorGUILayout.HelpBox("This floor number is also locked. The special floor wins; the locked one is not played.", MessageType.Warning);
        if (special.template == null)
        {
            EditorGUILayout.HelpBox("This special floor has no template.", MessageType.Warning);
            return;
        }
        if (Event.current.type == EventType.Layout || preview == null)
        {
            preview = TowerPipeline.Generate(tower, floor, 1000 + floor * 7919, special.template, runSettings);
            previewLayout = FloorLayout.FromGenerated(preview, special.template);
        }
        DrawStatus(preview);
        var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        painter.OnGUI(area, previewLayout, preview, false);
    }

    void DrawRandomFloor(int floor, FloorSettings template)
    {
        if (template == null)
        {
            EditorGUILayout.HelpBox("This section has no template.", MessageType.Warning);
            return;
        }

        if (!previewSeeds.TryGetValue(floor, out int seed)) previewSeeds[floor] = seed = 1000 + floor * 7919;
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("Random every run. Preview seed", GUILayout.Width(200));
            previewSeeds[floor] = seed = EditorGUILayout.IntField(seed, GUILayout.Width(80));
            if (GUILayout.Button("Reroll", GUILayout.Width(70))) previewSeeds[floor] = seed = Random.Range(1, 999999);
            if (GUILayout.Button("Lock this floor", GUILayout.Width(120)) && preview != null)
            {
                Undo.RecordObject(tower, "Lock floor");
                tower.lockedFloors.Add(new LockedFloor { floorNumber = floor, layout = FloorLayout.FromGenerated(preview, template) });
                EditorUtility.SetDirty(tower);
                return;
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Play from here", GUILayout.Width(110))) PlayFrom(floor);
        }

        if (Event.current.type == EventType.Layout || preview == null)
        {
            preview = FloorPipeline.Generate(floor, seed, template, runSettings, tower.rules, tower.SectionFor(floor), false);
            previewLayout = FloorLayout.FromGenerated(preview, template);
        }
        DrawStatus(preview);
        var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        painter.OnGUI(area, previewLayout, preview, false);
    }

    void DrawLockedFloor(int floor, LockedFloor locked, FloorSettings template)
    {
        var layout = locked.layout;
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Regenerate", GUILayout.Width(100)) && template != null &&
                EditorUtility.DisplayDialog("Regenerate floor", $"Replace floor {floor}'s layout with a new random one? (Undo works)", "Regenerate", "Cancel"))
            {
                var fresh = FloorPipeline.Generate(floor, Random.Range(1, 999999), template, runSettings, tower.rules, tower.SectionFor(floor), false);
                Undo.RecordObject(tower, "Regenerate floor");
                locked.layout = FloorLayout.FromGenerated(fresh, template);
                EditorUtility.SetDirty(tower);
                painter.SelectedSpawn = -1;
                return;
            }
            if (GUILayout.Button("Unlock", GUILayout.Width(70)) &&
                EditorUtility.DisplayDialog("Unlock floor", $"Floor {floor} goes back to random and its edits are dropped. (Undo works)", "Unlock", "Cancel"))
            {
                Undo.RecordObject(tower, "Unlock floor");
                tower.lockedFloors.Remove(locked);
                EditorUtility.SetDirty(tower);
                return;
            }
            if (GUILayout.Button("Copy", GUILayout.Width(50))) clipboard = layout.Clone();
            using (new EditorGUI.DisabledScope(clipboard == null))
                if (GUILayout.Button("Paste", GUILayout.Width(50)))
                {
                    Undo.RecordObject(tower, "Paste floor");
                    locked.layout = clipboard.Clone();
                    EditorUtility.SetDirty(tower);
                    return;
                }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Play from here", GUILayout.Width(110))) PlayFrom(floor);
        }

        DrawBrushBar();

        if (Event.current.type == EventType.Layout || preview == null || preview.Grid == null)
            preview = FloorPipeline.FromLayout(floor, layout, template, runSettings, tower.rules, tower.SectionFor(floor), false);
        DrawStatus(preview);

        using (new EditorGUILayout.HorizontalScope())
        {
            var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (painter.OnGUI(area, layout, preview, true))
            {
                EditorUtility.SetDirty(tower);
                Repaint();
            }
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(SidePanelWidth)))
            using (var scroll = new EditorGUILayout.ScrollViewScope(sideScroll))
            {
                sideScroll = scroll.scrollPosition;
                DrawSidePanel(layout, template);
            }
        }
    }

    void DrawBrushBar()
    {
        using (new EditorGUILayout.HorizontalScope())
            foreach (var (brush, label, tip) in FloorLayoutPainter.Brushes)
            {
                var old = GUI.backgroundColor;
                if (brush is LayoutBrush.Door or LayoutBrush.Elevator or LayoutBrush.Window or LayoutBrush.Vent)
                    GUI.backgroundColor = FloorLayoutPainter.SpawnColor(brush switch
                    {
                        LayoutBrush.Door => SpawnKind.Door,
                        LayoutBrush.Elevator => SpawnKind.Elevator,
                        LayoutBrush.Window => SpawnKind.Window,
                        _ => SpawnKind.Vent,
                    });
                if (GUILayout.Toggle(painter.Brush == brush, new GUIContent(label, tip), EditorStyles.miniButton))
                    painter.Brush = brush;
                GUI.backgroundColor = old;
            }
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

    void DrawSidePanel(FloorLayout layout, FloorSettings template)
    {
        EditorGUILayout.LabelField("Floor", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        int zones = EditorGUILayout.IntSlider("Zones", layout.zoneCount, 1, 6);
        int pads = EditorGUILayout.IntSlider("Pad columns", layout.clearColumns, 2, Mathf.Max(2, layout.width / 3));
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(tower, "Edit floor zones");
            layout.zoneCount = zones;
            layout.clearColumns = pads;
            EditorUtility.SetDirty(tower);
        }
        EditorGUILayout.LabelField($"Size {layout.width} x {layout.height}", EditorStyles.miniLabel);

        if (painter.Brush == LayoutBrush.Furniture)
        {
            EditorGUILayout.Space(8);
            furniturePalette.Draw(painter, SidePanelWidth - 24f);
        }

        EditorGUILayout.Space(8);
        DrawRoomsPanel(layout);

        EditorGUILayout.Space(8);
        int index = painter.SelectedSpawn;
        if (index < 0 || index >= layout.spawns.Count)
        {
            EditorGUILayout.HelpBox("Select brush: click a spawn to set its pattern.\nDoor / Elevator / Window go in " +
                                    "outer walls, Vent inside.", MessageType.None);
            return;
        }

        var spec = layout.spawns[index];
        EditorGUILayout.LabelField($"Spawn {index}: {spec.kind} ({spec.side})", EditorStyles.boldLabel);

        var choices = new List<PatternDefinition> { null };
        // The floor type's own list, or every pattern in the tower when that list is empty.
        bool ownList = template != null && template.allowedPatterns != null && template.allowedPatterns.Length > 0;
        foreach (var p in ownList ? template.allowedPatterns : tower.rules.patterns)
            if (p != null && !choices.Contains(p)) choices.Add(p);
        var currentPattern = spec.FindPattern(tower.rules);
        if (!choices.Contains(currentPattern)) choices.Add(currentPattern); // picked earlier, not allowed here any more
        int current = choices.IndexOf(currentPattern);

        EditorGUI.BeginChangeCheck();
        int picked = EditorGUILayout.Popup("Pattern", current, choices.ConvertAll(p => p != null ? p.name : "(none)").ToArray());
        bool random = EditorGUILayout.Toggle("Random start delay", spec.startDelay < 0f);
        float delay = random ? -1f : EditorGUILayout.FloatField("Start delay (s)", Mathf.Max(0f, spec.startDelay));

        var pattern = choices[picked];
        int partner = spec.partnerIndex;
        if (pattern != null && pattern.placement == PatternPlacement.Pair)
        {
            var candidates = FloorLayoutPainter.PartnerCandidates(layout, index);
            var labels = new List<string> { "(none)" };
            foreach (var c in candidates) labels.Add($"{c}: {layout.spawns[c].kind} ({layout.spawns[c].side})");
            int at = Mathf.Max(0, candidates.IndexOf(spec.partnerIndex) + 1);
            at = EditorGUILayout.Popup("Partner", at, labels.ToArray());
            partner = at > 0 ? candidates[at - 1] : -1;
        }
        else partner = -1;

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(tower, "Edit spawn");
            spec.SetPattern(pattern);
            spec.startDelay = delay;
            spec.partnerIndex = partner;
            EditorUtility.SetDirty(tower);
        }

        if (template != null && GUILayout.Button(new GUIContent($"Choose patterns for {template.name}",
                "Opens the floor type. Its Allowed patterns list is what this Pattern list offers."), EditorStyles.miniButton))
            EditorUtility.OpenPropertyEditor(template); // its own window, so pattern assets can be dragged in from the Project
        if (pattern != null)
        {
            if (template != null && !template.Allows(pattern))
                EditorGUILayout.HelpBox($"{pattern.name} is not allowed on {template.name}. It still plays here.", MessageType.Warning);
            EditorGUILayout.LabelField($"cost {pattern.cost}   density {pattern.density}   {pattern.placement}", EditorStyles.miniLabel);
            if (pattern.placement == PatternPlacement.Vent && spec.kind != SpawnKind.Vent ||
                pattern.placement == PatternPlacement.Wall && spec.kind == SpawnKind.Vent)
                EditorGUILayout.HelpBox($"{pattern.name} is meant for a {pattern.placement} spawn.", MessageType.Info);
        }

        EditorGUILayout.Space(6);
        if (GUILayout.Button("Delete spawn"))
        {
            Undo.RecordObject(tower, "Delete spawn");
            layout.RemoveSpawn(index);
            painter.SelectedSpawn = -1;
            EditorUtility.SetDirty(tower);
        }
    }

    /// <summary>Room brush settings (stamp, flips) and the list of rooms on this floor with Remove buttons.</summary>
    void DrawRoomsPanel(FloorLayout layout)
    {
        EditorGUILayout.LabelField("Rooms", EditorStyles.boldLabel);
        if (painter.Brush == LayoutBrush.Room)
        {
            painter.RoomStamp = (RoomStamp)EditorGUILayout.ObjectField("Stamp", painter.RoomStamp, typeof(RoomStamp), false);
            painter.RoomMirrored = EditorGUILayout.Toggle("Flip left-right", painter.RoomMirrored);
            painter.RoomUpsideDown = EditorGUILayout.Toggle("Flip top-bottom", painter.RoomUpsideDown);
            using (new EditorGUILayout.HorizontalScope())
            {
                painter.RoomQuarterTurns = EditorGUILayout.IntPopup("Rotation", painter.RoomQuarterTurns,
                    new[] { "0°", "90°", "180°", "270°" }, new[] { 0, 1, 2, 3 });
                if (GUILayout.Button(new GUIContent("⟲", "Turn 90 degrees (R)"), GUILayout.Width(26)))
                    painter.RoomQuarterTurns = (painter.RoomQuarterTurns + 1) & 3;
            }
            if (painter.RoomStamp != null && painter.RoomStamp.HasWallSpawns && painter.RoomQuarterTurns != 0)
                EditorGUILayout.HelpBox("Turned, this room's doors / elevators / windows are not placed (its wall row must face the top or bottom wall).", MessageType.Info);
            if (painter.RoomStamp == null)
                EditorGUILayout.HelpBox("Pick a Room Stamp, then click the grid (click = bottom-left corner).", MessageType.None);
        }
        else
            EditorGUILayout.LabelField("Room brush: place a room stamp by hand.", EditorStyles.miniLabel);

        if (layout.rooms == null || layout.rooms.Count == 0)
        {
            EditorGUILayout.LabelField("No rooms on this floor.", EditorStyles.miniLabel);
            return;
        }
        for (int i = 0; i < layout.rooms.Count; i++)
        {
            var room = layout.rooms[i];
            using (new EditorGUILayout.HorizontalScope())
            {
                var swatch = GUILayoutUtility.GetRect(10, 14, GUILayout.Width(10));
                EditorGUI.DrawRect(swatch, room.stamp != null ? room.stamp.editorColor : Color.gray);
                EditorGUILayout.LabelField($"{room.Name}  ({room.origin.x},{room.origin.y})", GUILayout.MinWidth(60));
                if (GUILayout.Button(new GUIContent("Remove", "Remove the room and its walls, glass, desks and vents"),
                        EditorStyles.miniButton, GUILayout.Width(56)))
                {
                    Undo.RecordObject(tower, "Remove room");
                    layout.RemoveRoom(i);
                    EditorUtility.SetDirty(tower);
                    GUIUtility.ExitGUI();
                }
            }
        }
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
