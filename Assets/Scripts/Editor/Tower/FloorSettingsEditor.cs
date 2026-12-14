using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Inspector for <see cref="FloorSettings"/>: allowed horde patterns as toggles from the director catalog instead of typed names.</summary>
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

        var property = serializedObject.FindProperty("allowedPatterns");
        var current = new List<string>();
        for (int i = 0; i < property.arraySize; i++) current.Add(property.GetArrayElementAtIndex(i).stringValue);

        if (catalog != null && catalog.patterns != null)
        {
            bool changed = false;
            foreach (var pattern in catalog.patterns)
            {
                bool on = current.Contains(pattern.name);
                bool now = EditorGUILayout.ToggleLeft($"{pattern.name}   (cost {pattern.cost}, density {pattern.density}, {pattern.placement})", on);
                if (now == on) continue;
                if (now) current.Add(pattern.name); else current.Remove(pattern.name);
                changed = true;
            }
            if (changed)
            {
                property.arraySize = current.Count;
                for (int i = 0; i < current.Count; i++) property.GetArrayElementAtIndex(i).stringValue = current[i];
            }
        }
        foreach (var name in current)
            if (catalog != null && catalog.Find(name) == null)
                EditorGUILayout.HelpBox($"'{name}' is not in the catalog.", MessageType.Warning);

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
