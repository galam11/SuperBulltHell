using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector of <see cref="ObjectSpawn"/>: one box per group with its amount, the chances and what they add up to.
/// Drop prefabs on the bar at the bottom of a group to add them.
/// </summary>
[CustomEditor(typeof(ObjectSpawn))]
public class ObjectSpawnEditor : Editor
{
    const float DefaultPercent = 10f;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("kind"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("area"));
        var groups = serializedObject.FindProperty("groups");
        int remove = -1;
        for (int i = 0; i < groups.arraySize; i++)
        {
            EditorGUILayout.Space(4f);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                if (!DrawGroup(groups.GetArrayElementAtIndex(i), ((ObjectSpawn)target).groups[i])) remove = i;
        }
        if (remove >= 0) groups.DeleteArrayElementAtIndex(remove);

        if (groups.arraySize == 0) EditorGUILayout.HelpBox("Nothing appears here yet. Add a group.", MessageType.Info);
        bool add = GUILayout.Button("Add group");
        serializedObject.ApplyModifiedProperties();
        if (!add) return;
        Undo.RecordObject(target, "Add spawn group");
        ((ObjectSpawn)target).groups.Add(new SpawnGroup());
        EditorUtility.SetDirty(target);
        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    /// <summary>False when the group should be removed.</summary>
    static bool DrawGroup(SerializedProperty property, SpawnGroup group)
    {
        bool keep = true;
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.PropertyField(property.FindPropertyRelative("name"), GUIContent.none);
            if (GUILayout.Button("Remove", GUILayout.Width(64f))) keep = false;
        }
        EditorGUILayout.PropertyField(property.FindPropertyRelative("amount"));
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.PrefixLabel("How many (min, max)");
            EditorGUILayout.PropertyField(property.FindPropertyRelative("min"), GUIContent.none);
            EditorGUILayout.PropertyField(property.FindPropertyRelative("max"), GUIContent.none);
        }
        EditorGUILayout.PropertyField(property.FindPropertyRelative("randomTurn"));

        var choices = property.FindPropertyRelative("choices");
        for (int i = 0; i < choices.arraySize; i++)
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(choices.GetArrayElementAtIndex(i), GUIContent.none);
                if (GUILayout.Button("X", GUILayout.Width(22f))) choices.DeleteArrayElementAtIndex(i--);
            }
        DropBar("Drop prefabs here, or click to add an empty line", choices, Add);

        float total = group.TotalPercent;
        if (total > 100f) EditorGUILayout.HelpBox($"The chances add up to {total:0}%: they are scaled down to 100%.", MessageType.Warning);
        else EditorGUILayout.LabelField($"Chance of nothing, per roll: {100f - total:0}%", EditorStyles.miniLabel);
        DrawNear(property.FindPropertyRelative("near"), group.near);
        return keep;
    }

    static void DrawNear(SerializedProperty near, NearRule rule)
    {
        var objects = near.FindPropertyRelative("objects");
        EditorGUILayout.LabelField("Only near", objects.arraySize == 0 ? "(anywhere)" : "");
        for (int i = 0; i < objects.arraySize; i++)
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(objects.GetArrayElementAtIndex(i), GUIContent.none);
                if (!GUILayout.Button("X", GUILayout.Width(22f))) continue;
                objects.GetArrayElementAtIndex(i).objectReferenceValue = null; // else the first delete only empties the line
                objects.DeleteArrayElementAtIndex(i--);
            }
        DropBar("Drop a desk, tile, wall... to appear only next to it", objects, (list, prefab) =>
        {
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = prefab;
        });
        if (objects.arraySize == 0) return;
        EditorGUILayout.PropertyField(near.FindPropertyRelative("distance"));
        EditorGUILayout.PropertyField(near.FindPropertyRelative("faceIt"));
        EditorGUILayout.PropertyField(near.FindPropertyRelative("scatteredFirstFloor"), new GUIContent("Scattered, first floor %"));
        EditorGUILayout.PropertyField(near.FindPropertyRelative("scatteredLastFloor"), new GUIContent("Scattered, last floor %"));
        EditorGUILayout.LabelField($"Halfway down: {rule.ScatteredPercent(0.5f):0}% ignore the rule and land anywhere", EditorStyles.miniLabel);
    }

    static void DropBar(string text, SerializedProperty list, System.Action<SerializedProperty, GameObject> add)
    {
        var area = GUILayoutUtility.GetRect(0f, 24f, GUILayout.ExpandWidth(true));
        if (GUI.Button(area, text)) add(list, null);
        var e = Event.current;
        if (e.type is not (EventType.DragUpdated or EventType.DragPerform) || !area.Contains(e.mousePosition)) return;
        DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
        if (e.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            foreach (var dropped in DragAndDrop.objectReferences)
                if (dropped is GameObject prefab && PrefabUtility.IsPartOfPrefabAsset(prefab)) add(list, prefab);
        }
        e.Use();
    }

    static void Add(SerializedProperty choices, GameObject prefab)
    {
        choices.arraySize++;
        var line = choices.GetArrayElementAtIndex(choices.arraySize - 1);
        line.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        line.FindPropertyRelative("percent").floatValue = DefaultPercent;
    }
}
