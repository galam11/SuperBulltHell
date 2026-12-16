using UnityEditor;
using UnityEngine;

/// <summary>Inspector for <see cref="FloorSettings"/>: the template fields, then the list of allowed horde patterns with notes.</summary>
[CustomEditor(typeof(FloorSettings))]
public class FloorSettingsEditor : Editor
{
    DirectorSettings director;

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
            EditorGUILayout.HelpBox("Empty = every pattern in the game. Drag pattern assets here to allow only those.", MessageType.Info);
            return;
        }
        if (director == null)
        {
            var guids = AssetDatabase.FindAssets("t:DirectorSettings");
            if (guids.Length == 0) return;
            director = AssetDatabase.LoadAssetAtPath<DirectorSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
        foreach (var pattern in settings.allowedPatterns)
            if (pattern != null && System.Array.IndexOf(director.patterns, pattern) < 0)
                EditorGUILayout.HelpBox($"'{pattern.name}' is not ticked \"In the game\": random floors never pick it, " +
                                        "but you can give it to a spawn on a locked floor.", MessageType.Info);
    }

    /// <summary>Spawns come only from room stamps: warn when none of this template's stamps has one.</summary>
    static void DrawSpawnWarning(FloorSettings settings)
    {
        if (settings.safeFloor) return;
        if (settings.roomStamps != null)
            foreach (var choice in settings.roomStamps)
                if (choice != null && choice.IsUsable && choice.stamp.HasSpawns) return;
        EditorGUILayout.HelpBox("No room here has a spawn (door, elevator, window or vent), so floors from this " +
                                "template have no zombies.", MessageType.Warning);
    }
}
