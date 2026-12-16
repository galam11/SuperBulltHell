using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws the allowed patterns of a <see cref="FloorSettings"/> as toggles from the director's list. Shared by the
/// FloorSettings Inspector and the Tower Builder.
/// </summary>
public static class AllowedPatternsGUI
{
    /// <param name="settings">A SerializedObject of a FloorSettings. The caller updates and applies it.</param>
    /// <param name="details">Show cost, density and placement next to each name.</param>
    public static void Draw(SerializedObject settings, DirectorSettings director, bool details)
    {
        if (director == null) return;
        var property = settings.FindProperty("allowedPatterns");
        var current = new List<PatternDefinition>();
        for (int i = 0; i < property.arraySize; i++)
            if (property.GetArrayElementAtIndex(i).objectReferenceValue is PatternDefinition allowed) current.Add(allowed);

        bool changed = false;
        foreach (var pattern in director.patterns)
        {
            if (pattern == null) continue;
            bool on = current.Contains(pattern);
            string label = details ? $"{pattern.name}   (cost {pattern.cost}, density {pattern.density}, {pattern.placement})" : pattern.name;
            bool now = EditorGUILayout.ToggleLeft(label, on);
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
            if (System.Array.IndexOf(director.patterns, pattern) < 0)
                EditorGUILayout.HelpBox($"'{pattern.name}' is not in the director's list, so it is never picked.", MessageType.Warning);
    }
}
