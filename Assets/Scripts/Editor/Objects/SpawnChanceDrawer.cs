using UnityEditor;
using UnityEngine;

/// <summary>Draws a <see cref="SpawnChance"/> on one line: the prefab's picture, the prefab and its chance in percent.</summary>
[CustomPropertyDrawer(typeof(SpawnChance))]
public class SpawnChanceDrawer : PropertyDrawer
{
    const float Picture = 28f, PercentSign = 16f, Gap = 6f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => Picture + 2f;

    public override void OnGUI(Rect area, SerializedProperty property, GUIContent label)
    {
        var prefab = property.FindPropertyRelative("prefab");
        var preview = prefab.objectReferenceValue != null ? AssetPreview.GetAssetPreview(prefab.objectReferenceValue) : null;
        if (preview != null) GUI.DrawTexture(new Rect(area.x, area.y, Picture, Picture), preview, ScaleMode.ScaleToFit);
        float height = EditorGUIUtility.singleLineHeight, y = area.y + (Picture - height) * 0.5f;
        float left = area.x + Picture + Gap, half = (area.xMax - left) * 0.5f;
        EditorGUI.PropertyField(new Rect(left, y, half - Gap, height), prefab, GUIContent.none);
        EditorGUI.PropertyField(new Rect(left + half, y, half - PercentSign, height), property.FindPropertyRelative("percent"), GUIContent.none);
        GUI.Label(new Rect(area.xMax - PercentSign + 2f, y, PercentSign, height), "%");
    }
}
