using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws a [SerializeReference] list whose elements are small classes (effects, conditions): a box for each with its fields, and an
/// "Add" menu with every class of that kind in the project, so a new class needs no editor code.
/// </summary>
public static class PartListGUI
{
    /// <param name="suffix">Left out of the names: "StatEffect" is shown as "Stat".</param>
    public static void Draw(SerializedProperty list, Type baseType, string suffix, string addText)
    {
        int remove = -1;
        for (int i = 0; i < list.arraySize; i++)
        {
            var part = list.GetArrayElementAtIndex(i);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var value = part.managedReferenceValue;
                    EditorGUILayout.LabelField(value != null ? NameOf(value.GetType(), suffix) : "Missing class", EditorStyles.boldLabel);
                    if (GUILayout.Button("X", GUILayout.Width(22f))) remove = i;
                }
                DrawFields(part);
            }
        }
        if (remove >= 0) list.DeleteArrayElementAtIndex(remove);

        if (!EditorGUILayout.DropdownButton(new GUIContent(addText), FocusType.Passive, GUILayout.MaxWidth(160f))) return;
        var target = list.serializedObject.targetObject;
        string path = list.propertyPath;
        var menu = new GenericMenu();
        foreach (var type in TypeCache.GetTypesDerivedFrom(baseType).Where(t => !t.IsAbstract).OrderBy(t => NameOf(t, suffix)))
            menu.AddItem(new GUIContent(NameOf(type, suffix)), false, () => Add(target, path, type));
        menu.ShowAsContext();
    }

    /// <summary>Add a new part of this class to the list at <paramref name="listPath"/>.</summary>
    public static void Add(UnityEngine.Object target, string listPath, Type type)
    {
        var so = new SerializedObject(target);
        var list = so.FindProperty(listPath);
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).managedReferenceValue = Activator.CreateInstance(type);
        so.ApplyModifiedProperties();
    }

    static void DrawFields(SerializedProperty part)
    {
        var grows = part.FindPropertyRelative("grows"); // a StatEffect only needs its last fields when it grows
        var field = part.Copy();
        var end = part.GetEndProperty();
        bool enter = true;
        while (field.NextVisible(enter) && !SerializedProperty.EqualContents(field, end))
        {
            enter = false;
            bool onlyWhenGrowing = field.name is nameof(StatEffect.forEach) or nameof(StatEffect.atMost);
            if (onlyWhenGrowing && grows is { boolValue: false }) continue;
            EditorGUILayout.PropertyField(field, true);
        }
    }

    static string NameOf(Type type, string suffix) => ObjectNames.NicifyVariableName(type.Name.Replace(suffix, ""));
}
