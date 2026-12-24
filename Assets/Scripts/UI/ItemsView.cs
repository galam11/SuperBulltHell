using UnityEngine;

/// <summary>Under the top bar: the pocket item with its key, then a picture of every working item (seconds left for timed ones).</summary>
public class ItemsView : MonoBehaviour
{
    const float Left = 24f, Top = 54f, Picture = 44f, Spacing = 10f, SecondsWidth = 64f;

    [SerializeField] PlayerItems items;

    void OnGUI()
    {
        if (items == null) return;
        GuiStyles.Begin();
        float x = Left;
        if (items.Pocket != null)
        {
            var text = new GUIContent($"{items.UseKey}: {items.Pocket.name}");
            float width = GuiStyles.LabelRight.CalcSize(text).x;
            GUI.Label(new Rect(x, Top + 4f, width, Picture), text, GuiStyles.LabelRight);
            x += width + Spacing;
            DrawPicture(items.Pocket, ref x);
            x += Spacing * 3f;
        }
        foreach (var active in items.Active)
        {
            DrawPicture(active.Item, ref x);
            if (active.Lifetime != ItemLifetime.Seconds) continue;
            GUI.Label(new Rect(x, Top + 4f, SecondsWidth, Picture), active.SecondsLeft.ToString("0.0"), GuiStyles.Label);
            x += SecondsWidth;
        }
    }

    static void DrawPicture(ItemDefinition item, ref float x)
    {
        var sprite = item.picture;
        if (sprite != null)
        {
            var old = GUI.color;
            GUI.color = item.pictureTint;
            float scale = Picture / Mathf.Max(sprite.rect.width, sprite.rect.height);
            var size = sprite.rect.size * scale;
            var texture = sprite.texture;
            // The whole texture, clipped to the sprite's part: DrawTextureWithTexCoords looks washed out in linear color space.
            GUI.BeginGroup(new Rect(x + (Picture - size.x) * 0.5f, Top + (Picture - size.y) * 0.5f, size.x, size.y));
            GUI.DrawTexture(new Rect(-sprite.rect.x * scale, (sprite.rect.yMax - texture.height) * scale, texture.width * scale, texture.height * scale), texture);
            GUI.EndGroup();
            GUI.color = old;
        }
        x += Picture + Spacing;
    }
}
