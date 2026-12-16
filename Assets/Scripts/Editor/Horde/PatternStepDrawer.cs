using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Draws a <see cref="PatternStep"/> with only the fields its shape uses, under a one-line summary.</summary>
[CustomPropertyDrawer(typeof(PatternStep))]
public class PatternStepDrawer : PropertyDrawer
{
    static readonly List<string> fields = new();

    static List<string> FieldsFor(SerializedProperty step)
    {
        var shape = (PatternShape)step.FindPropertyRelative("shape").enumValueIndex;
        fields.Clear();
        fields.Add("shape");
        fields.Add("source");
        if (shape == PatternShape.Row)
        {
            fields.Add("openings");
            fields.Add("openingWidth");
            fields.Add("openingShift");
        }
        else
        {
            fields.Add("zombies");
            if (shape == PatternShape.Fan && step.FindPropertyRelative("zombies").intValue > 1) fields.Add("spread");
            fields.Add("aim");
            if (step.FindPropertyRelative("aim").enumValueIndex == (int)PatternAim.AtPlayer) fields.Add("maxAimAngle");
            fields.Add("angle");
            fields.Add("randomAngle");
            fields.Add("turnPerRepeat");
            fields.Add("spin");
            fields.Add("swing");
            if (step.FindPropertyRelative("swing").floatValue > 0f) fields.Add("swingPeriod");
        }
        fields.Add("speed");
        fields.Add("curve");
        fields.Add("acceleration");
        fields.Add("repeats");
        fields.Add("repeatDelay");
        fields.Add("pauseAfter");
        return fields;
    }

    static string Summary(SerializedProperty step)
    {
        var shape = (PatternShape)step.FindPropertyRelative("shape").enumValueIndex;
        int zombies = step.FindPropertyRelative("zombies").intValue;
        var repeats = step.FindPropertyRelative("repeats").vector2IntValue;
        string what = shape == PatternShape.Row ? "Row" : shape == PatternShape.Fan && zombies == 1 ? "Stream" : $"{shape} of {zombies}";
        string times = repeats.x >= repeats.y ? $"{repeats.x}" : $"{repeats.x}-{repeats.y}";
        return $"{what}, x{times}, pause {step.FindPropertyRelative("pauseAfter").floatValue:0.##}s";
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        return property.isExpanded ? line * (FieldsFor(property).Count + 1) : line;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, Summary(property), true);
        if (!property.isExpanded) return;
        EditorGUI.indentLevel++;
        foreach (var name in FieldsFor(property))
        {
            row.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.PropertyField(row, property.FindPropertyRelative(name));
        }
        EditorGUI.indentLevel--;
    }
}
