/// <summary>Where a pattern can be placed.</summary>
public enum PatternPlacement
{
    /// <summary>A door, elevator or window in an outer wall.</summary>
    Wall,
    /// <summary>A vent inside the room.</summary>
    Vent,
    /// <summary>Wall or vent.</summary>
    Any,
    /// <summary>Two wall spawns in the same zone, one top and one bottom.</summary>
    Pair,
}
