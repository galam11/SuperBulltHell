using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SuperBulltHell > Weapon Builder: every weapon in the project on the left (new from a preset, duplicate, delete),
/// the selected one on the right in its own Inspector (<see cref="WeaponDefinitionEditor"/>).
/// </summary>
public class WeaponBuilderWindow : EditorWindow
{
    const float ListWidth = 190f, RowHeight = 44f;

    readonly List<WeaponDefinition> weapons = new();
    [SerializeField] WeaponDefinition selected;
    Editor editor;
    Vector2 listScroll, editorScroll;

    [MenuItem("SuperBulltHell/Weapon Builder")]
    public static void Open() => GetWindow<WeaponBuilderWindow>("Weapon Builder").minSize = new Vector2(640f, 520f);

    void OnEnable()
    {
        wantsMouseMove = true;
        Refresh();
    }

    void OnDisable() => DestroyImmediate(editor);
    void OnProjectChange() => Refresh();

    void Update() // the shooting range is live
    {
        if (selected != null) Repaint();
    }

    void Refresh()
    {
        weapons.Clear();
        weapons.AddRange(AssetDatabase.FindAssets("t:WeaponDefinition")
            .Select(guid => AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid))).OrderBy(w => w.name));
        if (selected == null && weapons.Count > 0) selected = weapons[0];
        Repaint();
    }

    void Select(WeaponDefinition weapon)
    {
        selected = weapon;
        GUI.FocusControl(null);
        Refresh();
    }

    void OnGUI()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(ListWidth))) DrawList();
            using (new EditorGUILayout.VerticalScope()) DrawSelected();
        }
    }

    void DrawList()
    {
        if (EditorGUILayout.DropdownButton(new GUIContent("New weapon"), FocusType.Passive))
        {
            var menu = new GenericMenu();
            foreach (var preset in WeaponPresets.All)
                menu.AddItem(new GUIContent(preset.Name), false, () => Select(WeaponPresets.Create(preset)));
            menu.ShowAsContext();
        }
        WeaponDefinition clicked = null;
        listScroll = EditorGUILayout.BeginScrollView(listScroll);
        foreach (var weapon in weapons)
        {
            if (weapon == null) continue;
            var row = GUILayoutUtility.GetRect(10f, RowHeight, GUILayout.ExpandWidth(true));
            if (weapon == selected) EditorGUI.DrawRect(row, new Color(0.25f, 0.45f, 0.75f, 0.5f));
            WeaponPictureGUI.DrawFitted(new Rect(row.x + 4f, row.y + 6f, 62f, row.height - 12f), weapon);
            GUI.Label(new Rect(row.x + 74f, row.y + 5f, row.width - 76f, 18f), weapon.name, EditorStyles.boldLabel);
            GUI.Label(new Rect(row.x + 74f, row.y + 22f, row.width - 76f, 16f), $"{weapon.ammo} ammo", EditorStyles.miniLabel);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) clicked = weapon;
        }
        EditorGUILayout.EndScrollView();
        if (clicked != null) Select(clicked);
    }

    void DrawSelected()
    {
        if (selected == null)
        {
            EditorGUILayout.HelpBox("No weapon selected. Press New weapon.", MessageType.Info);
            return;
        }
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            string newName = EditorGUILayout.DelayedTextField(selected.name, EditorStyles.toolbarTextField);
            if (newName != selected.name && !string.IsNullOrWhiteSpace(newName))
            {
                string error = AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(selected), newName.Trim());
                if (error != "") ShowNotification(new GUIContent(error));
                Refresh();
            }
            if (GUILayout.Button("Show in Project", EditorStyles.toolbarButton, GUILayout.Width(100))) EditorGUIUtility.PingObject(selected);
            if (GUILayout.Button("Duplicate", EditorStyles.toolbarButton, GUILayout.Width(70))) Duplicate();
            if (GUILayout.Button("Delete", EditorStyles.toolbarButton, GUILayout.Width(55)) &&
                EditorUtility.DisplayDialog("Delete weapon", $"Move {selected.name} and its pickup prefab to the trash?", "Delete", "Cancel"))
            {
                var pickup = WeaponPickupPrefabs.Find(selected);
                if (pickup != null) AssetDatabase.MoveAssetToTrash(AssetDatabase.GetAssetPath(pickup));
                AssetDatabase.MoveAssetToTrash(AssetDatabase.GetAssetPath(selected));
                selected = null;
                Refresh();
                GUIUtility.ExitGUI();
            }
        }
        Editor.CreateCachedEditor(selected, typeof(WeaponDefinitionEditor), ref editor);
        editorScroll = EditorGUILayout.BeginScrollView(editorScroll);
        editor.OnInspectorGUI();
        EditorGUILayout.EndScrollView();
    }

    void Duplicate()
    {
        string path = AssetDatabase.GetAssetPath(selected);
        string copy = AssetDatabase.GenerateUniqueAssetPath(path);
        AssetDatabase.CopyAsset(path, copy);
        Select(AssetDatabase.LoadAssetAtPath<WeaponDefinition>(copy));
    }
}
