using UnityEditor;
using UnityEngine;

/// <summary>Draws a <see cref="WeaponChance"/> on one line: the weapon's picture, the weapon and its chance in percent.</summary>
[CustomPropertyDrawer(typeof(WeaponChance))]
public class WeaponChanceDrawer : PropertyDrawer
{
    const float PictureWidth = 52f, PercentSign = 16f, Gap = 6f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => 24f;

    public override void OnGUI(Rect area, SerializedProperty property, GUIContent label)
    {
        var weapon = property.FindPropertyRelative("weapon");
        if (weapon.objectReferenceValue is WeaponDefinition definition)
            WeaponPictureGUI.DrawFitted(new Rect(area.x, area.y + 2f, PictureWidth, area.height - 4f), definition);
        float y = area.y + 3f, height = EditorGUIUtility.singleLineHeight;
        float left = area.x + PictureWidth + Gap, half = (area.xMax - left) * 0.5f;
        EditorGUI.PropertyField(new Rect(left, y, half - Gap, height), weapon, GUIContent.none);
        EditorGUI.PropertyField(new Rect(left + half, y, half - PercentSign, height), property.FindPropertyRelative("percent"), GUIContent.none);
        GUI.Label(new Rect(area.xMax - PercentSign + 2f, y, PercentSign, height), "%");
    }
}
