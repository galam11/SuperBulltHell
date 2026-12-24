/// <summary>A <see cref="FloorPart"/> in play on the current floor: holds its state and cleans up after itself.</summary>
public abstract class FloorPartRun
{
    /// <summary>Opens the stairwell if the part holds it.</summary>
    public virtual bool IsDone => true;
    /// <summary>What the player has to do now, shown on screen. Empty = nothing.</summary>
    public virtual string Goal => "";

    public virtual void Tick(float gameSeconds, float realSeconds) { }
    public virtual void On(PlayerEvent happened) { }
    /// <summary>The player left the floor or died.</summary>
    public virtual void End() { }
}
