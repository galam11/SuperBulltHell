using UnityEditor;
using UnityEngine;

/// <summary>Inspector for <see cref="PatternDefinition"/>: plays the pattern live above its director numbers and steps.</summary>
[CustomEditor(typeof(PatternDefinition))]
public class PatternDefinitionEditor : Editor
{
    const float PreviewHeight = 260f;
    const float MaxFrameSeconds = 0.1f;

    PatternPreview preview;
    HordeSettings settings;
    readonly System.Collections.Generic.List<TowerAsset> towers = new();
    bool playing = true;
    double lastTime;

    void OnEnable()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:HordeSettings"))
            settings = AssetDatabase.LoadAssetAtPath<HordeSettings>(AssetDatabase.GUIDToAssetPath(guid));
        towers.Clear();
        foreach (var guid in AssetDatabase.FindAssets("t:TowerAsset"))
            towers.Add(AssetDatabase.LoadAssetAtPath<TowerAsset>(AssetDatabase.GUIDToAssetPath(guid)));
        if (settings != null)
        {
            preview = new PatternPreview((PatternDefinition)target, settings);
            preview.Restart(BestSpawn());
        }
        lastTime = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        Undo.undoRedoPerformed += Restart;
    }

    void OnDisable()
    {
        EditorApplication.update -= Tick;
        Undo.undoRedoPerformed -= Restart;
    }

    void Restart() => preview?.Restart(preview.SpawnAt);

    void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        float dt = Mathf.Min((float)(now - lastTime), MaxFrameSeconds);
        if (preview == null || !playing || dt < 1f / 60f) return;
        lastTime = now;
        preview.Advance(dt);
        Repaint();
    }

    /// <summary>The spawn the director would use for this pattern.</summary>
    PatternPreview.Spawn BestSpawn() => ((PatternDefinition)target).placement switch
    {
        PatternPlacement.Vent => PatternPreview.Spawn.Vent,
        PatternPlacement.Pair => PatternPreview.Spawn.Pair,
        _ => PatternPreview.Spawn.Door,
    };

    public override void OnInspectorGUI()
    {
        if (preview == null) EditorGUILayout.HelpBox("No HordeSettings asset found: no preview.", MessageType.Warning);
        else DrawPreview();

        serializedObject.Update();
        var placement = serializedObject.FindProperty("placement");
        int oldPlacement = placement.enumValueIndex;
        // Headers are drawn here, not as [Header]: those would also show up in the tower's table rows.
        EditorGUILayout.LabelField("Director", EditorStyles.boldLabel);
        DrawInTowers();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("cost"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("interest"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("density"));
        EditorGUILayout.PropertyField(placement);
        bool moved = placement.enumValueIndex != oldPlacement;
        serializedObject.ApplyModifiedProperties();
        if (moved) preview?.Restart(BestSpawn());

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Movement", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("layers"));
        if (serializedObject.ApplyModifiedProperties()) Restart();
    }

    /// <summary>One tick per tower: its random floors may get this pattern.</summary>
    void DrawInTowers()
    {
        var pattern = (PatternDefinition)target;
        foreach (var tower in towers)
        {
            if (tower == null) continue;
            bool listed = System.Array.IndexOf(tower.rules.patterns, pattern) >= 0;
            bool now = EditorGUILayout.Toggle(new GUIContent($"In {tower.name}",
                "Random floors of this tower may get this pattern."), listed);
            if (now == listed) continue;
            Undo.RecordObject(tower, now ? "Add pattern to the tower" : "Remove pattern from the tower");
            if (now) ArrayUtility.Add(ref tower.rules.patterns, pattern);
            else ArrayUtility.Remove(ref tower.rules.patterns, pattern);
            EditorUtility.SetDirty(tower);
        }
    }

    void DrawPreview()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            var at = (PatternPreview.Spawn)EditorGUILayout.EnumPopup(preview.SpawnAt, GUILayout.Width(90));
            if (at != preview.SpawnAt) preview.Restart(at);
            if (GUILayout.Button(playing ? "Pause" : "Play", GUILayout.Width(60)))
            {
                playing = !playing;
                lastTime = EditorApplication.timeSinceStartup;
            }
            if (GUILayout.Button("Restart", GUILayout.Width(60))) Restart();
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{preview.ZombieCount} zombies", EditorStyles.miniLabel);
        }
        preview.OnGUI(GUILayoutUtility.GetRect(10f, PreviewHeight, GUILayout.ExpandWidth(true)));
        EditorGUILayout.LabelField("Drag in the room to move the player.", EditorStyles.centeredGreyMiniLabel);
        if (preview.SpawnAt == PatternPreview.Spawn.Vent && HasRow())
            EditorGUILayout.HelpBox("Rows come only out of walls: on a vent those steps fire nothing.", MessageType.Info);
    }

    bool HasRow()
    {
        foreach (var layer in ((PatternDefinition)target).layers)
            foreach (var step in layer.steps)
                if (step.shape == PatternShape.Row) return true;
        return false;
    }
}
