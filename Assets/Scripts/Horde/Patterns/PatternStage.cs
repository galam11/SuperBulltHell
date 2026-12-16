/// <summary>Where a pattern plays: its spawn point(s), zone, floor and the horde tuning.</summary>
public class PatternStage
{
    public SpawnPoint Point;
    /// <summary>Second spawn of a pair, or null.</summary>
    public SpawnPoint Partner;
    public Zone Zone;
    public FloorGrid Grid;
    public HordeSettings Settings;
}
