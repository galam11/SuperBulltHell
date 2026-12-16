using UnityEngine;

/// <summary>
/// A walk before a bullet's normal flight: straight ahead at constant speed while sliding sideways to its place.
/// Zombies of a row all start at the same door point and slide apart, so they open into a straight line that
/// keeps marching.
/// </summary>
public struct EntryPath
{
    public Vector2 From;
    /// <summary>Units per second straight ahead, kept for the whole walk.</summary>
    public Vector2 Forward;
    /// <summary>Total sideways move.</summary>
    public Vector2 Side;
    /// <summary>Game seconds before the sideways move starts.</summary>
    public float SideDelay;
    /// <summary>Game seconds until normal flight starts. 0 = no entry path.</summary>
    public float Seconds;

    /// <summary>Position after <paramref name="time"/> seconds, and the direction of travel (not normalized).</summary>
    public readonly Vector2 At(float time, out Vector2 direction)
    {
        float sideSeconds = Mathf.Max(0.01f, Seconds - SideDelay);
        float left = 1f - Mathf.Clamp01((time - SideDelay) / sideSeconds);
        // Fast at first, then easing out, so it ends up walking straight ahead.
        direction = Forward + (time > SideDelay ? Side * (2f * left / sideSeconds) : Vector2.zero);
        return From + Forward * time + Side * (1f - left * left);
    }

    /// <summary>The same walk with time running <paramref name="factor"/> times faster.</summary>
    public readonly EntryPath Faster(float factor) => new()
    {
        From = From, Forward = Forward * factor, Side = Side, SideDelay = SideDelay / factor, Seconds = Seconds / factor,
    };
}
