using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;

/// <summary>
/// The palette in the Scene view while things are placed on a special floor (<see cref="FloorObjectsStage"/>): every prefab in the project
/// by kind. Click a picture, then click the floor. Dragging a prefab from the Project window works too.
/// </summary>
[Overlay(typeof(SceneView), "Place on the floor", true)]
public class FloorObjectsOverlay : IMGUIOverlay, ITransientOverlay
{
    const float ButtonSize = 50f;
    const int PerRow = 5, RowsShown = 5;
    /// <summary>Prefabs the floor itself is made of, or that only code creates.</summary>
    static readonly string[] HiddenFolders = { "Game", "Environment", "SpawnPoints", "Themes", "Debug", "Decals", "Special Floors" };

    static List<(string folder, List<GameObject> prefabs)> groups;
    static string openFolder = "People";
    static GameObject picked;
    static bool snap;
    Vector2 scroll;

    public bool visible => FloorObjectsStage.Floor != null;

    [InitializeOnLoadMethod]
    static void Listen()
    {
        EditorApplication.projectChanged += () => groups = null;
        SceneView.duringSceneGui += PlaceWithMouse;
    }

    public override void OnGUI()
    {
        groups ??= FindAll();
        using var area = new EditorGUILayout.VerticalScope(GUILayout.Width(PerRow * (ButtonSize + 3f) + 18f));
        EditorGUILayout.LabelField(FloorObjectsStage.Floor != null ? FloorObjectsStage.Floor.name : "", EditorStyles.boldLabel);
        if (groups.Count == 0) return;
        int open = Mathf.Max(0, groups.FindIndex(group => group.folder == openFolder));
        open = EditorGUILayout.Popup(open, groups.Select(group => group.folder).ToArray());
        openFolder = groups[open].folder;

        var prefabs = groups[open].prefabs;
        int rows = Mathf.Clamp(Mathf.CeilToInt(prefabs.Count / (float)PerRow), 1, RowsShown);
        using (var view = new EditorGUILayout.ScrollViewScope(scroll, GUILayout.Height(rows * (ButtonSize + 3f) + 4f)))
        {
            scroll = view.scrollPosition;
            for (int i = 0; i < prefabs.Count; i += PerRow)
                using (new EditorGUILayout.HorizontalScope())
                    foreach (var prefab in prefabs.Skip(i).Take(PerRow)) DrawButton(prefab);
        }
        snap = GUILayout.Toggle(snap, new GUIContent("Snap to half cells"));
        EditorGUILayout.LabelField(picked != null ? $"{picked.name}: click the floor. Shift = more than one, Esc = stop." : "Pick a thing, then click the floor.",
            EditorStyles.wordWrappedMiniLabel);
        if (FloorObjectsStage.Preview is { SafePath: null })
            EditorGUILayout.HelpBox("No safe path from the entrance to the stairwell.", MessageType.Warning);
    }

    static void DrawButton(GameObject prefab)
    {
        if (prefab == null) return;
        var area = GUILayoutUtility.GetRect(ButtonSize, ButtonSize, GUILayout.ExpandWidth(false));
        if (GUI.Toggle(area, picked == prefab, new GUIContent("", prefab.name), GUI.skin.button) != (picked == prefab)) picked = picked == prefab ? null : prefab;
        if (Event.current.type == EventType.Repaint) PrefabPicture.Draw(prefab, new Rect(area.x + 5f, area.y + 5f, area.width - 10f, area.height - 10f));
    }

    static void PlaceWithMouse(SceneView view)
    {
        if (picked == null) return;
        if (FloorObjectsStage.Root == null)
        {
            picked = null;
            return;
        }
        var e = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive);
        if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(control); // clicks place instead of selecting
        Vector2 point = HandleUtility.GUIPointToWorldRay(e.mousePosition).origin;
        if (snap) point = (Vector2)Vector2Int.RoundToInt(point * 2f) * 0.5f;
        if (e.type == EventType.Repaint)
        {
            Handles.color = Color.white;
            Handles.DrawWireDisc(point, Vector3.forward, 0.4f);
            Handles.Label(point + new Vector2(0.45f, 0.2f), picked.name, EditorStyles.whiteLabel);
        }
        else if (e.type == EventType.MouseMove) view.Repaint();
        else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
        {
            picked = null;
            e.Use();
        }
        else if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
        {
            FloorObjectsStage.Place(picked, point);
            if (!e.shift) picked = null;
            e.Use();
        }
    }

    static List<(string, List<GameObject>)> FindAll()
    {
        const string root = "Assets/Prefabs/";
        var byFolder = new SortedDictionary<string, List<GameObject>>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            folder = folder.Length > root.Length ? folder.Substring(root.Length) : "Other";
            if (HiddenFolders.Contains(folder.Split('/')[0])) continue;
            if (!byFolder.TryGetValue(folder, out var list)) byFolder[folder] = list = new List<GameObject>();
            list.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        }
        // "Furniture" and "Furniture/Gym" can't both be entries of one menu, so sub-folders are written "Furniture - Gym".
        return byFolder.Select(pair => (pair.Key.Replace("/", " - "), pair.Value.OrderBy(prefab => prefab.name).ToList())).ToList();
    }
}
