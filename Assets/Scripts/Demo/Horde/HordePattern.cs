using System;

public enum PatternType { Line, Fan, WallGap, Spiral, Burst, Crossfire }

/// <summary>Where a pattern can be placed.</summary>
public enum PatternPlacement
{
    /// <summary>A door, elevator or window in the top/bottom wall.</summary>
    Wall,
    /// <summary>A vent inside the room.</summary>
    Vent,
    /// <summary>Wall or vent.</summary>
    Any,
    /// <summary>Two wall spawns in the same zone, one top and one bottom.</summary>
    Pair,
}

/// <summary>
/// One horde pattern as the knapsack director sees it: an item with a weight (cost),
/// a value (interest) and a second weight (density) limited per zone.
/// </summary>
[Serializable]
public class HordePattern
{
    public PatternType type;
    public string name;
    public int cost;
    public float interest;
    public int density;
    public PatternPlacement placement;

    public HordePattern() { }

    public HordePattern(PatternType type, string name, int cost, float interest, int density, PatternPlacement placement)
    {
        this.type = type;
        this.name = name;
        this.cost = cost;
        this.interest = interest;
        this.density = density;
        this.placement = placement;
    }
}

public static class HordeCatalog
{
    /// <summary>Default pattern list. Interest is slightly above cost for "showy" patterns.</summary>
    public static HordePattern[] CreateDefault() => new[]
    {
        new HordePattern(PatternType.Line,      "Line",          2, 2.0f, 1, PatternPlacement.Wall),
        new HordePattern(PatternType.Fan,       "Fan",           3, 3.2f, 2, PatternPlacement.Wall),
        new HordePattern(PatternType.Burst,     "Burst",         3, 3.0f, 2, PatternPlacement.Any),
        new HordePattern(PatternType.Spiral,    "Spiral",        4, 4.6f, 3, PatternPlacement.Vent),
        new HordePattern(PatternType.WallGap,   "Wall with gap", 5, 5.5f, 3, PatternPlacement.Wall),
        new HordePattern(PatternType.Crossfire, "Crossfire",     6, 6.8f, 3, PatternPlacement.Pair),
    };
}
