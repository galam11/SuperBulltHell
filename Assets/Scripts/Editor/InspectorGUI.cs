using System;
using UnityEditor;
using UnityEngine;

/// <summary>The groups shared by the Inspectors of weapons, items and special floors.</summary>
public static class InspectorGUI
{
    public static void Title(string text)
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }

    public static void Fields(SerializedObject asset, params string[] names)
    {
        foreach (string field in names) EditorGUILayout.PropertyField(asset.FindProperty(field));
    }

    /// <summary>The prefab of a weapon or item lying in the world, or a button that makes it.</summary>
    /// <param name="noun">"weapon", "item": used in the text.</param>
    public static void PickupPrefab(ref GameObject pickup, Func<GameObject> make, string noun)
    {
        Title("In the world");
        if (pickup != null)
        {
            using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField("Pickup prefab", pickup, typeof(GameObject), false);
        }
        else if (GUILayout.Button("Make pickup prefab")) pickup = make();
        EditorGUILayout.LabelField($"Drop this {noun} into a group of a desk's or tile's Object Spawn to make it appear there.", EditorStyles.wordWrappedMiniLabel);
    }
}
