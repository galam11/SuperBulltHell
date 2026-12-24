using System;
using UnityEngine;

/// <summary>How long lasting effects stay.</summary>
public enum ItemLifetime
{
    RestOfRun = 0,
    ThisFloor = 1,
    Seconds = 2,
    /// <summary>Until something happens: a streak that ends when the player is hit.</summary>
    [InspectorName("Until something happens")] UntilEvent = 3,
}

/// <summary>When lasting effects end. Used by items and by their rules.</summary>
[Serializable]
public class EffectDuration
{
    public ItemLifetime lifetime;
    [Tooltip("Real seconds, not slowed with the world.")]
    [Min(0.1f)] public float seconds = 5f;
    [Tooltip("They end when this happens.")]
    public PlayerEvent until = PlayerEvent.LostHp;

    /// <summary>"3 seconds", or empty for the rest of the run.</summary>
    public string Describe() => lifetime switch
    {
        ItemLifetime.ThisFloor => "this floor",
        ItemLifetime.Seconds => $"{seconds:0.#} seconds",
        ItemLifetime.UntilEvent => $"until {ItemWords.Of(until)}",
        _ => "",
    };
}
