using UnityEditor;
using UnityEngine;

/// <summary>Inspector for <see cref="FloorSettings"/>: allowed horde patterns as toggles from the director's list.</summary>
[CustomEditor(typeof(FloorSettings))]
public class FloorSettingsEditor : Editor
{
    DirectorSettings catalog;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "allowedPatterns");
        DrawSpawnWarning((FloorSettings)target);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Allowed patterns (none ticked = all)", EditorStyles.boldLabel);
        if (catalog == null)
        {
            var guids = AssetDatabase.FindAssets("t:DirectorSettings");
            if (guids.Length > 0) catalog = AssetDatabase.LoadAssetAtPath<DirectorSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
        catalog = (DirectorSettings)EditorGUILayout.ObjectField("Catalog", catalog, typeof(DirectorSettings), false);

        AllowedPatternsGUI.Draw(serializedObject, catalog, true);

        serializedObject.ApplyModifiedProperties();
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
