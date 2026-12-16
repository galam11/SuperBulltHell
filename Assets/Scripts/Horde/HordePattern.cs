using System;
using UnityEngine;

/// <summary>
/// One horde pattern as the knapsack director sees it: an item with a weight (cost),
/// a value (interest) and a second weight (density) limited per zone.
/// How it moves is in its <see cref="definition"/>.
/// </summary>
[Serializable]
public class HordePattern
{
    [Tooltip("Used by locked floors and templates to refer to this pattern: renaming breaks those links.")]
    public string name;
    [Tooltip("How the zombies come out. Without one the director skips this pattern.")]
    public PatternDefinition definition;
    public int cost;
    public float interest;
    public int density;
    public PatternPlacement placement;
}
