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
            var part = new Rect(sprite.rect.x / texture.width, sprite.rect.y / texture.height, sprite.rect.width / texture.width, sprite.rect.height / texture.height);
            GUI.DrawTextureWithTexCoords(new Rect(x + (Picture - size.x) * 0.5f, Top + (Picture - size.y) * 0.5f, size.x, size.y), texture, part);
            GUI.color = old;
        }
        x += Picture + Spacing;
    }
}
