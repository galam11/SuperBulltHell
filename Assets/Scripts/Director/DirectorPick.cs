/// <summary>One chosen pattern instance.</summary>
public class DirectorPick
{
    public PatternDefinition Pattern;
    /// <summary>0 for the first copy of a pattern, 1 for the second...</summary>
    public int Copy;
    /// <summary>Interest after jitter and repeat decay (the knapsack value).</summary>
    public float Value;
    public bool Placed;
    public int Zone = -1;
    public SpawnPoint Point;
    public SpawnPoint Partner;
    /// <summary>Game seconds before the first zombie. Negative = random (HordeSettings.startDelay).</summary>
    public float StartDelay = -1f;
}
