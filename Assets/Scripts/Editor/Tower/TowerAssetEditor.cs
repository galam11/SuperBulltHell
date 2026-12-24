using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

/// <summary>Inspector for <see cref="TowerAsset"/>: opens the Tower Builder (double-click works too) and edits the tower's rules.</summary>
[CustomEditor(typeof(TowerAsset))]
public class TowerAssetEditor : Editor
{
    readonly TowerDensityGraph graph = new();
    TowerRulesGUI rules;
    RunSettings run;

    void OnEnable()
    {
        rules = new TowerRulesGUI(serializedObject);
        foreach (var guid in AssetDatabase.FindAssets("t:RunSettings"))
            run = AssetDatabase.LoadAssetAtPath<RunSettings>(AssetDatabase.GUIDToAssetPath(guid));
    }

    public override void OnInspectorGUI()
    {
        var tower = (TowerAsset)target;
        EditorGUILayout.LabelField($"{tower.sections.Count} sections, {tower.TotalFloors} floors, " +
                                   $"{tower.specialFloors.Count} special", EditorStyles.boldLabel);
        if (GUILayout.Button("Open Tower Builder", GUILayout.Height(28))) TowerBuilderWindow.Open(tower);
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField(TowerBuilderWindow.GraphTitle, EditorStyles.boldLabel);
        if (graph.Draw(tower, run, 120f)) Repaint();
        serializedObject.Update();
        rules.Draw();
        serializedObject.ApplyModifiedProperties();
    }

    [OnOpenAsset]
    static bool OnOpen(EntityId entityId, int line)
    {
        if (EditorUtility.EntityIdToObject(entityId) is not TowerAsset tower) return false;
        TowerBuilderWindow.Open(tower);
        return true;
    }
}
