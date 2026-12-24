using System.Collections.Generic;
using UnityEngine;

/// <summary>Draws a piece of <see cref="Furniture"/> in an IMGUI view as it looks in the game: its prefab's sprites, turned and flipped.</summary>
public static class FurniturePicture
{
    static readonly List<SpriteRenderer> Sprites = new();

    /// <param name="center">Middle of the piece in GUI points.</param>
    /// <param name="cellSize">GUI points per floor cell.</param>
    public static void Draw(PlacedFurniture piece, Vector2 center, float cellSize, float alpha)
    {
        if (piece.prefab == null || Event.current.type != EventType.Repaint) return;
        piece.prefab.GetComponentsInChildren(Sprites);
        Sprites.Sort((a, b) => a.sortingOrder != b.sortingOrder ? a.sortingOrder.CompareTo(b.sortingOrder)
            : b.transform.position.z.CompareTo(a.transform.position.z));
        var root = piece.prefab.transform;
        var matrix = GUI.matrix;
        var color = GUI.color;
        foreach (var art in Sprites)
        {
            if (art.sprite == null) continue;
            var local = root.InverseTransformPoint(art.transform.position);
            var scale = art.transform.lossyScale;
            Vector2 size = Vector2.Scale(art.sprite.bounds.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y))) * cellSize;
            float side = piece.mirrored ? -1f : 1f;
            var middle = center + new Vector2(local.x * side, -local.y) * cellSize;

            GUI.matrix = matrix;
            GUIUtility.RotateAroundPivot(-90f * piece.quarterTurns, center); // GUI angles go clockwise
            GUIUtility.RotateAroundPivot(-art.transform.eulerAngles.z * side, middle);
            var texture = art.sprite.texture;
            var part = art.sprite.textureRect;
            var uv = new Rect(part.x / texture.width, part.y / texture.height, part.width / texture.width, part.height / texture.height);
            if (piece.mirrored != art.flipX) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
            if (art.flipY) uv = new Rect(uv.x, uv.yMax, uv.width, -uv.height);
            var tint = art.color;
            tint.a *= alpha;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(middle - size * 0.5f, size), texture, uv);
        }
        GUI.matrix = matrix;
        GUI.color = color;
    }
}
