using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

/// <summary>Inspector for <see cref="TowerAsset"/>: a summary and a button that opens the Tower Builder (double-click works too).</summary>
[CustomEditor(typeof(TowerAsset))]
public class TowerAssetEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var tower = (TowerAsset)target;
        EditorGUILayout.LabelField($"{tower.sections.Count} sections, {tower.TotalFloors} floors, " +
                                   $"{tower.lockedFloors.Count} locked", EditorStyles.boldLabel);
        if (GUILayout.Button("Open Tower Builder", GUILayout.Height(28))) TowerBuilderWindow.Open(tower);
        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox("Edit sections and floors in the Tower Builder.", MessageType.None);
    }

    [OnOpenAsset]
    static bool OnOpen(EntityId entityId, int line)
    {
        if (EditorUtility.EntityIdToObject(entityId) is not TowerAsset tower) return false;
        TowerBuilderWindow.Open(tower);
        return true;
    }
}
