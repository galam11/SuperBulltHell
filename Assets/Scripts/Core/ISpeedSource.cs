using System;
using UnityEngine;

/// <summary>
/// Anything whose movement speed other systems can read (time slow, VFX, audio, enemies...).
/// Speeds are in world units per real-time second, so they are not affected by Time.timeScale.
/// </summary>
public interface ISpeedSource
{
    /// <summary>Measured speed in units/second.</summary>
    float Speed { get; }

    /// <summary>Measured velocity in units/second.</summary>
    Vector2 Velocity { get; }

    /// <summary>Top speed the source can reach by itself.</summary>
    float MaxSpeed { get; }

    /// <summary>Speed / MaxSpeed, clamped to 0..1.</summary>
    float NormalizedSpeed { get; }

    /// <summary>True when Speed is above the source's "moving" threshold.</summary>
    bool IsMoving { get; }

    /// <summary>Raised when the measured speed changes. Argument is NormalizedSpeed.</summary>
    event Action<float> SpeedChanged;
}
