using UnityEditor;
using UnityEngine;

/// <summary>Inspector for <see cref="PatternDefinition"/>: plays the pattern live above its layers and steps.</summary>
[CustomEditor(typeof(PatternDefinition))]
public class PatternDefinitionEditor : Editor
{
    const float PreviewHeight = 260f;
    const float MaxFrameSeconds = 0.1f;

    PatternPreview preview;
    HordeSettings settings;
    bool playing = true;
    double lastTime;

    void OnEnable()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:HordeSettings"))
            settings = AssetDatabase.LoadAssetAtPath<HordeSettings>(AssetDatabase.GUIDToAssetPath(guid));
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

    /// <summary>The spawn the director would use for this pattern, from its catalog entry.</summary>
    PatternPreview.Spawn BestSpawn()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:DirectorSettings"))
            foreach (var pattern in AssetDatabase.LoadAssetAtPath<DirectorSettings>(AssetDatabase.GUIDToAssetPath(guid)).patterns)
                if (pattern.definition == target)
                    return pattern.placement switch
                    {
                        PatternPlacement.Vent => PatternPreview.Spawn.Vent,
                        PatternPlacement.Pair => PatternPreview.Spawn.Pair,
                        _ => PatternPreview.Spawn.Door,
                    };
        return PatternPreview.Spawn.Door;
    }

    public override void OnInspectorGUI()
    {
        if (preview == null) EditorGUILayout.HelpBox("No HordeSettings asset found: no preview.", MessageType.Warning);
        else DrawPreview();

        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("layers"));
        if (serializedObject.ApplyModifiedProperties()) Restart();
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
