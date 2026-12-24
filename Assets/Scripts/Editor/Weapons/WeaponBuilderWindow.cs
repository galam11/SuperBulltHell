using UnityEditor;
using UnityEngine;

/// <summary>SuperBulltHell > Weapon Builder: every weapon in the project, new ones from a preset (<see cref="WeaponDefinitionEditor"/> on the right).</summary>
public class WeaponBuilderWindow : DefinitionWindow<WeaponDefinition>
{
    [MenuItem("SuperBulltHell/Weapon Builder")]
    public static void Open() => GetWindow<WeaponBuilderWindow>("Weapon Builder").minSize = new Vector2(640f, 520f);

    protected override string Noun => "weapon";
    protected override string Subtitle(WeaponDefinition weapon) => $"{weapon.ammo} ammo";
    protected override void DrawPicture(Rect area, WeaponDefinition weapon) => WeaponPictureGUI.DrawFitted(area, weapon);
    protected override GameObject FindPickup(WeaponDefinition weapon) => WeaponPickupPrefabs.Find(weapon);

    protected override void FillNewMenu(GenericMenu menu)
    {
        foreach (var preset in WeaponPresets.All)
            menu.AddItem(new GUIContent(preset.Name), false, () => Select(WeaponPresets.Create(preset)));
    }
}
