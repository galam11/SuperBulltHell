using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// Inspector for <see cref="DirectorSettings"/>: the patterns in the game as a table. The numbers are edited right
/// here but are stored in each <see cref="PatternDefinition"/>, so both Inspectors always show the same values.
/// </summary>
[CustomEditor(typeof(DirectorSettings))]
public class DirectorSettingsEditor : Editor
{
    const float NumberWidth = 46f, PlacementWidth = 62f, Space = 4f;

    static readonly (string field, string label, float width)[] Columns =
    {
        ("cost", "Cost", NumberWidth), ("interest", "Interest", NumberWidth), ("density", "Density", NumberWidth),
        ("placement", "Place", PlacementWidth),
    };

    readonly Dictionary<PatternDefinition, SerializedObject> patternObjects = new();
    ReorderableList list;

    void OnEnable()
    {
        var patterns = serializedObject.FindProperty("patterns");
        list = new ReorderableList(serializedObject, patterns, true, true, true, true)
        {
            drawHeaderCallback = DrawHeader,
            drawElementCallback = (rect, index, _, _) => DrawRow(rect, patterns.GetArrayElementAtIndex(index)),
            onAddCallback = _ =>
            {
                patterns.arraySize++;
                patterns.GetArrayElementAtIndex(patterns.arraySize - 1).objectReferenceValue = null;
            },
            onRemoveCallback = l =>
            {
                patterns.GetArrayElementAtIndex(l.index).objectReferenceValue = null; // else only the reference is cleared
                patterns.DeleteArrayElementAtIndex(l.index);
            },
        };
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "patterns");
        EditorGUILayout.Space(8);
        list.DoLayoutList();
        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.HelpBox("These numbers are stored in each pattern asset: change them here or there. " +
                                "Double-click a pattern to open it. Removing a row keeps the asset.", MessageType.None);
        DrawWarnings((DirectorSettings)target);
    }

    static void DrawHeader(Rect rect)
    {
        rect.xMin += 14f; // drag handles
        float x = rect.xMax;
        for (int i = Columns.Length - 1; i >= 0; i--)
        {
            x -= Columns[i].width + Space;
            GUI.Label(new Rect(x + Space, rect.y, Columns[i].width, rect.height), Columns[i].label, EditorStyles.miniLabel);
        }
        GUI.Label(new Rect(rect.x, rect.y, x - rect.x, rect.height), "Patterns in the game");
    }

    void DrawRow(Rect rect, SerializedProperty slot)
    {
        rect.y += 1f;
        rect.height = EditorGUIUtility.singleLineHeight;
        float numbers = 0f;
        foreach (var column in Columns) numbers += column.width + Space;
        EditorGUI.PropertyField(new Rect(rect.x, rect.y, rect.width - numbers, rect.height), slot, GUIContent.none);

        var pattern = slot.objectReferenceValue as PatternDefinition;
        if (pattern == null) return;
        if (!patternObjects.TryGetValue(pattern, out var fields)) patternObjects[pattern] = fields = new SerializedObject(pattern);
        fields.Update();
        float x = rect.xMax - numbers;
        foreach (var column in Columns)
        {
            EditorGUI.PropertyField(new Rect(x + Space, rect.y, column.width, rect.height), fields.FindProperty(column.field), GUIContent.none);
            x += column.width + Space;
        }
        fields.ApplyModifiedProperties();
    }

    static void DrawWarnings(DirectorSettings settings)
    {
        var seen = new HashSet<PatternDefinition>();
        foreach (var pattern in settings.patterns)
        {
            if (pattern == null) continue;
            if (!seen.Add(pattern))
                EditorGUILayout.HelpBox($"'{pattern.name}' is listed twice.", MessageType.Warning);
            else if (pattern.density > settings.zoneDensityCap)
                EditorGUILayout.HelpBox($"'{pattern.name}' is never picked: its density is above Zone Density Cap.", MessageType.Warning);
        }
    }
}
