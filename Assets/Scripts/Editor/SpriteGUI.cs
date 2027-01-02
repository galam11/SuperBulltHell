using UnityEngine;

/// <summary>Draws sprites in IMGUI views.</summary>
public static class SpriteGUI
{
    /// <summary>A part of the sprite's texture stretched over <paramref name="area"/>.</summary>
    /// <param name="part">In pixels of the texture: the sprite's <c>rect</c>, or its <c>textureRect</c> (may be cut closer to the picture).</param>
    public static void Draw(Rect area, Sprite sprite, Rect part, Color tint, bool flipX = false, bool flipY = false)
    {
        var texture = sprite.texture;
        var uv = new Rect(part.x / texture.width, part.y / texture.height, part.width / texture.width, part.height / texture.height);
        if (flipX) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
        if (flipY) uv = new Rect(uv.x, uv.yMax, uv.width, -uv.height);
        var old = GUI.color;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(area, texture, uv);
        GUI.color = old;
    }
}
