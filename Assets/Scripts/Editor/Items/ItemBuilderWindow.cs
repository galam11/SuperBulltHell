using UnityEditor;
using UnityEngine;

/// <summary>SuperBulltHell > Item Builder: every item in the project, new ones empty or from a preset (<see cref="ItemDefinitionEditor"/> on the right).</summary>
public class ItemBuilderWindow : DefinitionWindow<ItemDefinition>
{
    [MenuItem("SuperBulltHell/Item Builder")]
    public static void Open() => GetWindow<ItemBuilderWindow>("Item Builder").minSize = new Vector2(640f, 520f);

    protected override string Noun => "item";
    protected override string Subtitle(ItemDefinition item) => item.Summary().Split('\n')[0];
    protected override void DrawPicture(Rect area, ItemDefinition item) => ItemDefinitionEditor.DrawPicture(area, item);
    protected override GameObject FindPickup(ItemDefinition item) => ItemPickupPrefabs.Find(item);

    protected override void FillNewMenu(GenericMenu menu)
    {
        menu.AddItem(new GUIContent("Empty item"), false, () => Select(ItemPresets.CreateEmpty()));
        menu.AddSeparator("");
        foreach (var preset in ItemPresets.All)
            menu.AddItem(new GUIContent($"Like {preset.Name}"), false, () => Select(ItemPresets.Create(preset)));
    }
}
