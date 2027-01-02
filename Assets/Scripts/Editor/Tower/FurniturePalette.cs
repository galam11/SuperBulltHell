using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The Furniture brush's settings: picture buttons for every prefab with a <see cref="Furniture"/> component (grouped by folder), turn and
/// flip. Shared by the room stamp Inspector and the Special Floors window.
/// </summary>
public class FurniturePalette
{
    const float ButtonSize = 52f;

    static List<(string folder, List<Furniture> pieces)> groups;
    string openFolder;

    [InitializeOnLoadMethod]
    static void WatchProject() => EditorApplication.projectChanged += () => groups = null;

    /// <param name="width">Space for the buttons.</param>
    public void Draw(FloorLayoutPainter painter, float width)
    {
        groups ??= FindAll();
        if (groups.Count == 0)
        {
            EditorGUILayout.HelpBox("No furniture yet. Right-click a 3D model or picture > SuperBulltHell > Make Furniture.", MessageType.Info);
            return;
        }

        var names = groups.ConvertAll(g => g.folder);
        int open = names.IndexOf(openFolder);
        if (open < 0) open = Mathf.Max(0, groups.FindIndex(g => g.pieces.Contains(painter.FurniturePrefab)));
        open = EditorGUILayout.Popup("Furniture", open, names.ToArray());
        openFolder = names[open];

        int perRow = Mathf.Max(1, Mathf.FloorToInt(width / (ButtonSize + 4f)));
        var pieces = groups[open].pieces;
        for (int i = 0; i < pieces.Count; i += perRow)
            using (new EditorGUILayout.HorizontalScope())
                for (int k = i; k < Mathf.Min(pieces.Count, i + perRow); k++) DrawButton(painter, pieces[k]);

        if (painter.FurniturePrefab == null) painter.FurniturePrefab = pieces[0];
        var picked = painter.FurniturePrefab;
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField($"{picked.name}  {picked.Cells.x} x {picked.Cells.y}", EditorStyles.miniBoldLabel, GUILayout.MinWidth(60f));
            if (GUILayout.Button(new GUIContent($"Turn (R) {painter.FurnitureQuarterTurns * 90}°", "Turn 90 degrees"), EditorStyles.miniButton))
                painter.Turn();
            painter.FurnitureMirrored = GUILayout.Toggle(painter.FurnitureMirrored, "Flip", EditorStyles.miniButton);
            if (GUILayout.Button(new GUIContent("Open", "Open the prefab"), EditorStyles.miniButton)) AssetDatabase.OpenAsset(picked.gameObject);
        }
    }

    static void DrawButton(FloorLayoutPainter painter, Furniture piece)
    {
        var area = GUILayoutUtility.GetRect(ButtonSize, ButtonSize, GUILayout.ExpandWidth(false));
        if (GUI.Toggle(area, painter.FurniturePrefab == piece, new GUIContent("", $"{piece.name}  {piece.Cells.x} x {piece.Cells.y}"), GUI.skin.button)
            && painter.FurniturePrefab != piece)
            painter.FurniturePrefab = piece;
        if (Event.current.type != EventType.Repaint) return;
        float cell = (ButtonSize - 10f) / Mathf.Max(2, Mathf.Max(piece.Cells.x, piece.Cells.y));
        FurniturePicture.Draw(new PlacedFurniture { prefab = piece }, area.center, cell, 1f);
    }

    static List<(string, List<Furniture>)> FindAll()
    {
        var byFolder = new SortedDictionary<string, List<Furniture>>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || !prefab.TryGetComponent<Furniture>(out var piece)) continue;
            string folder = Path.GetFileName(Path.GetDirectoryName(path));
            if (!byFolder.TryGetValue(folder, out var list)) byFolder[folder] = list = new List<Furniture>();
            list.Add(piece);
        }
        var result = new List<(string, List<Furniture>)>();
        foreach (var pair in byFolder) result.Add((pair.Key, pair.Value));
        return result;
    }
}
