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

/// <summary>Changes one of the player's numbers while it works: by a fixed amount, or more for each of something (kills, missing HP).</summary>
[Serializable]
public class StatEffect : ItemEffect
{
    [Tooltip("Time When Still / Moving: how fast the world runs then. Lower = slower world.")]
    public PlayerStat stat = PlayerStat.MoveSpeed;
    public StatUnit unit;
    [Tooltip("Percent: 15 = 15% more, -50 = half. Flat: added as it is.")]
    public float amount = 15f;
    [Tooltip("On: the amount counts once for each of something, so it grows and shrinks during the run.")]
    public bool grows;
    public PlayerCount forEach = PlayerCount.MissingHp;
    [Tooltip("Stops growing at this many.")]
    [Min(0f)] public float atMost = 10f;

    public override bool Lasts => true;

    /// <summary>The amount right now.</summary>
    public float AmountFor(PlayerMonitor monitor) =>
        !grows ? amount : monitor != null ? amount * Mathf.Min(monitor.Count(forEach), atMost) : 0f;

    public override string Describe()
    {
        string text = $"{ItemWords.Capital(ItemWords.Of(stat))} {amount:+0.##;-0.##;0}{(unit == StatUnit.Percent ? "%" : "")}";
        return grows ? $"{text} for each of: {ItemWords.Of(forEach)} (up to {atMost:0.##})" : text;
    }

    public override void Apply(PlayerItems player) => player.Stats.Add(this);
    public override void Remove(PlayerItems player) => player.Stats.Remove(this);
}
