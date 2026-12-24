using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Draws any 2D prefab in an IMGUI view as it looks in the game, scaled to fit.</summary>
public static class PrefabPicture
{
    static readonly List<SpriteRenderer> Sprites = new();

    public static void Draw(GameObject prefab, Rect area)
    {
        if (Event.current.type != EventType.Repaint) return;
        prefab.GetComponentsInChildren(Sprites);
        Sprites.RemoveAll(art => art.sprite == null || !art.enabled || !art.gameObject.activeSelf);
        if (Sprites.Count == 0)
        {
            GUI.Label(area, prefab.name, UnityEditor.EditorStyles.wordWrappedMiniLabel);
            return;
        }
        var bounds = Sprites[0].bounds;
        foreach (var art in Sprites) bounds.Encapsulate(art.bounds);
        float scale = Mathf.Min(area.width / bounds.size.x, area.height / bounds.size.y);
        var matrix = GUI.matrix;
        var color = GUI.color;
        foreach (var art in Sprites.OrderBy(art => art.sortingOrder))
        {
            var t = art.transform;
            var size = Vector2.Scale(art.sprite.bounds.size, new Vector2(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y))) * scale;
            Vector2 offset = t.TransformPoint(art.sprite.bounds.center) - bounds.center;
            var middle = area.center + new Vector2(offset.x, -offset.y) * scale;
            GUI.matrix = matrix;
            GUIUtility.RotateAroundPivot(-t.eulerAngles.z, middle); // GUI angles go clockwise
            SurfacePalette.DrawPicture(new Rect(middle - size * 0.5f, size), art.sprite, art.color);
        }
        GUI.matrix = matrix;
        GUI.color = color;
    }
}
