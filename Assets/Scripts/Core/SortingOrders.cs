/// <summary>Sorting orders of the sprites, back to front. The prefabs hold these numbers; use the same ones for a new prefab.</summary>
public static class SortingOrders
{
    public const int Floor = 0;
    public const int Decal = 1;
    public const int Desk = 2;
    public const int Glass = 3;
    public const int LooseItem = 4;
    public const int Person = 4;
    public const int Zombie = 5;
    public const int Player = 6;
    public const int Shot = 6;
    public const int Wall = 7;
    public const int Outside = 8;
    public const int SpawnMarker = 9;
    public const int Debug = 20;

    /// <summary>
    /// Sorting layer of everything the darkness of <see cref="VisionCone"/> leaves sharp and bright. The default layer lies below it and is
    /// blurred outside the cone. A Light2D must list both layers.
    /// </summary>
    public const string AboveDarkness = "Above Darkness";

    public static string LayerOf(int order) => order > Zombie ? AboveDarkness : "Default";
}
