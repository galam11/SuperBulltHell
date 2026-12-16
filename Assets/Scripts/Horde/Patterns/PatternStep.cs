using System;
using UnityEngine;

/// <summary>How the zombies of one volley are arranged.</summary>
public enum PatternShape
{
    /// <summary>Zombies spread over an angle, pointing into the room. One zombie = a single-file stream.</summary>
    Fan,
    /// <summary>A full circle. From a wall spawn only the part that faces the room comes out.</summary>
    Ring,
    /// <summary>A row that leaves the spawn point as one point and opens into a line across the whole zone, with openings in it. Wall spawns only.</summary>
    Row,
}

/// <summary>Where a volley points before its angles are added.</summary>
public enum PatternAim
{
    /// <summary>Straight out of the wall (vents: to the right).</summary>
    IntoRoom,
    /// <summary>At the player, re-aimed on every volley. Wall spawns never turn past <see cref="PatternStep.maxAimAngle"/>.</summary>
    AtPlayer,
}

/// <summary>Which spawn point fires (only matters for patterns placed on a pair of spawns).</summary>
public enum PatternSource { MainSpawn, PartnerSpawn }

/// <summary>One step of a <see cref="PatternLayer"/>: a volley shape fired a number of times, then a pause.</summary>
[Serializable]
public class PatternStep
{
    public PatternShape shape = PatternShape.Fan;
    public PatternSource source = PatternSource.MainSpawn;

    [Tooltip("Zombies per volley.")]
    [Range(1, 24)] public int zombies = 1;
    [Tooltip("Degrees between the first and the last zombie of a fan.")]
    [Range(0f, 180f)] public float spread = 60f;

    [Tooltip("Openings in the row.")]
    [Range(1, 4)] public int openings = 1;
    [Tooltip("Width of each opening. 0 = HordeSettings.wallGapWidth.")]
    [Min(0f)] public float openingWidth;
    [Tooltip("How far the openings move sideways on each repeat (world units). They bounce at the edges.")]
    public float openingShift;

    public PatternAim aim = PatternAim.IntoRoom;
    [Tooltip("Wall spawns: the most an aimed volley may turn away from straight into the room.")]
    [Range(0f, 85f)] public float maxAimAngle = 60f;
    [Tooltip("Degrees added to the direction (counter-clockwise).")]
    [Range(-180f, 180f)] public float angle;
    [Tooltip("Random +/- degrees, rolled each time this step starts.")]
    [Range(0f, 180f)] public float randomAngle;
    [Tooltip("Degrees added on every repeat.")]
    [Range(-180f, 180f)] public float turnPerRepeat;
    [Tooltip("Degrees per game second the direction keeps turning while this step plays (spirals).")]
    [Range(-360f, 360f)] public float spin;
    [Tooltip("The direction sways left and right by this many degrees.")]
    [Range(0f, 90f)] public float swing;
    [Tooltip("Game seconds for one full sway.")]
    [Min(0.1f)] public float swingPeriod = 3f;

    [Tooltip("Times HordeSettings.baseSpeed.")]
    [Range(0.1f, 4f)] public float speed = 1f;
    [Tooltip("Degrees per second each zombie curves while walking.")]
    [Range(-180f, 180f)] public float curve;
    [Tooltip("Speed gained per second (world units).")]
    [Range(0f, 6f)] public float acceleration;

    [Tooltip("Volleys in this step: random between min (x) and max (y).")]
    public Vector2Int repeats = new(1, 1);
    [Tooltip("Game seconds between volleys. 0 = as tight as possible; never tighter than zombies can follow each other.")]
    [Min(0f)] public float repeatDelay;
    [Tooltip("Game seconds of rest after the last volley.")]
    [Min(0f)] public float pauseAfter = 1f;
}
