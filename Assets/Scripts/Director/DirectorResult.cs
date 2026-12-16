using System.Collections.Generic;

/// <summary>What the director chose for one floor: every pick, the budget it spent and the zone densities.</summary>
public class DirectorResult
{
    public int Budget;
    public int Spent;
    public int DensityCap;
    public int DensityUsed;
    public float TotalValue;
    public readonly List<DirectorPick> Picks = new();
    /// <summary>Patterns the director considered this floor and their jittered interest.</summary>
    public readonly List<(PatternDefinition pattern, float value)> Candidates = new();
}
