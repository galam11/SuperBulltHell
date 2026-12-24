using UnityEditor;
using UnityEngine;

/// <summary>SuperBulltHell > Special Floors: every special floor in the project, new ones empty or like an example (<see cref="SpecialFloorEditor"/> on the right).</summary>
public class SpecialFloorsWindow : DefinitionWindow<SpecialFloor>
{
    [MenuItem("SuperBulltHell/Special Floors")]
    public static void Open() => Open(null);

    public static void Open(SpecialFloor floor)
    {
        var window = GetWindow<SpecialFloorsWindow>("Special Floors");
        window.minSize = new Vector2(700f, 520f);
        if (floor != null) window.Select(floor);
    }

    protected override string Noun => "special floor";
    protected override string Subtitle(SpecialFloor floor) => floor.title;
    /// <summary>The things placed on it go with it.</summary>
    protected override GameObject FindPickup(SpecialFloor floor) => floor.objects != null ? floor.objects.gameObject : null;
    protected override void OnDuplicated(SpecialFloor copy) => FloorObjectsStage.CopyPrefab(copy);

    /// <summary>A small map of the painted floor, or a "?" when it is random.</summary>
    protected override void DrawPicture(Rect area, SpecialFloor floor)
    {
        EditorGUI.DrawRect(area, new Color(0f, 0f, 0f, 0.3f));
        if (!floor.HasLayout)
        {
            GUI.Label(area, "?", EditorStyles.centeredGreyMiniLabel);
            return;
        }
        var layout = floor.layout;
        float cell = Mathf.Min(area.width / layout.width, area.height / layout.height);
        for (int y = 0; y < layout.height; y++)
            for (int x = 0; x < layout.width; x++)
                if (layout.Get(x, y) != CellType.Floor)
                    EditorGUI.DrawRect(new Rect(area.x + x * cell, area.y + (layout.height - 1 - y) * cell, cell, cell), Color.gray);
    }

    protected override void FillNewMenu(GenericMenu menu)
    {
        menu.AddItem(new GUIContent("Empty floor"), false, () => Select(SpecialFloorPresets.Create("New Special Floor", _ => { })));
        menu.AddSeparator("");
        foreach (var (name, fill) in SpecialFloorPresets.All)
            menu.AddItem(new GUIContent($"Like {name}"), false, () => Select(SpecialFloorPresets.Create(name, fill)));
    }
}
