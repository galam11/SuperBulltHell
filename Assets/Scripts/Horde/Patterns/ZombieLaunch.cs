using UnityEngine;

/// <summary>How one zombie of a pattern starts: what <see cref="PatternPlayer"/> hands to whoever spawns it.</summary>
public struct ZombieLaunch
{
    public Vector2 Position, Velocity;
    /// <summary>Degrees per second the heading turns.</summary>
    public float Curve;
    /// <summary>Units per second^2 along the heading.</summary>
    public float Acceleration;
    /// <summary>Optional walk before the normal flight starts (Seconds = 0: none).</summary>
    public EntryPath Entry;
}
