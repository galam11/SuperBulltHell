using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Base of the builder windows (weapons, items, special floors): every asset of one kind on the left (new, duplicate, rename, delete), the
/// selected one on the right in its own Inspector.
/// </summary>
public abstract class DefinitionWindow<T> : EditorWindow where T : ScriptableObject
{
    const float ListWidth = 190f, RowHeight = 44f;

    readonly List<T> assets = new();
    [SerializeField] T selected;
    Editor editor;
    Vector2 listScroll, editorScroll;

    /// <summary>"weapon", "item": used in buttons and messages.</summary>
    protected abstract string Noun { get; }
    protected abstract void FillNewMenu(GenericMenu menu);
    protected abstract void DrawPicture(Rect area, T asset);
    protected abstract string Subtitle(T asset);
    /// <summary>A copy was made, for what belongs to one asset only.</summary>
    protected virtual void OnDuplicated(T copy) { }
    /// <summary>The asset's prefab in the world (deleted together with it), or null.</summary>
    protected abstract GameObject FindPickup(T asset);

    protected virtual void OnEnable()
    {
        wantsMouseMove = true;
        Refresh();
    }

    void OnDisable() => DestroyImmediate(editor);
    void OnProjectChange() => Refresh();

    void Update() // previews are live
    {
        if (selected != null) Repaint();
    }

    void Refresh()
    {
        assets.Clear();
        assets.AddRange(AssetDatabase.FindAssets($"t:{typeof(T).Name}")
            .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid))).OrderBy(a => a.name));
        if (selected == null && assets.Count > 0) selected = assets[0];
        Repaint();
    }

    protected void Select(T asset)
    {
        selected = asset;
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
        if (EditorGUILayout.DropdownButton(new GUIContent($"New {Noun}"), FocusType.Passive))
        {
            var menu = new GenericMenu();
            FillNewMenu(menu);
            menu.ShowAsContext();
        }
        T clicked = null;
        listScroll = EditorGUILayout.BeginScrollView(listScroll);
        foreach (var asset in assets)
        {
            if (asset == null) continue;
            var row = GUILayoutUtility.GetRect(10f, RowHeight, GUILayout.ExpandWidth(true));
            if (asset == selected) EditorGUI.DrawRect(row, new Color(0.25f, 0.45f, 0.75f, 0.5f));
            DrawPicture(new Rect(row.x + 4f, row.y + 6f, 62f, row.height - 12f), asset);
            GUI.Label(new Rect(row.x + 74f, row.y + 5f, row.width - 76f, 18f), asset.name, EditorStyles.boldLabel);
            GUI.Label(new Rect(row.x + 74f, row.y + 22f, row.width - 76f, 16f), Subtitle(asset), EditorStyles.miniLabel);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) clicked = asset;
        }
        EditorGUILayout.EndScrollView();
        if (clicked != null) Select(clicked);
    }

    void DrawSelected()
    {
        if (selected == null)
        {
            EditorGUILayout.HelpBox($"No {Noun} selected. Press New {Noun}.", MessageType.Info);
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
                EditorUtility.DisplayDialog($"Delete {Noun}", $"Move {selected.name}{(FindPickup(selected) != null ? " and its prefab" : "")} to the trash?", "Delete", "Cancel"))
            {
                var pickup = FindPickup(selected);
                if (pickup != null) AssetDatabase.MoveAssetToTrash(AssetDatabase.GetAssetPath(pickup));
                AssetDatabase.MoveAssetToTrash(AssetDatabase.GetAssetPath(selected));
                selected = null;
                Refresh();
                GUIUtility.ExitGUI();
            }
        }
        Editor.CreateCachedEditor(selected, null, ref editor);
        editorScroll = EditorGUILayout.BeginScrollView(editorScroll);
        editor.OnInspectorGUI();
        EditorGUILayout.EndScrollView();
    }

    void Duplicate()
    {
        string path = AssetDatabase.GetAssetPath(selected);
        string copy = AssetDatabase.GenerateUniqueAssetPath(path);
        AssetDatabase.CopyAsset(path, copy);
        var made = AssetDatabase.LoadAssetAtPath<T>(copy);
        OnDuplicated(made);
        Select(made);
    }
}
