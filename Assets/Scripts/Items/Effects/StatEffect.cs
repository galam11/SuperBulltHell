using System;
using UnityEngine;

/// <summary>How the amount of a <see cref="StatEffect"/> is counted.</summary>
public enum StatUnit
{
    /// <summary>+15 = 15% more, -50 = half.</summary>
    Percent,
    /// <summary>Added as it is: +1 max HP.</summary>
    Flat,
}

/// <summary>Changes one of the player's numbers while the item works.</summary>
[Serializable]
public class StatEffect : ItemEffect
{
    [Tooltip("Time When Still / Moving: how fast the world runs then. Lower = slower world.")]
    public PlayerStat stat = PlayerStat.MoveSpeed;
    public StatUnit unit;
    [Tooltip("Percent: 15 = 15% more, -50 = half. Flat: added as it is.")]
    public float amount = 15f;

    public override bool Lasts => true;

    public override string Describe() => $"{Name(stat)} {amount:+0.##;-0.##;0}{(unit == StatUnit.Percent ? "%" : "")}";

    public override void Apply(PlayerItems player) => player.Stats.Add(this);
    public override void Remove(PlayerItems player) => player.Stats.Remove(this);

    static string Name(PlayerStat stat) => stat switch
    {
        PlayerStat.MaxHp => "Max HP",
        PlayerStat.MoveSpeed => "Move speed",
        PlayerStat.TimeWhenStill => "Time when still",
        PlayerStat.TimeWhenMoving => "Time when moving",
        PlayerStat.HitboxRadius => "Hitbox",
        PlayerStat.SafeSecondsAfterHit => "Safe time after a hit",
        PlayerStat.PickupReach => "Pick-up reach",
        _ => stat.ToString(),
    };
}
