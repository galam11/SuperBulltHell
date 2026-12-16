using System.Collections.Generic;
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

        var property = serializedObject.FindProperty("allowedPatterns");
        var current = new List<PatternDefinition>();
        for (int i = 0; i < property.arraySize; i++)
            if (property.GetArrayElementAtIndex(i).objectReferenceValue is PatternDefinition allowed) current.Add(allowed);

        bool changed = false;
        if (catalog != null)
            foreach (var pattern in catalog.patterns)
            {
                if (pattern == null) continue;
                bool on = current.Contains(pattern);
                bool now = EditorGUILayout.ToggleLeft($"{pattern.name}   (cost {pattern.cost}, density {pattern.density}, {pattern.placement})", on);
                if (now == on) continue;
                if (now) current.Add(pattern); else current.Remove(pattern);
                changed = true;
            }
        if (changed)
        {
            property.arraySize = current.Count;
            for (int i = 0; i < current.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = current[i];
        }
        foreach (var pattern in current)
            if (catalog != null && System.Array.IndexOf(catalog.patterns, pattern) < 0)
                EditorGUILayout.HelpBox($"'{pattern.name}' is not in the director's list, so it is never picked.", MessageType.Warning);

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
