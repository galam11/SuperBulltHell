using UnityEditor;
using UnityEngine;

/// <summary>Inspector for <see cref="WeaponSpawn"/>: its fields and what the chances add up to.</summary>
[CustomEditor(typeof(WeaponSpawn))]
public class WeaponSpawnEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script");
        serializedObject.ApplyModifiedProperties();

        var spawn = (WeaponSpawn)target;
        float total = spawn.TotalPercent;
        if (!spawn.IsUsed) EditorGUILayout.HelpBox("No weapons appear here. Set Weapons Max above 0 and add weapons.", MessageType.Info);
        else if (total > 100f) EditorGUILayout.HelpBox($"The chances add up to {total:0}%: they are scaled down to 100%.", MessageType.Warning);
        else EditorGUILayout.HelpBox($"Chance that nothing appears: {100f - total:0}%.", MessageType.None);
    }
}
