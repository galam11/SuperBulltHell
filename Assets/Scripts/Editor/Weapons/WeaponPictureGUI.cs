using UnityEditor;
using UnityEngine;

/// <summary>Draws a weapon's picture and lets you drag its hand and muzzle points.</summary>
public static class WeaponPictureGUI
{
    const float PointRadius = 6f;
    static readonly Color Background = new(0.13f, 0.14f, 0.16f);
    static readonly Color GripColor = new(0.35f, 0.65f, 1f), MuzzleColor = new(1f, 0.6f, 0.25f);

    /// <summary>The picture stretched over <paramref name="rect"/>, optionally upside down (aiming left).</summary>
    public static void Draw(Rect rect, WeaponDefinition weapon, bool flipY = false)
    {
        var sprite = weapon.picture;
        if (sprite == null) return;
        var texture = sprite.texture;
        var part = sprite.rect;
        var uv = new Rect(part.x / texture.width, part.y / texture.height, part.width / texture.width, part.height / texture.height);
        if (flipY) uv = new Rect(uv.x, uv.yMax, uv.width, -uv.height);
        var old = GUI.color;
        GUI.color = weapon.pictureTint;
        GUI.DrawTextureWithTexCoords(rect, texture, uv);
        GUI.color = old;
    }

    /// <summary>The picture fitted into <paramref name="area"/>. Returns where it was drawn.</summary>
    public static Rect DrawFitted(Rect area, WeaponDefinition weapon)
    {
        Vector2 size = weapon.WorldSize;
        float scale = Mathf.Min(area.width / size.x, area.height / size.y);
        var rect = new Rect(area.center - size * scale * 0.5f, size * scale);
        Draw(rect, weapon);
        return rect;
    }

    /// <summary>Big picture with the two draggable points. True when a point moved.</summary>
    public static bool EditPoints(Rect area, WeaponDefinition weapon)
    {
        EditorGUI.DrawRect(area, Background);
        var picture = DrawFitted(new Rect(area.x + 20f, area.y + 14f, area.width - 40f, area.height - 28f), weapon);
        bool moved = Point(picture, weapon, ref weapon.gripPoint, GripColor, "hand");
        moved |= Point(picture, weapon, ref weapon.muzzlePoint, MuzzleColor, "muzzle");
        return moved;
    }

    static bool Point(Rect picture, WeaponDefinition weapon, ref Vector2 point, Color color, string label)
    {
        var center = new Vector2(picture.x + point.x * picture.width, picture.yMax - point.y * picture.height);
        var handle = new Rect(center - Vector2.one * (PointRadius + 3f), Vector2.one * (PointRadius + 3f) * 2f);
        int id = GUIUtility.GetControlID(label.GetHashCode(), FocusType.Passive);
        EditorGUIUtility.AddCursorRect(handle, MouseCursor.MoveArrow);
        var e = Event.current;
        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown when e.button == 0 && handle.Contains(e.mousePosition):
                GUIUtility.hotControl = id;
                e.Use();
                break;
            case EventType.MouseDrag when GUIUtility.hotControl == id:
                Undo.RecordObject(weapon, $"Move weapon {label}");
                point = new Vector2(Mathf.Clamp01((e.mousePosition.x - picture.x) / picture.width),
                    Mathf.Clamp01((picture.yMax - e.mousePosition.y) / picture.height));
                EditorUtility.SetDirty(weapon);
                e.Use();
                return true;
            case EventType.MouseUp when GUIUtility.hotControl == id:
                GUIUtility.hotControl = 0;
                e.Use();
                break;
            case EventType.Repaint:
                Handles.color = color;
                Handles.DrawSolidDisc(center, Vector3.forward, PointRadius);
                GUI.Label(new Rect(center.x - 30f, center.y + PointRadius, 60f, 16f), label, EditorStyles.centeredGreyMiniLabel);
                break;
        }
        return false;
    }
}
