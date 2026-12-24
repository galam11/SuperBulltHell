using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Inspector for <see cref="FloorSettings"/>: the template fields, then the list of allowed horde patterns with notes.</summary>
[CustomEditor(typeof(FloorSettings))]
public class FloorSettingsEditor : Editor
{

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "allowedPatterns");
        DrawSpawnWarning((FloorSettings)target);

        EditorGUILayout.Space(6);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("allowedPatterns"), new GUIContent("Allowed patterns"));
        DrawPatternNotes((FloorSettings)target);

        serializedObject.ApplyModifiedProperties();
    }

    void DrawPatternNotes(FloorSettings settings)
    {
        if (settings.allowedPatterns == null || settings.allowedPatterns.Length == 0)
        {
            EditorGUILayout.HelpBox("Empty = every pattern in the tower. Drag pattern assets here to allow only those.", MessageType.Info);
            return;
        }
        var inTowers = new HashSet<PatternDefinition>();
        foreach (var guid in AssetDatabase.FindAssets("t:TowerAsset"))
            inTowers.UnionWith(AssetDatabase.LoadAssetAtPath<TowerAsset>(AssetDatabase.GUIDToAssetPath(guid)).rules.patterns);
        foreach (var pattern in settings.allowedPatterns)
            if (pattern != null && !inTowers.Contains(pattern))
                EditorGUILayout.HelpBox($"'{pattern.name}' is not in any tower's pattern list: random floors never pick it, " +
                                        "but you can give it to a spawn on a hand-made special floor.", MessageType.Info);
    }

    /// <summary>Spawns come only from room stamps: warn when none of this template's stamps has one.</summary>
    static void DrawSpawnWarning(FloorSettings settings)
    {
        if (settings.roomStamps != null)
            foreach (var choice in settings.roomStamps)
                if (choice != null && choice.IsUsable && choice.stamp.HasSpawns) return;
        EditorGUILayout.HelpBox("No room here has a spawn (door, elevator, window or vent), so floors from this " +
                                "template have no zombies. Fine for a special floor without them.", MessageType.Warning);
    }
}
