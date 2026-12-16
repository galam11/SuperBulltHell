using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// Draws a tower's <see cref="TowerRules"/>: the difficulty fields and the patterns in the tower as a table. The
/// table's numbers are stored in each <see cref="PatternDefinition"/>, so every place shows the same values.
/// Shared by the tower Inspector and the Tower Builder.
/// </summary>
public class TowerRulesGUI
{
    const float NumberWidth = 44f, PlacementWidth = 58f, Space = 3f;

    static readonly (string field, string label, float width)[] Columns =
    {
        ("cost", "Cost", NumberWidth), ("interest", "Interest", NumberWidth), ("density", "Density", NumberWidth),
        ("placement", "Place", PlacementWidth),
    };

    readonly SerializedObject tower;
    readonly Dictionary<PatternDefinition, SerializedObject> patternObjects = new();
    readonly ReorderableList list;

    public TowerRulesGUI(SerializedObject tower)
    {
        this.tower = tower;
        var patterns = tower.FindProperty("rules.patterns");
        list = new ReorderableList(tower, patterns, true, true, true, true)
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

    /// <summary>The caller updates and applies the SerializedObject.</summary>
    public void Draw()
    {
        var field = tower.FindProperty("rules");
        var end = field.GetEndProperty();
        for (bool enter = true; field.NextVisible(enter) && !SerializedProperty.EqualContents(field, end); enter = false)
            if (field.name != "patterns") EditorGUILayout.PropertyField(field, true);

        EditorGUILayout.Space(8);
        list.DoLayoutList();
        EditorGUILayout.HelpBox("The numbers belong to the pattern itself: changing them here changes them in every tower. " +
                                "Double-click a pattern to open it. Removing a row keeps the asset.", MessageType.None);
        DrawWarnings((TowerAsset)tower.targetObject);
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
        GUI.Label(new Rect(rect.x, rect.y, x - rect.x, rect.height), "Patterns");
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

    static void DrawWarnings(TowerAsset tower)
    {
        int cap = 0;
        for (int floor = 1; floor <= Mathf.Max(1, tower.TotalFloors); floor++)
            cap = Mathf.Max(cap, tower.rules.ZoneDensityCapFor(floor, tower.SectionFor(floor)));
        var seen = new HashSet<PatternDefinition>();
        foreach (var pattern in tower.rules.patterns)
        {
            if (pattern == null) continue;
            if (!seen.Add(pattern))
                EditorGUILayout.HelpBox($"'{pattern.name}' is listed twice.", MessageType.Warning);
            else if (pattern.density > cap)
                EditorGUILayout.HelpBox($"'{pattern.name}' is never picked: its density is above the cap of every floor.", MessageType.Warning);
        }
    }
}
